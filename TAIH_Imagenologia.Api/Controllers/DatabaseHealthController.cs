using Microsoft.AspNetCore.Mvc;
using MediatR;
using TAIH_Imagenologia.Application.Health;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api/health/database")]
public sealed class DatabaseHealthController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await sender.Send(new ConsultarEstadoBaseDatosQuery(), cancellationToken);

        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { estado = "desconectada" });
        }

        return Ok(new { estado = "conectada", baseDeDatos = "hsp_imagenologia" });
    }
}
