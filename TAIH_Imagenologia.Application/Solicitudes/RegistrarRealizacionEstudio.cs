using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record RegistrarRealizacionEstudioCommand(
    string? FolioSolicitud,
    string? AccessionNumber,
    string? DicomStudyInstanceUid,
    string? PacsStudyId,
    string? Observaciones) : IRequest<RealizacionRegistrada>;

public sealed record RealizacionRegistrada(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estado,
    long EstudioRealizadoId,
    string AccessionNumber,
    string DicomStudyInstanceUid,
    string PacsStudyId,
    DateTimeOffset RealizadoEn);

public sealed class RealizacionConflictException(string message) : Exception(message);

public sealed class RegistrarRealizacionEstudioHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<RegistrarRealizacionEstudioCommand, RealizacionRegistrada>
{
    public async Task<RealizacionRegistrada> Handle(
        RegistrarRealizacionEstudioCommand request,
        CancellationToken cancellationToken)
    {
        var folio = Requerido(request.FolioSolicitud, "folioSolicitud", 32);
        var accession = Requerido(request.AccessionNumber, "accessionNumber", 80);
        var dicomUid = Requerido(request.DicomStudyInstanceUid, "dicomStudyInstanceUid", 128);
        var pacsId = Requerido(request.PacsStudyId, "pacsStudyId", 128);
        var observaciones = Opcional(request.Observaciones, 4000, "observaciones");

        var solicitud = await solicitudes.ObtenerPorFolioAsync(folio, cancellationToken)
            ?? throw new SolicitudNoEncontradaException(folio);

        if (string.Equals(solicitud.Estado, "REALIZADA", StringComparison.OrdinalIgnoreCase))
            throw new RealizacionConflictException("La solicitud ya tiene registrada su realización.");
        if (!string.Equals(solicitud.Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            throw new RealizacionConflictException("Solo se puede registrar la realización de una solicitud PROGRAMADA.");

        var resultado = await solicitudes.RegistrarRealizacionAsync(
            folio, accession, dicomUid, pacsId, observaciones, cancellationToken);

        return resultado.Estado switch
        {
            EstadoRegistroRealizacion.Registrada => new RealizacionRegistrada(
                solicitud.SolicitudUuid, solicitud.FolioSolicitud, "REALIZADA",
                resultado.EstudioRealizadoId!.Value, accession, dicomUid, pacsId,
                new DateTimeOffset(DateTime.SpecifyKind(resultado.RealizadoEn!.Value, DateTimeKind.Utc))),
            EstadoRegistroRealizacion.SolicitudNoEncontrada => throw new SolicitudNoEncontradaException(folio),
            EstadoRegistroRealizacion.SolicitudNoProgramada => throw new RealizacionConflictException(
                "La solicitud ya no está programada; consulta su estado actual."),
            EstadoRegistroRealizacion.YaRealizada => throw new RealizacionConflictException(
                "La solicitud ya tiene registrada su realización."),
            EstadoRegistroRealizacion.ReferenciaDuplicada => throw new RealizacionConflictException(
                "El estudio ya se registró o alguna referencia DICOM/PACS ya está asociada a otro estudio."),
            EstadoRegistroRealizacion.AgendaNoEncontrada => throw new RealizacionConflictException(
                "No se encontró una agenda activa para esta solicitud."),
            _ => throw new InvalidOperationException("No se pudo registrar la realización del estudio.")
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
