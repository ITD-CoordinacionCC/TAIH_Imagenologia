using MediatR;

namespace TAIH_Imagenologia.Application.Solicitudes;

public sealed record RegistrarAtencionPacienteCommand(
    string? FolioSolicitud,
    bool IdentidadVerificada,
    bool PreparacionConfirmada,
    bool ExplicacionProporcionada,
    bool AsistenciaRequerida,
    bool AsistenciaProporcionada,
    string? Observaciones,
    string? ResponsableId) : IRequest<AtencionPacienteRegistrada>;

public sealed record AtencionPacienteRegistrada(
    string FolioSolicitud,
    bool IdentidadVerificada,
    bool PreparacionConfirmada,
    bool ExplicacionProporcionada,
    bool AsistenciaRequerida,
    bool AsistenciaProporcionada,
    string? Observaciones,
    string? ResponsableId,
    DateTimeOffset ActualizadaEn);

public sealed class RegistrarAtencionPacienteHandler(IAtencionPacienteRepository atenciones)
    : IRequestHandler<RegistrarAtencionPacienteCommand, AtencionPacienteRegistrada>
{
    public async Task<AtencionPacienteRegistrada> Handle(
        RegistrarAtencionPacienteCommand request,
        CancellationToken cancellationToken)
    {
        var folio = Requerido(request.FolioSolicitud, "folioSolicitud", 32);
        var entrada = new AtencionPacienteEntrada(
            request.IdentidadVerificada,
            request.PreparacionConfirmada,
            request.ExplicacionProporcionada,
            request.AsistenciaRequerida,
            request.AsistenciaProporcionada,
            Opcional(request.Observaciones, 2000, "observaciones"),
            Opcional(request.ResponsableId, 100, "responsableId"));

        var result = await atenciones.GuardarAsync(folio, entrada, cancellationToken);
        if (result.Estado == EstadoGuardarAtencionPaciente.SolicitudNoEncontrada)
            throw new SolicitudNoEncontradaException(folio);
        if (result.Estado == EstadoGuardarAtencionPaciente.SolicitudNoProgramada)
            throw new AtencionPacienteConflictException("La atención del paciente solo se registra cuando la solicitud está PROGRAMADA.");

        var atencion = result.Atencion!;
        return new(
            folio,
            atencion.IdentidadVerificada,
            atencion.PreparacionConfirmada,
            atencion.ExplicacionProporcionada,
            atencion.AsistenciaRequerida,
            atencion.AsistenciaProporcionada,
            atencion.Observaciones,
            atencion.ResponsableId,
            new DateTimeOffset(DateTime.SpecifyKind(atencion.ActualizadaEn, DateTimeKind.Utc)));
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

public sealed class AtencionPacienteConflictException(string message) : Exception(message);
