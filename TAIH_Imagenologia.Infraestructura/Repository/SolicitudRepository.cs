using Microsoft.EntityFrameworkCore;
using Npgsql;
using TAIH_Imagenologia.Application.Solicitudes;
using TAIH_Imagenologia.Domain.Solicitudes;
using TAIH_Imagenologia.Domain.Entidades.Pacientes;
using TAIH_Imagenologia.Domain.Entidades.Personal;
using TAIH_Imagenologia.Infraestructura.Context;

namespace TAIH_Imagenologia.Infraestructura.Repository;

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

    public Task<PacienteReferencia?> ObtenerPacienteReferenciaAsync(
        Guid pacienteUuid, CancellationToken cancellationToken) =>
        dbContext.PacientesReferencia.AsNoTracking()
            .SingleOrDefaultAsync(paciente => paciente.PacienteUuid == pacienteUuid, cancellationToken);

    public async Task<IReadOnlyList<PacienteReferencia>> ListarPacientesReferenciaAsync(
        CancellationToken cancellationToken) =>
        await dbContext.PacientesReferencia.AsNoTracking()
            .OrderBy(paciente => paciente.NombreCompleto)
            .ToListAsync(cancellationToken);

    public Task<PersonalReferencia?> ObtenerPersonalReferenciaAsync(
        Guid personalUuid, CancellationToken cancellationToken) =>
        dbContext.PersonalReferencia.AsNoTracking()
            .SingleOrDefaultAsync(personal => personal.PersonalUuid == personalUuid, cancellationToken);

    public async Task<IReadOnlyList<PersonalReferencia>> ListarPersonalReferenciaAsync(
        CancellationToken cancellationToken) =>
        await dbContext.PersonalReferencia.AsNoTracking()
            .OrderBy(personal => personal.NombreCompleto)
            .ToListAsync(cancellationToken);

    public Task<EstudioCatalogo?> ObtenerEstudioActivoAsync(string codigo, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .SingleOrDefaultAsync(estudio => estudio.Codigo == codigo && estudio.Activo, cancellationToken);

    public Task<string?> ObtenerCodigoEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .Where(estudio => estudio.Id == estudioCatalogoId)
            .Select(estudio => estudio.Codigo)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<string?> ObtenerNombreEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .Where(estudio => estudio.Id == estudioCatalogoId)
            .Select(estudio => estudio.Nombre)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<int?> ObtenerDuracionEstudioAsync(long estudioCatalogoId, CancellationToken cancellationToken) =>
        dbContext.CatalogoEstudios.AsNoTracking()
            .Where(estudio => estudio.Id == estudioCatalogoId)
            .Select(estudio => (int?)estudio.DuracionMinutos)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> ExisteModalidadActivaAsync(string codigo, CancellationToken cancellationToken) =>
        dbContext.Modalidades.AsNoTracking()
            .AnyAsync(modalidad => modalidad.Activa && modalidad.Codigo == codigo, cancellationToken);

    public async Task<IReadOnlyList<EstudioProgramacionItem>> ListarEstudiosActivosAsync(
        string? modalidadCodigo,
        CancellationToken cancellationToken)
    {
        var query =
            from estudio in dbContext.CatalogoEstudios.AsNoTracking()
            join modalidad in dbContext.Modalidades.AsNoTracking()
                on estudio.ModalidadId equals modalidad.Id
            where estudio.Activo && modalidad.Activa
            select new { estudio, modalidad };

        if (modalidadCodigo is not null)
            query = query.Where(item => item.modalidad.Codigo == modalidadCodigo);

        return await query
            .OrderBy(item => item.modalidad.Codigo)
            .ThenBy(item => item.estudio.Nombre)
            .Select(item => new EstudioProgramacionItem(
                item.estudio.Id,
                item.estudio.Codigo,
                item.estudio.Nombre,
                item.modalidad.Codigo,
                item.modalidad.Nombre,
                item.estudio.DuracionMinutos,
                item.estudio.RequiereContraste,
                item.estudio.Indicaciones))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EquipoProgramacionItem>> ListarEquiposAsync(
        string modalidadCodigo,
        bool incluirNoOperativos,
        CancellationToken cancellationToken)
    {
        var query =
            from equipo in dbContext.Equipos.AsNoTracking()
            join modalidad in dbContext.Modalidades.AsNoTracking()
                on equipo.ModalidadId equals modalidad.Id
            where modalidad.Activa && modalidad.Codigo == modalidadCodigo
            select new { equipo, modalidad };

        if (!incluirNoOperativos)
            query = query.Where(item => item.equipo.Estado == "operativo");

        return await query
            .OrderBy(item => item.equipo.Nombre)
            .Select(item => new EquipoProgramacionItem(
                item.equipo.Id,
                item.equipo.Codigo,
                item.equipo.Nombre,
                item.modalidad.Codigo,
                item.modalidad.Nombre,
                item.equipo.Sala,
                item.equipo.Estado))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProgramacionConsultada?> ObtenerProgramacionAsync(
        long solicitudId,
        CancellationToken cancellationToken)
    {
        var row = await (
            from agenda in dbContext.AgendaEquipos.AsNoTracking()
            join equipo in dbContext.Equipos.AsNoTracking() on agenda.EquipoId equals equipo.Id
            where agenda.SolicitudId == solicitudId
            select new
            {
                agenda.Id,
                agenda.EquipoId,
                equipo.Nombre,
                equipo.Sala,
                agenda.Estado,
                agenda.Inicio,
                agenda.Fin
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null) return null;
        return new ProgramacionConsultada(
            row.Id,
            row.EquipoId,
            row.Nombre,
            row.Sala,
            row.Estado,
            DateTime.SpecifyKind(row.Inicio, DateTimeKind.Utc).ToString("O"),
            DateTime.SpecifyKind(row.Fin, DateTimeKind.Utc).ToString("O"));
    }

    public Task<long> ContarSolicitudesAsync(
        string? estado,
        string? moduloOrigen,
        string? prioridad,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Solicitudes.AsNoTracking().AsQueryable();
        var prioridadInterna = prioridad?.ToLowerInvariant();
        if (estado is not null) query = query.Where(solicitud => solicitud.Estado == estado);
        if (moduloOrigen is not null) query = query.Where(solicitud => solicitud.ModuloOrigen == moduloOrigen);
        if (prioridadInterna is not null) query = query.Where(solicitud => solicitud.Prioridad == prioridadInterna);
        return query.LongCountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SolicitudListadoDatos>> ListarSolicitudesAsync(
        string? estado,
        string? moduloOrigen,
        string? prioridad,
        int offset,
        int limite,
        CancellationToken cancellationToken)
    {
        var prioridadInterna = prioridad?.ToLowerInvariant();
        var query =
            from solicitud in dbContext.Solicitudes.AsNoTracking()
            join estudio in dbContext.CatalogoEstudios.AsNoTracking()
                on solicitud.EstudioCatalogoId equals estudio.Id
            select new { solicitud, estudio };

        if (estado is not null) query = query.Where(item => item.solicitud.Estado == estado);
        if (moduloOrigen is not null) query = query.Where(item => item.solicitud.ModuloOrigen == moduloOrigen);
        if (prioridadInterna is not null) query = query.Where(item => item.solicitud.Prioridad == prioridadInterna);

        return await query
            .OrderBy(item => item.solicitud.Estado == "SOLICITADA" || item.solicitud.Estado == "PROGRAMADA" ? 0 : 1)
            .ThenBy(item => item.solicitud.Prioridad == "critica" ? 0 : item.solicitud.Prioridad == "urgente" ? 1 : 2)
            .ThenByDescending(item => item.solicitud.ActualizadaEn)
            .ThenByDescending(item => item.solicitud.Id)
            .Skip(offset)
            .Take(limite)
            .Select(item => new SolicitudListadoDatos(
                item.solicitud.SolicitudUuid,
                item.solicitud.FolioSolicitud,
                item.solicitud.ModuloOrigen,
                item.solicitud.SolicitudExternaId,
                item.solicitud.FolioReferencia,
                item.solicitud.PacienteIdExterno,
                item.solicitud.MedicoSolicitanteId,
                item.estudio.Codigo,
                item.solicitud.Prioridad,
                item.solicitud.Estado,
                item.solicitud.Indicaciones,
                item.solicitud.MotivoDevolucion,
                item.solicitud.MotivoCancelacion,
                item.solicitud.ActualizadaEn))
            .ToListAsync(cancellationToken);
    }

    public async Task<RealizacionConsultada?> ObtenerRealizacionAsync(long solicitudId, CancellationToken cancellationToken)
    {
        var row = await dbContext.EstudiosRealizados.AsNoTracking()
            .Where(estudio => estudio.SolicitudId == solicitudId)
            .Select(estudio => new
            {
                estudio.AccessionNumber,
                estudio.DicomStudyInstanceUid,
                estudio.PacsStudyId,
                estudio.RealizadoEn
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null) return null;
        var realizadoEn = DateTime.SpecifyKind(row.RealizadoEn, DateTimeKind.Utc);
        return new RealizacionConsultada(
            row.AccessionNumber, row.DicomStudyInstanceUid, row.PacsStudyId, realizadoEn.ToString("O"));
    }

    public async Task<InformeConsultado?> ObtenerInformeAsync(long solicitudId, CancellationToken cancellationToken)
    {
        var row = await (
            from informe in dbContext.InformesRadiologicos.AsNoTracking()
            join estudio in dbContext.EstudiosRealizados.AsNoTracking()
                on informe.EstudioRealizadoId equals estudio.Id
            where estudio.SolicitudId == solicitudId
            select new
            {
                informe.Id,
                informe.RadiologoId,
                informe.Hallazgos,
                informe.Impresion,
                informe.Estado,
                informe.CreadoEn,
                informe.FirmadoEn
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null) return null;
        var fecha = DateTime.SpecifyKind(row.FirmadoEn ?? row.CreadoEn, DateTimeKind.Utc);
        return new InformeConsultado(
            row.Id,
            row.RadiologoId,
            row.Hallazgos,
            row.Impresion,
            fecha.ToString("O"),
            string.Equals(row.Estado, "firmado", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<ResultadoRegistrarRealizacion> RegistrarRealizacionAsync(
        string folioSolicitud,
        string accessionNumber,
        string dicomStudyInstanceUid,
        string pacsStudyId,
        string? observaciones,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE folio_solicitud = {folioSolicitud} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoRegistroRealizacion.SolicitudNoEncontrada);
        if (string.Equals(solicitud.Estado, "REALIZADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoRegistroRealizacion.YaRealizada);
        if (!string.Equals(solicitud.Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoRegistroRealizacion.SolicitudNoProgramada);

        var agenda = await dbContext.AgendaEquipos
            .SingleOrDefaultAsync(item => item.SolicitudId == solicitud.Id && item.Estado == "programada", cancellationToken);
        if (agenda is null)
            return new(EstadoRegistroRealizacion.AgendaNoEncontrada);

        var realizado = new EstudioRealizado(
            solicitud.Id, agenda.Id, accessionNumber, dicomStudyInstanceUid, pacsStudyId, observaciones);
        solicitud.MarcarRealizada();
        agenda.MarcarRealizada();
        dbContext.EstudiosRealizados.Add(realizado);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(EstadoRegistroRealizacion.Registrada, realizado.Id, realizado.RealizadoEn);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.Entry(solicitud).State = EntityState.Detached;
            dbContext.Entry(agenda).State = EntityState.Detached;
            dbContext.Entry(realizado).State = EntityState.Detached;
            var duplicada = await dbContext.EstudiosRealizados.AsNoTracking()
                .AnyAsync(item => item.SolicitudId == solicitud.Id, cancellationToken);
            return new(duplicada
                ? EstadoRegistroRealizacion.YaRealizada
                : EstadoRegistroRealizacion.ReferenciaDuplicada);
        }
    }

    public async Task<ResultadoRegistrarInforme> RegistrarInformeAsync(
        string folioSolicitud,
        string radiologoUuid,
        string hallazgos,
        string impresion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE folio_solicitud = {folioSolicitud} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoRegistroInforme.SolicitudNoEncontrada);
        if (string.Equals(solicitud.Estado, "INFORMADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoRegistroInforme.YaInformada);
        if (!string.Equals(solicitud.Estado, "REALIZADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoRegistroInforme.EstadoNoRealizado);

        var estudio = await dbContext.EstudiosRealizados
            .SingleOrDefaultAsync(item => item.SolicitudId == solicitud.Id, cancellationToken);
        if (estudio is null)
            return new(EstadoRegistroInforme.RealizacionNoEncontrada);

        var yaExisteInforme = await dbContext.InformesRadiologicos
            .AnyAsync(item => item.EstudioRealizadoId == estudio.Id, cancellationToken);
        if (yaExisteInforme)
            return new(EstadoRegistroInforme.YaInformada);

        var fechaFirmaUtc = DateTime.UtcNow;
        var informe = new InformeRadiologico(
            estudio.Id, radiologoUuid, hallazgos, impresion, fechaFirmaUtc);
        solicitud.MarcarInformada(fechaFirmaUtc);
        dbContext.InformesRadiologicos.Add(informe);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(EstadoRegistroInforme.Registrado, informe.Id, estudio.Id, fechaFirmaUtc);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.Entry(solicitud).State = EntityState.Detached;
            dbContext.Entry(estudio).State = EntityState.Detached;
            dbContext.Entry(informe).State = EntityState.Detached;
            return new(EstadoRegistroInforme.YaInformada);
        }
    }

    public async Task<ResultadoCancelarSolicitud> CancelarSolicitudAsync(
        string folioSolicitud,
        string motivoCancelacion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE folio_solicitud = {folioSolicitud} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoCancelacionSolicitud.SolicitudNoEncontrada);

        if (string.Equals(solicitud.Estado, "CANCELADA", StringComparison.OrdinalIgnoreCase))
            return new(
                EstadoCancelacionSolicitud.YaCancelada,
                solicitud.SolicitudUuid,
                solicitud.FolioSolicitud,
                solicitud.MotivoCancelacion ?? motivoCancelacion,
                solicitud.ActualizadaEn);

        if (!string.Equals(solicitud.Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(solicitud.Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoCancelacionSolicitud.EstadoNoCancelable);

        if (string.Equals(solicitud.Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
        {
            var agenda = await dbContext.AgendaEquipos.SingleOrDefaultAsync(
                item => item.SolicitudId == solicitud.Id && item.Estado == "programada",
                cancellationToken);
            if (agenda is null)
                return new(EstadoCancelacionSolicitud.AgendaNoEncontrada);
            agenda.Cancelar();
        }

        solicitud.Cancelar(motivoCancelacion);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            EstadoCancelacionSolicitud.Cancelada,
            solicitud.SolicitudUuid,
            solicitud.FolioSolicitud,
            solicitud.MotivoCancelacion,
            solicitud.ActualizadaEn);
    }

    public async Task<ResultadoCambiarEstadoSolicitud> CambiarEstadoSolicitudAsync(
        string folioSolicitud,
        string estadoDestino,
        string? motivoRechazo,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE folio_solicitud = {folioSolicitud} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoCambioSolicitud.SolicitudNoEncontrada);

        if (string.Equals(solicitud.Estado, estadoDestino, StringComparison.OrdinalIgnoreCase))
            return new(
                EstadoCambioSolicitud.YaEstabaEnEseEstado,
                solicitud.SolicitudUuid,
                solicitud.FolioSolicitud,
                solicitud.Estado,
                solicitud.MotivoDevolucion,
                solicitud.ActualizadaEn);

        if (estadoDestino == "RECHAZADA")
        {
            if (!string.Equals(solicitud.Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
                return new(EstadoCambioSolicitud.TransicionNoPermitida);
            solicitud.Rechazar(motivoRechazo!);
        }
        else return new(EstadoCambioSolicitud.TransicionNoPermitida);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(
            EstadoCambioSolicitud.Cambiada,
            solicitud.SolicitudUuid,
            solicitud.FolioSolicitud,
            solicitud.Estado,
            solicitud.MotivoDevolucion,
            solicitud.ActualizadaEn);
    }

    public async Task<ResultadoReservarEquipo> ReservarEquipoAsync(
        long solicitudId,
        long equipoId,
        DateTime inicioUtc,
        DateTime finUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE solicitud_id = {solicitudId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoReservaEquipo.SolicitudNoEncontrada);
        if (!string.Equals(solicitud.Estado, "SOLICITADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoReservaEquipo.SolicitudNoProgramable);

        var equipo = await dbContext.Equipos
            .FromSqlInterpolated($"SELECT * FROM equipos WHERE equipo_id = {equipoId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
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
