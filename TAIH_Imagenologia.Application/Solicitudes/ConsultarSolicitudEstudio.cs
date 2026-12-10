using System.Globalization;
using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record ConsultarSolicitudEstudioQuery(string FolioSolicitud)
    : IRequest<SolicitudConsultada?>;

public sealed record SolicitudConsultada(
    Guid SolicitudId,
    string FolioSolicitud,
    string Estudio,
    string Estado,
    string FechaActualizacion,
    RealizacionConsultada? Realizacion,
    InformeConsultado? Informe,
    string? MotivoCancelacion);

public sealed record RealizacionConsultada(
    string AccessionNumber,
    string DicomStudyInstanceUid,
    string PacsStudyId,
    string RealizadoEn);

public sealed record InformeConsultado(
    long InformeId,
    string RadiologoUuid,
    string Hallazgos,
    string Impresion,
    string FechaInterpretacion,
    bool Firmado);

public sealed class ConsultarSolicitudEstudioHandler(ISolicitudRepository solicitudes)
    : IRequestHandler<ConsultarSolicitudEstudioQuery, SolicitudConsultada?>
{
    public async Task<SolicitudConsultada?> Handle(
        ConsultarSolicitudEstudioQuery request,
        CancellationToken cancellationToken)
    {
        var solicitud = await solicitudes.ObtenerPorFolioAsync(request.FolioSolicitud, cancellationToken);
        if (solicitud is null) return null;

        var codigoEstudio = await solicitudes.ObtenerCodigoEstudioAsync(
            solicitud.EstudioCatalogoId, cancellationToken) ?? string.Empty;
        var realizacion = await solicitudes.ObtenerRealizacionAsync(solicitud.Id, cancellationToken);
        var informe = await solicitudes.ObtenerInformeAsync(solicitud.Id, cancellationToken);
        var zonaMexico = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Central Standard Time (Mexico)" : "America/Mexico_City");
        var fechaUtc = DateTime.SpecifyKind(solicitud.ActualizadaEn, DateTimeKind.Utc);
        var fechaLocal = TimeZoneInfo.ConvertTimeFromUtc(fechaUtc, zonaMexico);

        return new SolicitudConsultada(
            solicitud.SolicitudUuid,
            solicitud.FolioSolicitud,
            codigoEstudio,
            CrearSolicitudEstudioHandler.EstadoApi(solicitud.Estado),
            fechaLocal.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
            realizacion,
            informe,
            solicitud.MotivoCancelacion);
    }
}
