using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Api.Security;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class CatalogosController(ISender sender) : ControllerBase
{
    [HttpGet("catalogo/estudios")]
    [Authorize(Policy = ImgAuthorizationPolicies.LecturaModulo)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListarEstudios(
        [FromQuery] string? modalidad,
        CancellationToken cancellationToken)
    {
        try
        {
            var estudios = await sender.Send(new ListarEstudiosActivosQuery(modalidad), cancellationToken);
            return Ok(new
            {
                data = estudios.Select(estudio => new
                {
                    type = "estudioCatalogo",
                    id = estudio.EstudioCatalogoId.ToString(),
                    attributes = new
                    {
                        codigo = estudio.Codigo,
                        nombre = estudio.Nombre,
                        modalidad = estudio.Modalidad,
                        nombreModalidad = estudio.NombreModalidad,
                        duracionMinutos = estudio.DuracionMinutos,
                        requiereContraste = estudio.RequiereContraste,
                        indicaciones = estudio.Indicaciones
                    }
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpGet("equipos")]
    [Authorize(Policy = ImgAuthorizationPolicies.LecturaModulo)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListarEquipos(
        [FromQuery] string? modalidad,
        [FromQuery] bool incluirNoOperativos,
        CancellationToken cancellationToken)
    {
        try
        {
            var equipos = await sender.Send(
                new ListarEquiposPorModalidadQuery(modalidad, incluirNoOperativos), cancellationToken);
            return Ok(new
            {
                data = equipos.Select(equipo => new
                {
                    type = "equipo",
                    id = equipo.EquipoId.ToString(),
                    attributes = new
                    {
                        codigo = equipo.Codigo,
                        nombre = equipo.Nombre,
                        modalidad = equipo.Modalidad,
                        nombreModalidad = equipo.NombreModalidad,
                        sala = equipo.Sala,
                        estado = equipo.Estado
                    }
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }
}
