using MediatR;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Api.Contracts;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api/solicitudes")]
public sealed class SolicitudesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(SolicitudEstudioDocument<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearSolicitudEstudioRequest body,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(body.Data?.Type, "solicitudEstudio", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'solicitudEstudio'." });

        var attributes = body.Data!.Attributes!;
        try
        {
            var result = await sender.Send(new CrearSolicitudEstudioCommand(
                attributes.ModuloOrigen,
                attributes.ClaveOrigen,
                attributes.FolioReferencia,
                attributes.PacienteUuid,
                attributes.Estudio,
                attributes.Prioridad,
                attributes.MedicoSolicitanteUuid,
                attributes.Indicaciones), cancellationToken);

            var response = new SolicitudEstudioDocument<object>("solicitudEstudio", new
            {
                solicitudId = result.SolicitudId,
                folioSolicitud = result.FolioSolicitud,
                estado = result.Estado
            });

            if (!result.Nueva)
                return Ok(new { data = response });

            var location = $"/api/solicitudes/{Uri.EscapeDataString(result.FolioSolicitud)}";
            return Created(location, new { data = response });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpGet("{folioSolicitud}")]
    [ProducesResponseType(typeof(SolicitudEstudioDocument<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Consultar(string folioSolicitud, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConsultarSolicitudEstudioQuery(folioSolicitud), cancellationToken);
        if (result is null)
            return NotFound(new { error = "No existe una solicitud con ese folio." });

        return Ok(new
        {
            data = new SolicitudEstudioDocument<object>("solicitudEstudio", new
            {
                solicitudId = result.SolicitudId,
                folioSolicitud = result.FolioSolicitud,
                estudio = result.Estudio,
                estado = result.Estado,
                fechaActualizacion = result.FechaActualizacion
            })
        });
    }
}
