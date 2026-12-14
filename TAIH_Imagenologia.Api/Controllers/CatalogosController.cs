using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Api.Security;
using TAIH_Imagenologia.Api.Contracts;
using TAIH_Imagenologia.Application.Equipos;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class CatalogosController(ISender sender) : ControllerBase
{
    [HttpGet("modalidades")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    public async Task<IActionResult> ListarModalidades(CancellationToken cancellationToken)
    {
        var modalidades = await sender.Send(new ListarModalidadesEquipoQuery(), cancellationToken);
        return Ok(new { data = modalidades.Select(m => new { type = "modalidad", id = m.Codigo, attributes = new { codigo = m.Codigo, nombre = m.Nombre } }) });
    }

    [HttpPost("equipos")]
    [Authorize(Policy = ImgAuthorizationPolicies.Administrador)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearEquipo([FromBody] EquipoRequest body, CancellationToken cancellationToken)
    {
        if (body.Data is null || !string.Equals(body.Data.Type, "equipo", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'equipo'." });
        if (body.Data.Attributes is null) return BadRequest(new { error = "data.attributes es obligatorio." });
        var a = body.Data.Attributes;
        try
        {
            var equipo = await sender.Send(new CrearEquipoCommand(a.Codigo, a.Nombre, a.Modalidad, a.Sala, a.Estado), cancellationToken);
            return Created($"/api/equipos?modalidad={Uri.EscapeDataString(equipo.Modalidad)}", new { data = MapearEquipo(equipo) });
        }
        catch (SolicitudInvalidaException ex) { return BadRequest(new { error = ex.Message }); }
        catch (EquipoConflictException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPut("equipos/{equipoId:long}")]
    [Authorize(Policy = ImgAuthorizationPolicies.Administrador)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActualizarEquipo(long equipoId, [FromBody] EquipoRequest body, CancellationToken cancellationToken)
    {
        if (body.Data is null || !string.Equals(body.Data.Type, "equipo", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'equipo'." });
        if (body.Data.Attributes is null) return BadRequest(new { error = "data.attributes es obligatorio." });
        var a = body.Data.Attributes;
        try
        {
            var equipo = await sender.Send(new ActualizarEquipoCommand(equipoId, a.Codigo, a.Nombre, a.Modalidad, a.Sala, a.Estado), cancellationToken);
            return Ok(new { data = MapearEquipo(equipo) });
        }
        catch (SolicitudInvalidaException ex) { return BadRequest(new { error = ex.Message }); }
        catch (EquipoGestionNoEncontradoException ex) { return NotFound(new { error = ex.Message }); }
        catch (EquipoConflictException ex) { return Conflict(new { error = ex.Message }); }
    }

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

    private static object MapearEquipo(EquipoGestionItem equipo) => new
    {
        type = "equipo",
        id = equipo.Id.ToString(),
        attributes = new { codigo = equipo.Codigo, nombre = equipo.Nombre, modalidad = equipo.Modalidad, nombreModalidad = equipo.NombreModalidad, sala = equipo.Sala, estado = equipo.Estado }
    };
}
