using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record RegistrarInformeRadiologicoCommand(
    string? FolioSolicitud,
    string? RadiologoUuid,
    string? Hallazgos,
    string? Impresion) : IRequest<InformeRegistrado>;

public sealed record InformeRegistrado(
    Guid SolicitudId,
    string FolioSolicitud,
    string EstadoSolicitud,
    long InformeId,
    string RadiologoUuid,
    string Hallazgos,
    string Impresion,
    DateTimeOffset FechaInterpretacion);

public sealed class InformeConflictException(string message) : Exception(message);

public sealed class RegistrarInformeRadiologicoHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<RegistrarInformeRadiologicoCommand, InformeRegistrado>
{
    public async Task<InformeRegistrado> Handle(
        RegistrarInformeRadiologicoCommand request,
        CancellationToken cancellationToken)
    {
        var folio = Requerido(request.FolioSolicitud, "folioSolicitud", 32);
        var radiologo = Requerido(request.RadiologoUuid, "radiologoUuid", 100);
        if (!Guid.TryParse(radiologo, out var radiologoUuid))
            throw new SolicitudInvalidaException("radiologoUuid debe ser un UUID válido.");

        var hallazgos = Requerido(request.Hallazgos, "hallazgos", 20000);
        var impresion = Requerido(request.Impresion, "impresion", 10000);

        var solicitud = await solicitudes.ObtenerPorFolioAsync(folio, cancellationToken)
            ?? throw new SolicitudNoEncontradaException(folio);
        if (!string.Equals(solicitud.Estado, "REALIZADA", StringComparison.OrdinalIgnoreCase))
            throw new InformeConflictException("Solo se puede registrar un informe para una solicitud REALIZADA.");

        var resultado = await solicitudes.RegistrarInformeAsync(
            folio, radiologoUuid.ToString(), hallazgos, impresion, cancellationToken);

        return resultado.Estado switch
        {
            EstadoRegistroInforme.Registrado => new InformeRegistrado(
                solicitud.SolicitudUuid,
                solicitud.FolioSolicitud,
                "INFORMADA",
                resultado.InformeId!.Value,
                radiologoUuid.ToString(),
                hallazgos,
                impresion,
                new DateTimeOffset(DateTime.SpecifyKind(resultado.FechaFirmaUtc!.Value, DateTimeKind.Utc))),
            EstadoRegistroInforme.SolicitudNoEncontrada => throw new SolicitudNoEncontradaException(folio),
            EstadoRegistroInforme.EstadoNoRealizado => throw new InformeConflictException(
                "La solicitud ya no está en estado REALIZADA."),
            EstadoRegistroInforme.RealizacionNoEncontrada => throw new InformeConflictException(
                "No se encontró la realización del estudio."),
            EstadoRegistroInforme.YaInformada => throw new InformeConflictException(
                "La solicitud ya tiene un informe firmado."),
            _ => throw new InvalidOperationException("No se pudo registrar el informe radiológico.")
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
