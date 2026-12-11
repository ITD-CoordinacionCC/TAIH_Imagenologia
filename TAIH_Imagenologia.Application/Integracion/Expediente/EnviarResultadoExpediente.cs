using System.Globalization;
using MediatR;
using TAIH_Imagenologia.Application.Solicitudes;

namespace TAIH_Imagenologia.Application.Integracion.Expediente;

public sealed record EnviarResultadoExpedienteCommand(string FolioSolicitud)
    : IRequest<ResultadoEnvioExpediente>;

public sealed record ResultadoEnvioExpediente(string FolioDocumento, string Estado, bool Reutilizado);

public sealed record DocumentoAdjuntoExpediente(
    string ModuloOrigen,
    string FolioReferencia,
    string PacienteUuid,
    string TipoDocumento,
    string AutorPersonalUuid,
    string FechaDocumento,
    string Titulo,
    string FolioOrden,
    ReferenciaImagenesExpediente ReferenciaImagenes,
    ContenidoResultadoImagenologia Contenido,
    string? Archivo = null);

public sealed record ReferenciaImagenesExpediente(
    string DicomStudyInstanceUid,
    string PacsStudyId);

public sealed record ContenidoResultadoImagenologia(
    string Estado,
    InformeImagenologiaExpediente Informe);

public sealed record InformeImagenologiaExpediente(string Hallazgos, string Impresion);

public interface IExpedienteDocumentosClient
{
    Task<RespuestaDocumentoExpediente> EnviarAsync(
        DocumentoAdjuntoExpediente documento,
        CancellationToken cancellationToken);
}

public sealed record RespuestaDocumentoExpediente(string FolioDocumento, string Estado, bool Reutilizado);

public sealed class EnvioExpedienteException(string message, bool servicioNoDisponible = false)
    : Exception(message)
{
    public bool ServicioNoDisponible { get; } = servicioNoDisponible;
}

public sealed class EnviarResultadoExpedienteHandler(
    ISolicitudRepository solicitudes,
    IExpedienteDocumentosClient expediente)
    : IRequestHandler<EnviarResultadoExpedienteCommand, ResultadoEnvioExpediente>
{
    public async Task<ResultadoEnvioExpediente> Handle(
        EnviarResultadoExpedienteCommand request,
        CancellationToken cancellationToken)
    {
        var folio = request.FolioSolicitud?.Trim();
        if (string.IsNullOrWhiteSpace(folio))
            throw new SolicitudInvalidaException("folioSolicitud es obligatorio.");

        var solicitud = await solicitudes.ObtenerPorFolioAsync(folio, cancellationToken)
            ?? throw new SolicitudNoEncontradaException(folio);
        if (!string.Equals(solicitud.Estado, "INFORMADA", StringComparison.OrdinalIgnoreCase))
            throw new EnvioExpedienteConflictException("Solo se pueden enviar a Expediente solicitudes INFORMADA.");

        var informe = await solicitudes.ObtenerInformeAsync(solicitud.Id, cancellationToken);
        var realizacion = await solicitudes.ObtenerRealizacionAsync(solicitud.Id, cancellationToken);
        if (informe is null || !informe.Firmado || realizacion is null)
            throw new EnvioExpedienteConflictException(
                "La solicitud debe tener un informe firmado y una realización registrada antes de enviarse.");
        if (!Guid.TryParse(solicitud.PacienteIdExterno, out var pacienteUuid))
            throw new SolicitudInvalidaException("pacienteUuid debe ser el UUID de Expediente Clínico.");
        if (!Guid.TryParse(informe.RadiologoUuid, out var radiologoUuid))
            throw new SolicitudInvalidaException("radiologoUuid debe ser un UUID válido.");

        var titulo = await solicitudes.ObtenerNombreEstudioAsync(solicitud.EstudioCatalogoId, cancellationToken);
        if (string.IsNullOrWhiteSpace(titulo))
            throw new SolicitudInvalidaException("No se encontró el nombre del estudio en el catálogo.");

        var documento = new DocumentoAdjuntoExpediente(
            ModuloOrigen: "IMG",
            FolioReferencia: solicitud.FolioSolicitud,
            PacienteUuid: pacienteUuid.ToString(),
            TipoDocumento: "RESULTADO_IMAGENOLOGIA",
            AutorPersonalUuid: radiologoUuid.ToString(),
            FechaDocumento: FechaLocal(informe.FechaInterpretacion),
            Titulo: titulo,
            FolioOrden: solicitud.FolioSolicitud,
            ReferenciaImagenes: new ReferenciaImagenesExpediente(
                realizacion.DicomStudyInstanceUid,
                realizacion.PacsStudyId),
            Contenido: new ContenidoResultadoImagenologia(
                "INFORMADA",
                new InformeImagenologiaExpediente(informe.Hallazgos, informe.Impresion)));

        var respuesta = await expediente.EnviarAsync(documento, cancellationToken);
        return new ResultadoEnvioExpediente(respuesta.FolioDocumento, respuesta.Estado, respuesta.Reutilizado);
    }

    private static string FechaLocal(string fechaInterpretacion)
    {
        if (!DateTimeOffset.TryParse(fechaInterpretacion, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var fecha))
            throw new SolicitudInvalidaException("No se pudo interpretar la fecha de firma del informe.");

        var zonaMexico = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Central Standard Time (Mexico)" : "America/Mexico_City");
        return TimeZoneInfo.ConvertTime(fecha, zonaMexico).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

public sealed class EnvioExpedienteConflictException(string message) : Exception(message);
