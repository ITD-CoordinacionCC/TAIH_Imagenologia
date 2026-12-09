using Microsoft.EntityFrameworkCore;

namespace TAIH_Imagenologia.Infraestructura.Persistence;

public sealed class ImagenologiaDbContext(
    DbContextOptions<ImagenologiaDbContext> options) : DbContext(options)
{
}
