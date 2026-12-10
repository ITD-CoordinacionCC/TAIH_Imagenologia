using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record ProgramarSolicitudEstudioCommand(
    string? FolioSolicitud,
    long EquipoId,
    DateTimeOffset FechaHoraInicio) : IRequest<ProgramacionCreada>;

public sealed record ProgramacionCreada(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estado,
    long AgendaId,
    long EquipoId,
    string Equipo,
    string? Sala,
    DateTimeOffset Inicio,
    DateTimeOffset Fin);

public enum EstadoReservaEquipo
{
    Reservada,
    SolicitudNoEncontrada,
    SolicitudNoProgramable,
    EquipoNoEncontrado,
    EquipoNoOperativo,
    ModalidadIncompatible,
    EquipoEnMantenimiento,
    HorarioOcupado
}

public sealed record ResultadoReservarEquipo(
    EstadoReservaEquipo Estado,
    long? AgendaId = null,
    string? CodigoEquipo = null,
    string? Sala = null);

public sealed class ProgramarSolicitudEstudioHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ProgramarSolicitudEstudioCommand, ProgramacionCreada>
{
    public async Task<ProgramacionCreada> Handle(
        ProgramarSolicitudEstudioCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FolioSolicitud))
            throw new SolicitudInvalidaException("folioSolicitud es obligatorio.");
        if (request.EquipoId <= 0)
            throw new SolicitudInvalidaException("equipoId debe ser mayor que cero.");
        if (request.FechaHoraInicio == default)
            throw new SolicitudInvalidaException("fechaHoraInicio es obligatoria.");

        var inicioUtc = request.FechaHoraInicio.UtcDateTime;
        if (inicioUtc <= DateTime.UtcNow)
            throw new SolicitudInvalidaException("fechaHoraInicio debe ser futura.");

        var folio = request.FolioSolicitud.Trim();
        var solicitud = await solicitudes.ObtenerPorFolioAsync(folio, cancellationToken)
            ?? throw new SolicitudNoEncontradaException(folio);

        if (!string.Equals(solicitud.Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
            throw new ProgramacionConflictException("La solicitud ya no está pendiente de programación.");

        var duracion = await solicitudes.ObtenerDuracionEstudioAsync(
            solicitud.EstudioCatalogoId, cancellationToken);
        if (duracion is null or <= 0)
            throw new InvalidOperationException("El estudio no tiene una duración válida en el catálogo.");

        var finUtc = inicioUtc.AddMinutes(duracion.Value);
        var resultado = await solicitudes.ReservarEquipoAsync(
            solicitud.Id,
            request.EquipoId,
            inicioUtc,
            finUtc,
            cancellationToken);

        return resultado.Estado switch
        {
            EstadoReservaEquipo.Reservada => new ProgramacionCreada(
                solicitud.SolicitudUuid,
                solicitud.FolioSolicitud,
                "PROGRAMADA",
                resultado.AgendaId!.Value,
                request.EquipoId,
                resultado.CodigoEquipo!,
                resultado.Sala,
                new DateTimeOffset(inicioUtc),
                new DateTimeOffset(finUtc)),
            EstadoReservaEquipo.SolicitudNoEncontrada => throw new SolicitudNoEncontradaException(folio),
            EstadoReservaEquipo.EquipoNoEncontrado => throw new EquipoNoEncontradoException(request.EquipoId),
            EstadoReservaEquipo.SolicitudNoProgramable => throw new ProgramacionConflictException(
                "La solicitud ya fue programada o cambió de estado; consulta su estado actual."),
            EstadoReservaEquipo.EquipoNoOperativo => throw new ProgramacionConflictException(
                "El equipo no está operativo."),
            EstadoReservaEquipo.ModalidadIncompatible => throw new ProgramacionConflictException(
                "El equipo no corresponde a la modalidad del estudio solicitado."),
            EstadoReservaEquipo.EquipoEnMantenimiento => throw new ProgramacionConflictException(
                "El equipo tiene mantenimiento durante el horario solicitado."),
            EstadoReservaEquipo.HorarioOcupado => throw new ProgramacionConflictException(
                "El equipo ya tiene una reservación que se cruza con ese horario."),
            _ => throw new InvalidOperationException("No se pudo reservar el equipo.")
        };
    }
}
