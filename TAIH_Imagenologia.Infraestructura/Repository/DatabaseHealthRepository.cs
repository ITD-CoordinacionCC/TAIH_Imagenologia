using Microsoft.EntityFrameworkCore;
using TAIH_Imagenologia.Application.Health;
using TAIH_Imagenologia.Infraestructura.Context;

namespace TAIH_Imagenologia.Infraestructura.Repository;

public sealed class DatabaseHealthRepository(ImagenologiaDbContext dbContext) : IDatabaseHealthRepository
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
