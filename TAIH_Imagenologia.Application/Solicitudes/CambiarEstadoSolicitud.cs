using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record CambiarEstadoSolicitudCommand(
    string? FolioSolicitud,
    string? Estado,
    string? MotivoRechazo) : IRequest<EstadoSolicitudCambiado>;

public sealed record EstadoSolicitudCambiado(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estado,
    string? MotivoRechazo,
    DateTimeOffset FechaActualizacion);

public sealed class CambioEstadoSolicitudConflictException(string message) : Exception(message);

public sealed class CambiarEstadoSolicitudHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<CambiarEstadoSolicitudCommand, EstadoSolicitudCambiado>
{
    public async Task<EstadoSolicitudCambiado> Handle(
        CambiarEstadoSolicitudCommand request,
        CancellationToken cancellationToken)
    {
        var folio = Requerido(request.FolioSolicitud, "folioSolicitud", 32);
        var estado = Requerido(request.Estado, "estado", 24).ToUpperInvariant();
        if (estado != "RECHAZADA")
            throw new SolicitudInvalidaException("Esta operación solo permite rechazar una solicitud.");

        var motivo = Opcional(request.MotivoRechazo, 2000, "motivoRechazo");
        if (estado == "RECHAZADA" && motivo is null)
            throw new SolicitudInvalidaException("motivoRechazo es obligatorio para rechazar una solicitud.");
        var result = await solicitudes.CambiarEstadoSolicitudAsync(folio, estado, motivo, cancellationToken);
        return result.Estado switch
        {
            EstadoCambioSolicitud.Cambiada or EstadoCambioSolicitud.YaEstabaEnEseEstado => new(
                result.SolicitudId!.Value,
                result.FolioSolicitud!,
                result.EstadoActual!,
                result.MotivoRechazo,
                new DateTimeOffset(DateTime.SpecifyKind(result.ActualizadaEnUtc!.Value, DateTimeKind.Utc))),
            EstadoCambioSolicitud.SolicitudNoEncontrada => throw new SolicitudNoEncontradaException(folio),
            EstadoCambioSolicitud.TransicionNoPermitida => throw new CambioEstadoSolicitudConflictException(
                "Solo se puede rechazar una solicitud en estado SOLICITADA."),
            _ => throw new InvalidOperationException("No se pudo cambiar el estado de la solicitud.")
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

    private static string? Opcional(string? value, int maxLength, string field)
    {
        if (value is null) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new SolicitudInvalidaException($"{field} no puede exceder {maxLength} caracteres.");
        return normalized.Length == 0 ? null : normalized;
    }
}
