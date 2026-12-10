namespace TAIH_Imagenologia.Application.Equipos;

public interface IMantenimientoEquipoRepository
{
    Task<ResultadoCrearMantenimiento> CrearAsync(
        long equipoId,
        string tipo,
        DateTime inicioUtc,
        DateTime finUtc,
        string? observaciones,
        string? responsableId,
        CancellationToken cancellationToken);

    Task<ResultadoConsultarMantenimientos> ListarAsync(long equipoId, CancellationToken cancellationToken);

    Task<ResultadoActualizarMantenimiento> CambiarEstadoAsync(
        long equipoId,
        long mantenimientoId,
        string estado,
        CancellationToken cancellationToken);
}

public sealed record MantenimientoProgramado(
    long MantenimientoId,
    long EquipoId,
    string Equipo,
    string Tipo,
    string Estado,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string? Observaciones,
    string? ResponsableId);

public enum EstadoCrearMantenimiento
{
    Creado,
    EquipoNoEncontrado,
    EquipoNoOperativo,
    PeriodoOcupado
}

public sealed record ResultadoCrearMantenimiento(
    EstadoCrearMantenimiento Estado,
    MantenimientoProgramado? Mantenimiento = null);

public enum EstadoConsultarMantenimientos
{
    EquipoEncontrado,
    EquipoNoEncontrado
}

public sealed record ResultadoConsultarMantenimientos(
    EstadoConsultarMantenimientos Estado,
    IReadOnlyList<MantenimientoProgramado> Mantenimientos);

public enum EstadoActualizarMantenimiento
{
    Actualizado,
    EquipoNoEncontrado,
    MantenimientoNoEncontrado,
    EstadoNoPermitido
}

public sealed record ResultadoActualizarMantenimiento(
    EstadoActualizarMantenimiento Estado,
    MantenimientoProgramado? Mantenimiento = null);
