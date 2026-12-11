namespace TAIH_Imagenologia.Application.Solicitudes;

public interface IAtencionPacienteRepository
{
    Task<AtencionPacienteDatos?> ObtenerPorSolicitudAsync(long solicitudId, CancellationToken cancellationToken);
    Task<ResultadoGuardarAtencionPaciente> GuardarAsync(
        string folioSolicitud,
        AtencionPacienteEntrada entrada,
        CancellationToken cancellationToken);
}

public sealed record AtencionPacienteEntrada(
    bool IdentidadVerificada,
    bool PreparacionConfirmada,
    bool ExplicacionProporcionada,
    bool AsistenciaRequerida,
    bool AsistenciaProporcionada,
    string? Observaciones,
    string? ResponsableId);

public sealed record AtencionPacienteDatos(
    bool IdentidadVerificada,
    bool PreparacionConfirmada,
    bool ExplicacionProporcionada,
    bool AsistenciaRequerida,
    bool AsistenciaProporcionada,
    string? Observaciones,
    string? ResponsableId,
    DateTime ActualizadaEn);

public enum EstadoGuardarAtencionPaciente
{
    Guardada,
    SolicitudNoEncontrada,
    SolicitudNoProgramada
}

public sealed record ResultadoGuardarAtencionPaciente(
    EstadoGuardarAtencionPaciente Estado,
    AtencionPacienteDatos? Atencion = null);
