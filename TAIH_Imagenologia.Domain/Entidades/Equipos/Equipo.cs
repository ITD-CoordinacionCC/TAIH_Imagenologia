namespace TAIH_Imagenologia.Domain.Equipos;

public sealed class Equipo
{
    public long Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public long ModalidadId { get; private set; }
    public string? Sala { get; private set; }
    public string Estado { get; private set; } = string.Empty;

    private Equipo() { }

    public Equipo(string codigo, string nombre, long modalidadId, string? sala, string estado)
    {
        Actualizar(codigo, nombre, modalidadId, sala, estado);
    }

    public void Actualizar(string codigo, string nombre, long modalidadId, string? sala, string estado)
    {
        Codigo = codigo;
        Nombre = nombre;
        ModalidadId = modalidadId;
        Sala = sala;
        Estado = estado;
    }
}
