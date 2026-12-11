using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace TAIH_Imagenologia.Infraestructura.Integracion;

/// <summary>Solicita y reutiliza el token Client Credentials que SEG emite para Imagenología.</summary>
public sealed class SeguridadServiceTokenProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IHostEnvironment environment)
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public bool EstaConfigurado => ObtenerCredenciales() is not null;

    public async Task<string> ObtenerTokenAsync(CancellationToken cancellationToken)
    {
        if (!EstaConfigurado)
            throw new InvalidOperationException("Faltan las credenciales Client Credentials de Imagenología en Seguridad:Servicio.");

        if (_accessToken is not null && DateTimeOffset.UtcNow < _expiresAt)
            return _accessToken;

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is not null && DateTimeOffset.UtcNow < _expiresAt)
                return _accessToken;

            var authority = configuration["Seguridad:Url"]?.TrimEnd('/');
            var (clientId, clientSecret) = ObtenerCredenciales()
                ?? throw new InvalidOperationException("Faltan las credenciales Client Credentials de Imagenología en Seguridad:Servicio.");
            if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri) ||
                (authorityUri.Scheme != Uri.UriSchemeHttps &&
                 !(environment.IsDevelopment() && authorityUri.Scheme == Uri.UriSchemeHttp)))
                throw new InvalidOperationException("Seguridad:Url debe ser HTTPS para pedir tokens de servicio.");

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{authority}/connect/token");
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials"
            });

            using var response = await httpClientFactory.CreateClient("SeguridadToken")
                .SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Seguridad rechazó la solicitud del token de servicio (HTTP {(int)response.StatusCode}).");

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>(
                new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
            if (tokenResponse is null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken) ||
                !string.Equals(tokenResponse.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase) ||
                tokenResponse.ExpiresIn <= 0)
                throw new HttpRequestException("Seguridad devolvió una respuesta de token de servicio incompleta.");

            _accessToken = tokenResponse.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(1, tokenResponse.ExpiresIn - 60));
            return _accessToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private (string ClientId, string ClientSecret)? ObtenerCredenciales()
    {
        var serviceClientId = configuration["Seguridad:Servicio:ClientId"];
        var serviceClientSecret = configuration["Seguridad:Servicio:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(serviceClientId) && !string.IsNullOrWhiteSpace(serviceClientSecret))
            return (serviceClientId, serviceClientSecret);

        var clientId = configuration["Seguridad:ClientId"];
        var clientSecret = configuration["Seguridad:ClientSecret"];
        return !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret)
            ? (clientId, clientSecret)
            : null;
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("token_type")] string? TokenType,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
