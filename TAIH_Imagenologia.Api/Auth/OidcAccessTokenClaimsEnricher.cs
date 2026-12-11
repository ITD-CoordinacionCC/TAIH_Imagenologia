using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace TAIH_Imagenologia.Api.Auth;

/// <summary>Valida el access token de SEG y copia sus claims de autorización a la sesión BFF.</summary>
public sealed class OidcAccessTokenClaimsEnricher
{
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configurationManager;

    public OidcAccessTokenClaimsEnricher(IConfiguration configuration)
    {
        var authority = configuration["Seguridad:Url"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("Falta Seguridad:Url para validar el access token SSO.");
        var metadataAddress = $"{authority}/.well-known/openid-configuration";
        _configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever { RequireHttps = Uri.TryCreate(authority, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps });
    }

    public async Task AddValidatedAccessTokenClaimsAsync(
        ClaimsPrincipal sessionPrincipal,
        string accessToken,
        CancellationToken cancellationToken)
    {
        var configuration = await _configurationManager.GetConfigurationAsync(cancellationToken);
        ClaimsPrincipal validatedPrincipal;
        try
        {
            validatedPrincipal = ValidarToken(accessToken, configuration.SigningKeys);
        }
        catch (SecurityTokenSignatureKeyNotFoundException)
        {
            // Si SEG rotó la clave, fuerza la actualización del JWKS y reintenta una vez.
            _configurationManager.RequestRefresh();
            configuration = await _configurationManager.GetConfigurationAsync(cancellationToken);
            validatedPrincipal = ValidarToken(accessToken, configuration.SigningKeys);
        }

        var accessSubject = validatedPrincipal.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(validatedPrincipal.FindFirst("jti")?.Value) ||
            !validatedPrincipal.FindAll("rol").Any() ||
            !validatedPrincipal.FindAll("modulo").Any())
            throw new SecurityTokenValidationException("El access token no cumple los claims obligatorios del contrato de Seguridad.");
        var sessionSubject = sessionPrincipal.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(accessSubject) ||
            !string.Equals(accessSubject, sessionSubject, StringComparison.Ordinal))
            throw new SecurityTokenValidationException("El usuario del access token no coincide con la sesión OIDC.");

        var accessPersonalUuid = validatedPrincipal.FindFirst("personalUuid")?.Value;
        var sessionPersonalUuid = sessionPrincipal.FindFirst("personalUuid")?.Value;
        if (!string.IsNullOrWhiteSpace(sessionPersonalUuid) &&
            !string.Equals(accessPersonalUuid, sessionPersonalUuid, StringComparison.OrdinalIgnoreCase))
            throw new SecurityTokenValidationException("El personalUuid no coincide entre los tokens OIDC.");

        var originalIdentity = sessionPrincipal.Identities.FirstOrDefault(identity => identity.IsAuthenticated)
            ?? throw new SecurityTokenValidationException("La respuesta OIDC no contiene una identidad autenticada.");
        var identity = new ClaimsIdentity(
            originalIdentity.Claims,
            originalIdentity.AuthenticationType,
            "preferred_username",
            "rol");

        foreach (var type in new[] { "rol", "modulo", "jti" })
            foreach (var claim in validatedPrincipal.FindAll(type))
                if (!identity.HasClaim(type, claim.Value))
                    identity.AddClaim(new Claim(type, claim.Value, claim.ValueType, claim.Issuer));

        if (!string.IsNullOrWhiteSpace(accessPersonalUuid) && !identity.HasClaim("personalUuid", accessPersonalUuid))
            identity.AddClaim(new Claim("personalUuid", accessPersonalUuid));

        sessionPrincipal.AddIdentity(identity);
    }

    private static ClaimsPrincipal ValidarToken(string accessToken, IEnumerable<SecurityKey> signingKeys)
    {
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        return handler.ValidateToken(accessToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "hospital-seguridad",
            ValidateAudience = true,
            ValidAudience = "hospital-api",
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = signingKeys,
            ValidateLifetime = true,
            ValidAlgorithms = ["RS256"],
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "rol"
        }, out _);
    }
}
