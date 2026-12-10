namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class EstudioRealizado
{
    public long Id { get; private set; }
    public long SolicitudId { get; private set; }
    public long AgendaId { get; private set; }
    public string Estado { get; private set; } = "realizado";
    public DateTime RealizadoEn { get; private set; }
    public string? Observaciones { get; private set; }
    public string AccessionNumber { get; private set; } = string.Empty;
    public string DicomStudyInstanceUid { get; private set; } = string.Empty;
    public string PacsStudyId { get; private set; } = string.Empty;
    public DateTime CreadoEn { get; private set; }

    private EstudioRealizado() { }

    public EstudioRealizado(
        long solicitudId,
        long agendaId,
        string accessionNumber,
        string dicomStudyInstanceUid,
        string pacsStudyId,
        string? observaciones)
    {
        SolicitudId = solicitudId;
        AgendaId = agendaId;
        AccessionNumber = accessionNumber;
        DicomStudyInstanceUid = dicomStudyInstanceUid;
        PacsStudyId = pacsStudyId;
        Observaciones = observaciones;
        RealizadoEn = DateTime.UtcNow;
    }
}
