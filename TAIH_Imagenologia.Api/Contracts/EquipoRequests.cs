namespace TAIH_Imagenologia.Api.Contracts;

public sealed class EquipoRequest
{
    public EquipoData? Data { get; init; }
}

public sealed class EquipoData
{
    public string? Type { get; init; }
    public EquipoAttributes? Attributes { get; init; }
}

public sealed class EquipoAttributes
{
    public string? Codigo { get; init; }
    public string? Nombre { get; init; }
    public string? Modalidad { get; init; }
    public string? Sala { get; init; }
    public string? Estado { get; init; }
}
