namespace TAIH_Imagenologia.Api.Contracts;

public sealed class CancelarSolicitudEstudioRequest
{
    public CancelarSolicitudData? Data { get; init; }
}

public sealed class CancelarSolicitudData
{
    public string? Type { get; init; }
    public CancelarSolicitudAttributes? Attributes { get; init; }
}

public sealed class CancelarSolicitudAttributes
{
    public string? MotivoCancelacion { get; init; }
}
