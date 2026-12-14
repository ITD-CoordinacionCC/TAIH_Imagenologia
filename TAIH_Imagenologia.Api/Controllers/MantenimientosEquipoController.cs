using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Api.Contracts;
using TAIH_Imagenologia.Api.Security;
using TAIH_Imagenologia.Application.Equipos;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Authorize(Policy = ImgAuthorizationPolicies.Personal)]
[Route("api/equipos/{equipoId:long}/mantenimientos")]
public sealed class MantenimientosEquipoController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = ImgAuthorizationPolicies.Administrador)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        long equipoId,
        [FromBody] CrearMantenimientoEquipoRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "mantenimientoEquipo", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'mantenimientoEquipo'." });
        if (data.Attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new CrearMantenimientoEquipoCommand(
                equipoId,
                data.Attributes.Tipo,
                data.Attributes.InicioProgramado,
                data.Attributes.FinProgramado,
                data.Attributes.Observaciones,
                data.Attributes.ResponsableId), cancellationToken);
            return CreatedAtAction(nameof(Listar), new { equipoId }, new { data = Mapear(result) });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (EquipoNoEncontradoException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (MantenimientoConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Listar(long equipoId, CancellationToken cancellationToken)
    {
        try
        {
            var mantenimientos = await sender.Send(
                new ListarMantenimientosEquipoQuery(equipoId), cancellationToken);
            return Ok(new { data = mantenimientos.Select(Mapear) });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (EquipoNoEncontradoException exception)
        {
            return NotFound(new { error = exception.Message });
        }
    }

    [HttpPatch("{mantenimientoId:long}")]
    [Authorize(Policy = ImgAuthorizationPolicies.Administrador)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarEstado(
        long equipoId,
        long mantenimientoId,
        [FromBody] CambiarEstadoMantenimientoRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "mantenimientoEquipo", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'mantenimientoEquipo'." });
        if (data.Attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new CambiarEstadoMantenimientoCommand(
                equipoId, mantenimientoId, data.Attributes.Estado), cancellationToken);
            return Ok(new { data = Mapear(result) });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (EquipoNoEncontradoException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (MantenimientoNoEncontradoException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (MantenimientoConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    private static object Mapear(MantenimientoProgramado mantenimiento) => new
    {
        type = "mantenimientoEquipo",
        id = mantenimiento.MantenimientoId.ToString(),
        attributes = new
        {
            equipoId = mantenimiento.EquipoId,
            equipo = mantenimiento.Equipo,
            tipo = mantenimiento.Tipo,
            estado = mantenimiento.Estado,
            inicioProgramado = mantenimiento.InicioProgramado,
            finProgramado = mantenimiento.FinProgramado,
            observaciones = mantenimiento.Observaciones,
            responsableId = mantenimiento.ResponsableId
        }
    };
}
