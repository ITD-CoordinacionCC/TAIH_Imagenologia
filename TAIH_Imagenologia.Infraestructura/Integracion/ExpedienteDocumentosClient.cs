using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using TAIH_Imagenologia.Application.Integracion.Expediente;

namespace TAIH_Imagenologia.Infraestructura.Integracion;

public sealed class ExpedienteDocumentosClient(
    HttpClient httpClient,
    IConfiguration configuration,
    IHostEnvironment environment,
    SeguridadServiceTokenProvider serviceTokenProvider) : IExpedienteDocumentosClient
{
    private const string RutaDocumentos = "/api/documentos-adjuntos";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<RespuestaDocumentoExpediente> EnviarAsync(
        DocumentoAdjuntoExpediente documento,
        CancellationToken cancellationToken)
    {
        var baseUrl = configuration["Expediente:BaseUrl"]?.Trim().TrimEnd('/');
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new EnvioExpedienteException(
                "Expediente no está configurado: define Expediente:BaseUrl con una URL HTTPS.",
                servicioNoDisponible: true);
        string? token = null;
        if (serviceTokenProvider.EstaConfigurado)
        {
            try
            {
                token = await serviceTokenProvider.ObtenerTokenAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                throw new EnvioExpedienteException(
                    "No fue posible obtener un token de servicio de Seguridad.", servicioNoDisponible: true);
            }
        }
        else if (environment.IsDevelopment())
        {
            // Compatibilidad temporal con las pruebas locales anteriores; nunca se permite fuera de Development.
            token = configuration["Expediente:BearerToken"]?.Trim();
        }

        if (string.IsNullOrWhiteSpace(token))
            throw new EnvioExpedienteException(
                "Expediente no está configurado: falta el registro Client Credentials de Imagenología en Seguridad.",
                servicioNoDisponible: true);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(uri, RutaDocumentos));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = JsonContent.Create(new
        {
            data = new
            {
                type = "documentoAdjunto",
                attributes = documento
            }
        }, options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new EnvioExpedienteException("Expediente no respondió dentro del tiempo límite.", true);
        }
        catch (HttpRequestException)
        {
            throw new EnvioExpedienteException("No fue posible conectar con Expediente Clínico.", true);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var detalle = ObtenerDetalleError(body);
                var noDisponible = (int)response.StatusCode >= 500;
                throw new EnvioExpedienteException(
                    $"Expediente respondió {(int)response.StatusCode}: {detalle}", noDisponible);
            }

            try
            {
                var resultado = JsonSerializer.Deserialize<RespuestaDocumentoEnvelope>(body, JsonOptions)
                    ?.Data?.Attributes;
                if (resultado is null || string.IsNullOrWhiteSpace(resultado.FolioDocumento))
                    throw new JsonException("La respuesta no contiene data.attributes.folioDocumento.");

                return new RespuestaDocumentoExpediente(
                    resultado.FolioDocumento,
                    resultado.Estado ?? "REGISTRADO",
                    response.StatusCode == System.Net.HttpStatusCode.OK);
            }
            catch (JsonException)
            {
                throw new EnvioExpedienteException(
                    "Expediente respondió correctamente, pero su respuesta no coincide con la guía de integración.");
            }
        }
    }

    private static string ObtenerDetalleError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "sin detalle";
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("errors", out var errors) &&
                errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
            {
                var error = errors[0];
                var detail = error.TryGetProperty("detail", out var detailElement) ? detailElement.GetString() : null;
                var title = error.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;
                return detail ?? title ?? "error informado por Expediente";
            }

            if (json.RootElement.TryGetProperty("error", out var errorElement))
                return errorElement.GetString() ?? "error informado por Expediente";
        }
        catch (JsonException)
        {
            // Evitar devolver respuestas HTML o mensajes extensos del servidor externo.
        }

        return "error informado por Expediente";
    }

    private sealed record RespuestaDocumentoEnvelope(RespuestaDocumentoData? Data);
    private sealed record RespuestaDocumentoData(RespuestaDocumentoAttributes? Attributes);
    private sealed record RespuestaDocumentoAttributes(string? FolioDocumento, string? Estado);
}
