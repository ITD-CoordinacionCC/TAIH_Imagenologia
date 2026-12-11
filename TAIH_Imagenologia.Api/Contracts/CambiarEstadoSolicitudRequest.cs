namespace TAIH_Imagenologia.Api.Contracts;

public sealed class CambiarEstadoSolicitudRequest
{
    public CambiarEstadoSolicitudData? Data { get; init; }
}

public sealed class CambiarEstadoSolicitudData
{
    public string? Type { get; init; }
    public CambiarEstadoSolicitudAttributes? Attributes { get; init; }
}

public sealed class CambiarEstadoSolicitudAttributes
{
    public string? Estado { get; init; }
    public string? MotivoRechazo { get; init; }
}
