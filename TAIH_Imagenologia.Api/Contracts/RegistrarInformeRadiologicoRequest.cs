namespace TAIH_Imagenologia.Api.Contracts;

public sealed class RegistrarInformeRadiologicoRequest
{
    public RegistrarInformeRadiologicoData? Data { get; init; }
}

public sealed class RegistrarInformeRadiologicoData
{
    public string? Type { get; init; }
    public RegistrarInformeRadiologicoAttributes? Attributes { get; init; }
}

public sealed class RegistrarInformeRadiologicoAttributes
{
    public string? RadiologoUuid { get; init; }
    public string? Hallazgos { get; init; }
    public string? Impresion { get; init; }
}
