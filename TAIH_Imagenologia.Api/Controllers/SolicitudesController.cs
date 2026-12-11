using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAIH_Imagenologia.Api.Contracts;
using TAIH_Imagenologia.Api.Security;
using TAIH_Imagenologia.Application.Integracion.Expediente;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Api.Controllers;

[ApiController]
[Route("api/solicitudes")]
public sealed class SolicitudesController(
    ISender sender,
    IConfiguration configuration,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = ImgAuthorizationPolicies.CrearSolicitud)]
    [ProducesResponseType(typeof(SolicitudEstudioDocument<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearSolicitudEstudioRequest body,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(body.Data?.Type, "solicitudEstudio", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'solicitudEstudio'." });

        var attributes = body.Data!.Attributes!;
        if (User.IsInRole(ImgAuthorizationPolicies.RolServicio))
        {
            if (!ImgAuthorizationPolicies.ServicioPuedeInvocarModulo(User, attributes.ModuloOrigen))
                return Forbid();
        }
        else if (!string.Equals(attributes.ModuloOrigen, "IMG", StringComparison.Ordinal) &&
                 !(environment.IsDevelopment() && configuration.GetValue<bool>("Seguridad:PermitirSolicitudesDePrueba")))
        {
            return Forbid();
        }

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

    [HttpGet]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? estado,
        [FromQuery] string? moduloOrigen,
        [FromQuery] string? prioridad,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 25,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await sender.Send(
                new ListarSolicitudesQuery(estado, moduloOrigen, prioridad, pagina, tamano), cancellationToken);
            return Ok(new
            {
                data = result.Solicitudes.Select(solicitud =>
                    new SolicitudEstudioDocument<object>("solicitudEstudio", new
                    {
                        solicitudId = solicitud.SolicitudId,
                        folioSolicitud = solicitud.FolioSolicitud,
                        moduloOrigen = solicitud.ModuloOrigen,
                        claveOrigen = solicitud.ClaveOrigen,
                        folioReferencia = solicitud.FolioReferencia,
                        pacienteUuid = solicitud.PacienteUuid,
                        medicoSolicitanteUuid = solicitud.MedicoSolicitanteUuid,
                        estudio = solicitud.Estudio,
                        prioridad = solicitud.Prioridad,
                        estado = solicitud.Estado,
                        indicaciones = solicitud.Indicaciones,
                        motivoRechazo = solicitud.MotivoDevolucion,
                        motivoCancelacion = solicitud.MotivoCancelacion,
                        fechaActualizacion = solicitud.FechaActualizacion
                    })),
                meta = new
                {
                    pagina = result.Pagina,
                    tamano = result.Tamano,
                    total = result.Total,
                    totalPaginas = result.TotalPaginas
                }
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpGet("{folioSolicitud}")]
    [Authorize(Policy = ImgAuthorizationPolicies.LecturaModulo)]
    [ProducesResponseType(typeof(SolicitudEstudioDocument<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Consultar(string folioSolicitud, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConsultarSolicitudEstudioQuery(folioSolicitud), cancellationToken);
        if (result is null)
            return NotFound(new { error = "No existe una solicitud con ese folio." });
        if (User.IsInRole(ImgAuthorizationPolicies.RolServicio) &&
            !ImgAuthorizationPolicies.ServicioPuedeInvocarModulo(User, result.ModuloOrigen))
            return Forbid();

        return Ok(new
        {
            data = new SolicitudEstudioDocument<object>("solicitudEstudio", new
            {
                solicitudId = result.SolicitudId,
                folioSolicitud = result.FolioSolicitud,
                moduloOrigen = result.ModuloOrigen,
                claveOrigen = result.ClaveOrigen,
                folioReferencia = result.FolioReferencia,
                pacienteUuid = result.PacienteUuid,
                paciente = result.Paciente is null ? null : new
                {
                    numeroExpediente = result.Paciente.NumeroExpediente,
                    nombreCompleto = result.Paciente.NombreCompleto
                },
                medicoSolicitanteUuid = result.MedicoSolicitanteUuid,
                medicoSolicitante = result.MedicoSolicitanteNombre is null ? null : new
                {
                    nombreCompleto = result.MedicoSolicitanteNombre
                },
                estudio = result.Estudio,
                prioridad = result.Prioridad,
                estado = result.Estado,
                fechaActualizacion = result.FechaActualizacion,
                indicaciones = result.Indicaciones,
                motivoRechazo = result.MotivoDevolucion,
                motivoCancelacion = result.MotivoCancelacion,
                programacion = result.Programacion is null ? null : new
                {
                    agendaId = result.Programacion.AgendaId,
                    equipoId = result.Programacion.EquipoId,
                    equipo = result.Programacion.Equipo,
                    sala = result.Programacion.Sala,
                    estado = result.Programacion.Estado,
                    inicio = result.Programacion.Inicio,
                    fin = result.Programacion.Fin
                },
                atencionPaciente = result.AtencionPaciente is null ? null : new
                {
                    identidadVerificada = result.AtencionPaciente.IdentidadVerificada,
                    preparacionConfirmada = result.AtencionPaciente.PreparacionConfirmada,
                    explicacionProporcionada = result.AtencionPaciente.ExplicacionProporcionada,
                    asistenciaRequerida = result.AtencionPaciente.AsistenciaRequerida,
                    asistenciaProporcionada = result.AtencionPaciente.AsistenciaProporcionada,
                    observaciones = result.AtencionPaciente.Observaciones,
                    responsableId = result.AtencionPaciente.ResponsableId,
                    actualizadaEn = DateTime.SpecifyKind(result.AtencionPaciente.ActualizadaEn, DateTimeKind.Utc)
                },
                realizacion = result.Realizacion is null ? null : new
                {
                    accessionNumber = result.Realizacion.AccessionNumber,
                    dicomStudyInstanceUid = result.Realizacion.DicomStudyInstanceUid,
                    pacsStudyId = result.Realizacion.PacsStudyId,
                    realizadoEn = result.Realizacion.RealizadoEn
                },
                informe = result.Informe is null ? null : new
                {
                    informeId = result.Informe.InformeId,
                    radiologoUuid = result.Informe.RadiologoUuid,
                    hallazgos = result.Informe.Hallazgos,
                    impresion = result.Informe.Impresion,
                    fechaInterpretacion = result.Informe.FechaInterpretacion,
                    // Alias solicitados por Urgencias; se conservan los nombres de la guía para Piso.
                    texto = result.Informe.Hallazgos,
                    conclusion = result.Informe.Impresion,
                    fechaInforme = result.Informe.FechaInterpretacion,
                    personalUuid = result.Informe.RadiologoUuid,
                    firmado = result.Informe.Firmado
                }
            })
        });
    }

    [HttpPut("{folioSolicitud}/atencion-paciente")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarAtencionPaciente(
        string folioSolicitud,
        [FromBody] RegistrarAtencionPacienteRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "atencionPacienteSolicitud", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'atencionPacienteSolicitud'." });
        if (data.Attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var attributes = data.Attributes;
            var result = await sender.Send(new RegistrarAtencionPacienteCommand(
                folioSolicitud,
                attributes.IdentidadVerificada,
                attributes.PreparacionConfirmada,
                attributes.ExplicacionProporcionada,
                attributes.AsistenciaRequerida,
                attributes.AsistenciaProporcionada,
                attributes.Observaciones,
                attributes.ResponsableId), cancellationToken);
            return Ok(new
            {
                data = new SolicitudEstudioDocument<object>("atencionPacienteSolicitud", new
                {
                    folioSolicitud = result.FolioSolicitud,
                    identidadVerificada = result.IdentidadVerificada,
                    preparacionConfirmada = result.PreparacionConfirmada,
                    explicacionProporcionada = result.ExplicacionProporcionada,
                    asistenciaRequerida = result.AsistenciaRequerida,
                    asistenciaProporcionada = result.AsistenciaProporcionada,
                    observaciones = result.Observaciones,
                    responsableId = result.ResponsableId,
                    actualizadaEn = result.ActualizadaEn
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (AtencionPacienteConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPatch("{folioSolicitud}/estado")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarEstado(
        string folioSolicitud,
        [FromBody] CambiarEstadoSolicitudRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "cambioEstadoSolicitud", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'cambioEstadoSolicitud'." });
        if (data.Attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new CambiarEstadoSolicitudCommand(
                folioSolicitud, data.Attributes.Estado, data.Attributes.MotivoRechazo), cancellationToken);
            return Ok(new
            {
                data = new SolicitudEstudioDocument<object>("solicitudEstudio", new
                {
                    solicitudId = result.SolicitudId,
                    folioSolicitud = result.FolioSolicitud,
                    estado = result.Estado,
                    motivoRechazo = result.MotivoRechazo,
                    fechaActualizacion = result.FechaActualizacion
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (CambioEstadoSolicitudConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPatch("{folioSolicitud}/cancelacion")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancelar(
        string folioSolicitud,
        [FromBody] CancelarSolicitudEstudioRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "cancelacionSolicitud", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'cancelacionSolicitud'." });
        var attributes = data.Attributes;
        if (attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new CancelarSolicitudEstudioCommand(
                folioSolicitud, attributes.MotivoCancelacion), cancellationToken);

            return Ok(new
            {
                data = new SolicitudEstudioDocument<object>("cancelacionSolicitud", new
                {
                    solicitudId = result.SolicitudId,
                    folioSolicitud = result.FolioSolicitud,
                    estado = result.Estado,
                    motivoCancelacion = result.MotivoCancelacion,
                    fechaActualizacion = result.FechaActualizacion
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (CancelacionConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPost("{folioSolicitud}/informe")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarInforme(
        string folioSolicitud,
        [FromBody] RegistrarInformeRadiologicoRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "informeRadiologico", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'informeRadiologico'." });
        var attributes = data.Attributes;
        if (attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new RegistrarInformeRadiologicoCommand(
                folioSolicitud,
                attributes.RadiologoUuid,
                attributes.Hallazgos,
                attributes.Impresion), cancellationToken);

            var location = $"/api/solicitudes/{Uri.EscapeDataString(folioSolicitud)}";
            return Created(location, new
            {
                data = new SolicitudEstudioDocument<object>("informeRadiologico", new
                {
                    solicitudId = result.SolicitudId,
                    folioSolicitud = result.FolioSolicitud,
                    informeId = result.InformeId,
                    estado = result.EstadoSolicitud,
                    radiologoUuid = result.RadiologoUuid,
                    hallazgos = result.Hallazgos,
                    impresion = result.Impresion,
                    fechaInterpretacion = result.FechaInterpretacion,
                    // Alias solicitados por Urgencias; se conservan los nombres de la guía para Piso.
                    texto = result.Hallazgos,
                    conclusion = result.Impresion,
                    fechaInforme = result.FechaInterpretacion,
                    personalUuid = result.RadiologoUuid
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (InformeConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPost("{folioSolicitud}/realizacion")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarRealizacion(
        string folioSolicitud,
        [FromBody] RegistrarRealizacionEstudioRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "realizacionEstudio", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'realizacionEstudio'." });
        var attributes = data.Attributes;
        if (attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new RegistrarRealizacionEstudioCommand(
                folioSolicitud,
                attributes.AccessionNumber,
                attributes.DicomStudyInstanceUid,
                attributes.PacsStudyId,
                attributes.Observaciones), cancellationToken);

            return Ok(new
            {
                data = new SolicitudEstudioDocument<object>("realizacionEstudio", new
                {
                    solicitudId = result.SolicitudId,
                    folioSolicitud = result.FolioSolicitud,
                    estado = result.Estado,
                    estudioRealizadoId = result.EstudioRealizadoId,
                    accessionNumber = result.AccessionNumber,
                    dicomStudyInstanceUid = result.DicomStudyInstanceUid,
                    pacsStudyId = result.PacsStudyId,
                    realizadoEn = result.RealizadoEn
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (RealizacionConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPost("{folioSolicitud}/programacion")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Programar(
        string folioSolicitud,
        [FromBody] ProgramarSolicitudEstudioRequest body,
        CancellationToken cancellationToken)
    {
        var data = body.Data;
        if (data is null || !string.Equals(data.Type, "programacionSolicitud", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "data.type debe ser 'programacionSolicitud'." });
        var attributes = data.Attributes;
        if (attributes is null)
            return BadRequest(new { error = "data.attributes es obligatorio." });

        try
        {
            var result = await sender.Send(new ProgramarSolicitudEstudioCommand(
                folioSolicitud,
                attributes.EquipoId,
                attributes.FechaHoraInicio), cancellationToken);

            return Ok(new
            {
                data = new SolicitudEstudioDocument<object>("programacionSolicitud", new
                {
                    solicitudId = result.SolicitudId,
                    folioSolicitud = result.FolioSolicitud,
                    estado = result.Estado,
                    agendaId = result.AgendaId,
                    equipoId = result.EquipoId,
                    equipo = result.Equipo,
                    sala = result.Sala,
                    inicio = result.Inicio,
                    fin = result.Fin
                })
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (EquipoNoEncontradoException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ProgramacionConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPost("{folioSolicitud}/envio-expediente")]
    [Authorize(Policy = ImgAuthorizationPolicies.Personal)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> EnviarResultadoAExpediente(
        string folioSolicitud,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await sender.Send(
                new EnviarResultadoExpedienteCommand(folioSolicitud), cancellationToken);
            return Ok(new
            {
                folioSolicitud,
                folioDocumento = result.FolioDocumento,
                estado = result.Estado,
                reutilizado = result.Reutilizado
            });
        }
        catch (SolicitudInvalidaException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (SolicitudNoEncontradaException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (EnvioExpedienteConflictException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (EnvioExpedienteException exception)
        {
            return StatusCode(exception.ServicioNoDisponible
                    ? StatusCodes.Status503ServiceUnavailable
                    : StatusCodes.Status502BadGateway,
                new { error = exception.Message });
        }
    }
}
