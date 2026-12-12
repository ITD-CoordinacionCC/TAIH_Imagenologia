using Microsoft.EntityFrameworkCore;
using Npgsql;
using TAIH_Imagenologia.Application.Equipos;
using TAIH_Imagenologia.Domain.Equipos;
using TAIH_Imagenologia.Infraestructura.Context;

namespace TAIH_Imagenologia.Infraestructura.Repository;

public sealed class EquipoRepository(ImagenologiaDbContext db) : IEquipoRepository
{
    public async Task<IReadOnlyList<ModalidadEquipoItem>> ListarModalidadesAsync(CancellationToken cancellationToken) =>
        await db.Modalidades.AsNoTracking().Where(m => m.Activa).OrderBy(m => m.Nombre)
            .Select(m => new ModalidadEquipoItem(m.Codigo, m.Nombre)).ToListAsync(cancellationToken);

    public async Task<ResultadoEquipo> CrearAsync(EquipoEdicion datos, CancellationToken cancellationToken)
    {
        var modalidad = await BuscarModalidad(datos.Modalidad, cancellationToken);
        if (modalidad is null) return new(EstadoResultadoEquipo.ModalidadNoEncontrada);
        if (await db.Equipos.AnyAsync(e => e.Codigo == datos.Codigo, cancellationToken))
            return new(EstadoResultadoEquipo.CodigoDuplicado);
        var equipo = new Equipo(datos.Codigo, datos.Nombre, modalidad.Id, datos.Sala, datos.Estado);
        db.Equipos.Add(equipo);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return new(EstadoResultadoEquipo.CodigoDuplicado); }
        return new(EstadoResultadoEquipo.Guardado, Mapear(equipo, modalidad));
    }

    public async Task<ResultadoEquipo> ActualizarAsync(long equipoId, EquipoEdicion datos, CancellationToken cancellationToken)
    {
        var equipo = await db.Equipos.SingleOrDefaultAsync(e => e.Id == equipoId, cancellationToken);
        if (equipo is null) return new(EstadoResultadoEquipo.NoEncontrado);
        var modalidad = await BuscarModalidad(datos.Modalidad, cancellationToken);
        if (modalidad is null) return new(EstadoResultadoEquipo.ModalidadNoEncontrada);
        if (await db.Equipos.AnyAsync(e => e.Id != equipoId && e.Codigo == datos.Codigo, cancellationToken))
            return new(EstadoResultadoEquipo.CodigoDuplicado);
        equipo.Actualizar(datos.Codigo, datos.Nombre, modalidad.Id, datos.Sala, datos.Estado);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return new(EstadoResultadoEquipo.CodigoDuplicado); }
        return new(EstadoResultadoEquipo.Guardado, Mapear(equipo, modalidad));
    }

    private Task<Modalidad?> BuscarModalidad(string codigo, CancellationToken cancellationToken) =>
        db.Modalidades.SingleOrDefaultAsync(m => m.Codigo == codigo && m.Activa, cancellationToken);

    private static EquipoGestionItem Mapear(Equipo equipo, Modalidad modalidad) =>
        new(equipo.Id, equipo.Codigo, equipo.Nombre, modalidad.Codigo, modalidad.Nombre, equipo.Sala, equipo.Estado);
}
