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
