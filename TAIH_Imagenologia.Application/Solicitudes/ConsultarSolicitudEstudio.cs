using System.Globalization;
using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record ConsultarSolicitudEstudioQuery(string FolioSolicitud)
    : IRequest<SolicitudConsultada?>;

public sealed record SolicitudConsultada(
    Guid SolicitudId,
    string FolioSolicitud,
    string ModuloOrigen,
    string ClaveOrigen,
    string? FolioReferencia,
    string PacienteUuid,
    PacienteReferenciaConsultada? Paciente,
    string MedicoSolicitanteUuid,
    string? MedicoSolicitanteNombre,
    string Estudio,
    string Prioridad,
    string Estado,
    string FechaActualizacion,
    string? Indicaciones,
    RealizacionConsultada? Realizacion,
    InformeConsultado? Informe,
    ProgramacionConsultada? Programacion,
    AtencionPacienteDatos? AtencionPaciente,
    string? MotivoDevolucion,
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

public sealed record ProgramacionConsultada(
    long AgendaId,
    long EquipoId,
    string Equipo,
    string? Sala,
    string Estado,
    string Inicio,
    string Fin);

public sealed record PacienteReferenciaConsultada(string NumeroExpediente, string NombreCompleto);

public sealed class ConsultarSolicitudEstudioHandler(
    ISolicitudRepository solicitudes,
    IAtencionPacienteRepository atenciones)
    : IRequestHandler<ConsultarSolicitudEstudioQuery, SolicitudConsultada?>
{
    public async Task<SolicitudConsultada?> Handle(
        ConsultarSolicitudEstudioQuery request,
        CancellationToken cancellationToken)
    {
        var solicitud = await solicitudes.ObtenerPorFolioAsync(request.FolioSolicitud, cancellationToken);
        if (solicitud is null) return null;

        var paciente = Guid.TryParse(solicitud.PacienteIdExterno, out var pacienteUuid)
            ? await solicitudes.ObtenerPacienteReferenciaAsync(pacienteUuid, cancellationToken)
            : null;
        var medico = Guid.TryParse(solicitud.MedicoSolicitanteId, out var medicoUuid)
            ? await solicitudes.ObtenerPersonalReferenciaAsync(medicoUuid, cancellationToken)
            : null;

        var codigoEstudio = await solicitudes.ObtenerCodigoEstudioAsync(
            solicitud.EstudioCatalogoId, cancellationToken) ?? string.Empty;
        var realizacion = await solicitudes.ObtenerRealizacionAsync(solicitud.Id, cancellationToken);
        var informe = await solicitudes.ObtenerInformeAsync(solicitud.Id, cancellationToken);
        var programacion = await solicitudes.ObtenerProgramacionAsync(solicitud.Id, cancellationToken);
        var atencionPaciente = await atenciones.ObtenerPorSolicitudAsync(solicitud.Id, cancellationToken);

        return new SolicitudConsultada(
            solicitud.SolicitudUuid,
            solicitud.FolioSolicitud,
            ModuloApi(solicitud.ModuloOrigen),
            solicitud.SolicitudExternaId,
            solicitud.FolioReferencia,
            solicitud.PacienteIdExterno,
            paciente is null ? null : new PacienteReferenciaConsultada(
                paciente.NumeroExpediente, paciente.NombreCompleto),
            solicitud.MedicoSolicitanteId,
            medico?.NombreCompleto,
            codigoEstudio,
            solicitud.Prioridad.ToUpperInvariant(),
            CrearSolicitudEstudioHandler.EstadoApi(solicitud.Estado),
            FechaImagenologia.FormatearLocal(solicitud.ActualizadaEn),
            solicitud.Indicaciones,
            realizacion,
            informe,
            programacion,
            atencionPaciente,
            solicitud.MotivoDevolucion,
            solicitud.MotivoCancelacion);
    }

    internal static string ModuloApi(string modulo) => modulo.ToLowerInvariant() switch
    {
        "urgencias" => "URG",
        "piso_hospitalario" => "HOS",
        "quirofano" => "QX",
        "consulta_externa" => "CE",
        _ => modulo.ToUpperInvariant()
    };
}

public static class FechaImagenologia
{
    public static string FormatearLocal(DateTime fechaUtc)
    {
        var zonaMexico = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Central Standard Time (Mexico)" : "America/Mexico_City");
        var utc = DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, zonaMexico)
            .ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
