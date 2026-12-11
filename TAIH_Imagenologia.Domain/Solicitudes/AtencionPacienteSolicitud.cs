namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class AtencionPacienteSolicitud
{
    public long SolicitudId { get; private set; }
    public bool IdentidadVerificada { get; private set; }
    public bool PreparacionConfirmada { get; private set; }
    public bool ExplicacionProporcionada { get; private set; }
    public bool AsistenciaRequerida { get; private set; }
    public bool AsistenciaProporcionada { get; private set; }
    public string? Observaciones { get; private set; }
    public string? ResponsableId { get; private set; }
    public DateTime ActualizadaEn { get; private set; }

    private AtencionPacienteSolicitud() { }

    public AtencionPacienteSolicitud(
        long solicitudId,
        bool identidadVerificada,
        bool preparacionConfirmada,
        bool explicacionProporcionada,
        bool asistenciaRequerida,
        bool asistenciaProporcionada,
        string? observaciones,
        string? responsableId)
    {
        SolicitudId = solicitudId;
        Actualizar(identidadVerificada, preparacionConfirmada, explicacionProporcionada,
            asistenciaRequerida, asistenciaProporcionada, observaciones, responsableId);
    }

    public void Actualizar(
        bool identidadVerificada,
        bool preparacionConfirmada,
        bool explicacionProporcionada,
        bool asistenciaRequerida,
        bool asistenciaProporcionada,
        string? observaciones,
        string? responsableId)
    {
        IdentidadVerificada = identidadVerificada;
        PreparacionConfirmada = preparacionConfirmada;
        ExplicacionProporcionada = explicacionProporcionada;
        AsistenciaRequerida = asistenciaRequerida;
        AsistenciaProporcionada = asistenciaProporcionada;
        Observaciones = observaciones;
        ResponsableId = responsableId;
        ActualizadaEn = DateTime.UtcNow;
    }
}
