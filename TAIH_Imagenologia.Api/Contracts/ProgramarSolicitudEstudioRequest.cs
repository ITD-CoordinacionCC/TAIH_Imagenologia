namespace TAIH_Imagenologia.Api.Contracts;

public sealed class ProgramarSolicitudEstudioRequest
{
    public ProgramacionSolicitudData? Data { get; init; }
}

public sealed class ProgramacionSolicitudData
{
    public string? Type { get; init; }
    public ProgramarSolicitudAttributes? Attributes { get; init; }
}

public sealed class ProgramarSolicitudAttributes
{
    public long EquipoId { get; init; }
    public DateTimeOffset FechaHoraInicio { get; init; }
}
