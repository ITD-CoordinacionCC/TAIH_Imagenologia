namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class InformeRadiologico
{
    public long Id { get; private set; }
    public long EstudioRealizadoId { get; private set; }
    public string RadiologoId { get; private set; } = string.Empty;
    public string Hallazgos { get; private set; } = string.Empty;
    public string Impresion { get; private set; } = string.Empty;
    public string Estado { get; private set; } = "firmado";
    public DateTime CreadoEn { get; private set; }
    public DateTime? FirmadoEn { get; private set; }

    private InformeRadiologico() { }

    public InformeRadiologico(
        long estudioRealizadoId,
        string radiologoId,
        string hallazgos,
        string impresion,
        DateTime fechaFirmaUtc)
    {
        EstudioRealizadoId = estudioRealizadoId;
        RadiologoId = radiologoId;
        Hallazgos = hallazgos;
        Impresion = impresion;
        Estado = "firmado";
        CreadoEn = fechaFirmaUtc;
        FirmadoEn = fechaFirmaUtc;
    }
}
