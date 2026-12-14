using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace TAIH_Imagenologia.Api.Security;

public static class ImgAuthorizationPolicies
{
    public const string Personal = "ImgPersonal";
    public const string Administrador = "ImgAdministrador";
    public const string LecturaModulo = "ImgLecturaModulo";
    public const string CrearSolicitud = "ImgCrearSolicitud";
    public const string RolServicio = "SERVICIO";

    private static readonly HashSet<string> ModulosSolicitantes =
        ["QX", "HOS", "URG", "CE"];

    public static AuthorizationPolicy CreatePersonalPolicy() => new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context => EsPersonalImagenologia(context.User))
        .Build();

    public static AuthorizationPolicy CreateAdministradorPolicy() => new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context => EsAdministradorImagenologia(context.User))
        .Build();

    public static bool EsAdministradorImagenologia(ClaimsPrincipal user) =>
        TieneModuloImagenologia(user) && user.IsInRole("IMG_ADMIN");

    public static AuthorizationPolicy CreateModuloPolicy() => new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context =>
            EsServicioModuloSolicitante(context.User) ||
            EsPersonalImagenologia(context.User) ||
            EsMedicoSolicitante(context.User))
        .Build();

    public static bool EsPersonalImagenologia(ClaimsPrincipal user) =>
        TieneModuloImagenologia(user) &&
        (user.IsInRole("IMG_PERSONAL_IMAGENOLOGIA") || user.IsInRole("IMG_ADMIN"));

    private static bool EsMedicoSolicitante(ClaimsPrincipal user) =>
        TieneModuloImagenologia(user) && user.IsInRole("IMG_MEDICO_SOLICITANTE");

    private static bool TieneModuloImagenologia(ClaimsPrincipal user) =>
        user.FindAll("modulo").Any(claim => string.Equals(claim.Value, "IMG", StringComparison.Ordinal));

    public static bool EsServicioModuloSolicitante(ClaimsPrincipal user) =>
        user.IsInRole(RolServicio) && user.FindAll("modulo")
            .Any(claim => ModulosSolicitantes.Contains(claim.Value));

    public static bool ServicioPuedeInvocarModulo(ClaimsPrincipal user, string? moduloOrigen) =>
        user.IsInRole(RolServicio) && !string.IsNullOrWhiteSpace(moduloOrigen) &&
        ModulosSolicitantes.Contains(moduloOrigen) &&
        user.FindAll("modulo").Any(claim => string.Equals(
            claim.Value, moduloOrigen, StringComparison.Ordinal));

    public static bool EsModuloSolicitante(string? moduloOrigen) =>
        !string.IsNullOrWhiteSpace(moduloOrigen) && ModulosSolicitantes.Contains(moduloOrigen);
}
