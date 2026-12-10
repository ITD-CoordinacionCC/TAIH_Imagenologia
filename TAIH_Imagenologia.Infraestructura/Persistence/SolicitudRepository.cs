using Microsoft.EntityFrameworkCore;
using Npgsql;
using TAIH_Imagenologia.Application.Solicitudes;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence;

public sealed class SolicitudRepository(ImagenologiaDbContext dbContext) : ISolicitudRepository
{
    public Task<Solicitud?> ObtenerPorOrigenAsync(
        string moduloOrigen, string claveOrigen, CancellationToken cancellationToken) =>
        dbContext.Solicitudes.AsNoTracking()
            .SingleOrDefaultAsync(solicitud =>
                solicitud.ModuloOrigen == moduloOrigen && solicitud.SolicitudExternaId == claveOrigen,
                cancellationToken);

    public Task<Solicitud?> ObtenerPorFolioAsync(string folioSolicitud, CancellationToken cancellationToken) =>
        dbContext.Solicitudes.AsNoTracking()
            .SingleOrDefaultAsync(solicitud => solicitud.FolioSolicitud == folioSolicitud, cancellationToken);

    public Task<EstudioCatalogo?> ObtenerEstudioActivoAsync(string codigo, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .SingleOrDefaultAsync(estudio => estudio.Codigo == codigo && estudio.Activo, cancellationToken);

    public Task<string?> ObtenerCodigoEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .Where(estudio => estudio.Id == estudioCatalogoId)
            .Select(estudio => estudio.Codigo)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<int?> ObtenerDuracionEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .Where(estudio => estudio.Id == estudioCatalogoId)
            .Select(estudio => (int?)estudio.DuracionMinutos)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<ResultadoReservarEquipo> ReservarEquipoAsync(
        long solicitudId,
        long equipoId,
        DateTime inicioUtc,
        DateTime finUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var solicitud = await dbContext.Solicitudes
            .SingleOrDefaultAsync(item => item.Id == solicitudId, cancellationToken);
        if (solicitud is null)
            return new(EstadoReservaEquipo.SolicitudNoEncontrada);
        if (!string.Equals(solicitud.Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoReservaEquipo.SolicitudNoProgramable);

        var equipo = await dbContext.Equipos.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == equipoId, cancellationToken);
        if (equipo is null)
            return new(EstadoReservaEquipo.EquipoNoEncontrado);
        if (!string.Equals(equipo.Estado, "operativo", StringComparison.OrdinalIgnoreCase))
            return new(EstadoReservaEquipo.EquipoNoOperativo);
        if (equipo.ModalidadId != solicitud.ModalidadId)
            return new(EstadoReservaEquipo.ModalidadIncompatible);

        var mantenimientoActivo = await dbContext.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
                SELECT 1
                FROM mantenimientos_equipo
                WHERE equipo_id = {equipoId}
                  AND estado IN ('programado', 'en_proceso')
                  AND inicio_programado < {finUtc}
                  AND fin_programado > {inicioUtc}
            ) AS "Value"
            """).SingleAsync(cancellationToken);
        if (mantenimientoActivo)
            return new(EstadoReservaEquipo.EquipoEnMantenimiento);

        var agenda = new AgendaEquipo(solicitud.Id, equipo.Id, solicitud.ModalidadId, inicioUtc, finUtc);
        solicitud.Programar();
        dbContext.AgendaEquipos.Add(agenda);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(
                EstadoReservaEquipo.Reservada,
                agenda.Id,
                equipo.Codigo,
                equipo.Sala);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException postgresException &&
            postgresException.SqlState is PostgresErrorCodes.ExclusionViolation or PostgresErrorCodes.UniqueViolation)
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.Entry(solicitud).State = EntityState.Detached;
            dbContext.Entry(agenda).State = EntityState.Detached;
            var estado = postgresException.SqlState == PostgresErrorCodes.ExclusionViolation
                ? EstadoReservaEquipo.HorarioOcupado
                : EstadoReservaEquipo.SolicitudNoProgramable;
            return new(estado);
        }
    }

    public async Task<bool> InsertarAsync(Solicitud solicitud, CancellationToken cancellationToken)
    {
        dbContext.Solicitudes.Add(solicitud);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(solicitud).State = EntityState.Detached;
            return false;
        }
    }
}
