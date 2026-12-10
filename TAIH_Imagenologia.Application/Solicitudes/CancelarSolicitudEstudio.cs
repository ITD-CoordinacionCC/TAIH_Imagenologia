using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record CancelarSolicitudEstudioCommand(
    string? FolioSolicitud,
    string? MotivoCancelacion) : IRequest<SolicitudCancelada>;

public sealed record SolicitudCancelada(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estado,
    string MotivoCancelacion,
    DateTimeOffset FechaActualizacion);

public sealed class CancelacionConflictException(string message) : Exception(message);

public sealed class CancelarSolicitudEstudioHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<CancelarSolicitudEstudioCommand, SolicitudCancelada>
{
    public async Task<SolicitudCancelada> Handle(
        CancelarSolicitudEstudioCommand request,
        CancellationToken cancellationToken)
    {
        var folio = Requerido(request.FolioSolicitud, "folioSolicitud", 32);
        var motivo = Requerido(request.MotivoCancelacion, "motivoCancelacion", 2000);
        var resultado = await solicitudes.CancelarSolicitudAsync(folio, motivo, cancellationToken);

        return resultado.Estado switch
        {
            EstadoCancelacionSolicitud.Cancelada or EstadoCancelacionSolicitud.YaCancelada =>
                new SolicitudCancelada(
                    resultado.SolicitudId!.Value,
                    resultado.FolioSolicitud!,
                    "CANCELADA",
                    resultado.MotivoCancelacion!,
                    new DateTimeOffset(DateTime.SpecifyKind(
                        resultado.ActualizadaEnUtc!.Value, DateTimeKind.Utc))),
            EstadoCancelacionSolicitud.SolicitudNoEncontrada =>
                throw new SolicitudNoEncontradaException(folio),
            EstadoCancelacionSolicitud.EstadoNoCancelable =>
                throw new CancelacionConflictException(
                    "Solo se pueden cancelar solicitudes SOLICITADA o PROGRAMADA."),
            EstadoCancelacionSolicitud.AgendaNoEncontrada =>
                throw new CancelacionConflictException(
                    "La solicitud está PROGRAMADA, pero no se encontró su agenda activa."),
            _ => throw new InvalidOperationException("No se pudo cancelar la solicitud.")
        };
    }

    private static string Requerido(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new SolicitudInvalidaException($"{field} es obligatorio.");
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new SolicitudInvalidaException($"{field} no puede exceder {maxLength} caracteres.");
        return normalized;
    }
}
