using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TAIH_Imagenologia.Infraestructura.Persistence;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api/health/database")]
public sealed class DatabaseHealthController(ImagenologiaDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { estado = "desconectada" });
        }

        return Ok(new { estado = "conectada", baseDeDatos = "hsp_imagenologia" });
    }
}
