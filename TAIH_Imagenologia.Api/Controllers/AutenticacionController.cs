using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AutenticacionController(IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login()
    {
        if (!configuration.GetValue<bool>("Seguridad:SsoHabilitado"))
            return Problem("El inicio de sesión SSO aún no está configurado.", statusCode: StatusCodes.Status503ServiceUnavailable);

        var destino = configuration["Frontend:Url"] ?? "http://localhost:5500/";
        return Challenge(new AuthenticationProperties { RedirectUri = destino }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpGet("logout")]
    public IActionResult Logout()
    {
        if (!configuration.GetValue<bool>("Seguridad:SsoHabilitado"))
            return Redirect(configuration["Frontend:Url"] ?? "http://localhost:5500/");
        var destino = configuration["Frontend:Url"] ?? "http://localhost:5500/";
        return SignOut(
            new AuthenticationProperties { RedirectUri = destino },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [AllowAnonymous]
    [HttpGet("me")]
    public IActionResult Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Unauthorized(new { autenticado = false });

        return Ok(new
        {
            autenticado = true,
            usuario = User.FindFirst("preferred_username")?.Value ?? User.FindFirst("sub")?.Value,
            personalUuid = User.FindFirst("personalUuid")?.Value,
            roles = User.FindAll("rol").Select(claim => claim.Value).Distinct().ToArray(),
            modulos = User.FindAll("modulo").Select(claim => claim.Value).Distinct().ToArray()
        });
    }
}
