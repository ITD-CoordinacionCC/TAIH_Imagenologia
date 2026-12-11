namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class EstudioCatalogo
{
    public long Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public long ModalidadId { get; private set; }
    public int DuracionMinutos { get; private set; }
    public string? Indicaciones { get; private set; }
    public bool RequiereContraste { get; private set; }
    public bool Activo { get; private set; }

    private EstudioCatalogo() { }
}
