namespace TAIH_Imagenologia.Domain.Entidades.Personal;

/// <summary>
/// Proyección local mínima para mostrar nombres de personal identificado por UUID externo.
/// </summary>
public sealed class PersonalReferencia
{
    public Guid PersonalUuid { get; private set; }
    public string NombreCompleto { get; private set; } = string.Empty;

    private PersonalReferencia() { }

    public PersonalReferencia(Guid personalUuid, string nombreCompleto)
    {
        PersonalUuid = personalUuid;
        NombreCompleto = nombreCompleto;
    }
}
