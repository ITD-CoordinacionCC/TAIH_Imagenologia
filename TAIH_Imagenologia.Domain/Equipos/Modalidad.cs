namespace TAIH_Imagenologia.Domain.Equipos;

public sealed class Modalidad
{
    public long Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public bool Activa { get; private set; }

    private Modalidad() { }
}
