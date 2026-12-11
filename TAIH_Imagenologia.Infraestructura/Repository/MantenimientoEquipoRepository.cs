using Microsoft.EntityFrameworkCore;
using TAIH_Imagenologia.Application.Equipos;
using TAIH_Imagenologia.Domain.Equipos;
using TAIH_Imagenologia.Infraestructura.Context;

namespace TAIH_Imagenologia.Infraestructura.Repository;

public sealed class MantenimientoEquipoRepository(ImagenologiaDbContext dbContext)
    : IMantenimientoEquipoRepository
{
    public async Task<ResultadoCrearMantenimiento> CrearAsync(
        long equipoId,
        string tipo,
        DateTime inicioUtc,
        DateTime finUtc,
        string? observaciones,
        string? responsableId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Serializa el alta del mantenimiento con la reserva de agenda para este equipo.
        var equipo = await dbContext.Equipos
            .FromSqlInterpolated($"SELECT * FROM equipos WHERE equipo_id = {equipoId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (equipo is null)
            return new(EstadoCrearMantenimiento.EquipoNoEncontrado);
        if (!string.Equals(equipo.Estado, "operativo", StringComparison.OrdinalIgnoreCase))
            return new(EstadoCrearMantenimiento.EquipoNoOperativo);

        var mantenimientoSolapado = await dbContext.MantenimientosEquipo.AnyAsync(item =>
            item.EquipoId == equipoId &&
            (item.Estado == "programado" || item.Estado == "en_proceso") &&
            item.InicioProgramado < finUtc && item.FinProgramado > inicioUtc,
            cancellationToken);
        var agendaSolapada = await dbContext.AgendaEquipos.AnyAsync(item =>
            item.EquipoId == equipoId && item.Estado == "programada" &&
            item.Inicio < finUtc && item.Fin > inicioUtc,
            cancellationToken);
        if (mantenimientoSolapado || agendaSolapada)
            return new(EstadoCrearMantenimiento.PeriodoOcupado);

        var mantenimiento = new MantenimientoEquipo(
            equipoId, tipo, inicioUtc, finUtc, observaciones, responsableId);
        dbContext.MantenimientosEquipo.Add(mantenimiento);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(EstadoCrearMantenimiento.Creado, Mapear(mantenimiento, equipo.Nombre));
    }

    public async Task<ResultadoConsultarMantenimientos> ListarAsync(
        long equipoId,
        CancellationToken cancellationToken)
    {
        var equipo = await dbContext.Equipos.AsNoTracking()
            .Where(item => item.Id == equipoId)
            .Select(item => new { item.Id, item.Nombre })
            .SingleOrDefaultAsync(cancellationToken);
        if (equipo is null)
            return new(EstadoConsultarMantenimientos.EquipoNoEncontrado, []);

        var mantenimientos = await dbContext.MantenimientosEquipo.AsNoTracking()
            .Where(item => item.EquipoId == equipoId)
            .OrderByDescending(item => item.InicioProgramado)
            .Select(item => new MantenimientoProgramado(
                item.Id,
                item.EquipoId,
                equipo.Nombre,
                item.Tipo,
                item.Estado,
                item.InicioProgramado,
                item.FinProgramado,
                item.Observaciones,
                item.ResponsableId))
            .ToListAsync(cancellationToken);
        return new(EstadoConsultarMantenimientos.EquipoEncontrado, mantenimientos);
    }

    public async Task<ResultadoActualizarMantenimiento> CambiarEstadoAsync(
        long equipoId,
        long mantenimientoId,
        string estado,
        CancellationToken cancellationToken)
    {
        var equipoNombre = await dbContext.Equipos.AsNoTracking()
            .Where(item => item.Id == equipoId)
            .Select(item => item.Nombre)
            .SingleOrDefaultAsync(cancellationToken);
        if (equipoNombre is null)
            return new(EstadoActualizarMantenimiento.EquipoNoEncontrado);

        var mantenimiento = await dbContext.MantenimientosEquipo
            .SingleOrDefaultAsync(item => item.Id == mantenimientoId && item.EquipoId == equipoId, cancellationToken);
        if (mantenimiento is null)
            return new(EstadoActualizarMantenimiento.MantenimientoNoEncontrado);

        try
        {
            if (estado == "completado") mantenimiento.Completar();
            else mantenimiento.Cancelar();
        }
        catch (InvalidOperationException)
        {
            return new(EstadoActualizarMantenimiento.EstadoNoPermitido);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new(EstadoActualizarMantenimiento.Actualizado, Mapear(mantenimiento, equipoNombre));
    }

    private static MantenimientoProgramado Mapear(MantenimientoEquipo mantenimiento, string nombreEquipo) => new(
        mantenimiento.Id,
        mantenimiento.EquipoId,
        nombreEquipo,
        mantenimiento.Tipo,
        mantenimiento.Estado,
        mantenimiento.InicioProgramado,
        mantenimiento.FinProgramado,
        mantenimiento.Observaciones,
        mantenimiento.ResponsableId);
}
