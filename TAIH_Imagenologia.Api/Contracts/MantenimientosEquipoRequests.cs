namespace TAIH_Imagenologia.Api.Contracts;

public sealed class CrearMantenimientoEquipoRequest
{
    public MantenimientoEquipoData? Data { get; init; }
}

public sealed class CambiarEstadoMantenimientoRequest
{
    public MantenimientoEstadoData? Data { get; init; }
}

public sealed class MantenimientoEquipoData
{
    public string? Type { get; init; }
    public CrearMantenimientoEquipoAttributes? Attributes { get; init; }
}

public sealed class MantenimientoEstadoData
{
    public string? Type { get; init; }
    public CambiarEstadoMantenimientoAttributes? Attributes { get; init; }
}

public sealed class CrearMantenimientoEquipoAttributes
{
    public string? Tipo { get; init; }
    public DateTimeOffset InicioProgramado { get; init; }
    public DateTimeOffset FinProgramado { get; init; }
    public string? Observaciones { get; init; }
    public string? ResponsableId { get; init; }
}

public sealed class CambiarEstadoMantenimientoAttributes
{
    public string? Estado { get; init; }
}
