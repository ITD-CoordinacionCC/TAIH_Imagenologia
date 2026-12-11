using Microsoft.EntityFrameworkCore;
using TAIH_Imagenologia.Domain.Equipos;
using TAIH_Imagenologia.Domain.Entidades.Pacientes;
using TAIH_Imagenologia.Domain.Entidades.Personal;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Context;

public sealed class ImagenologiaDbContext(
    DbContextOptions<ImagenologiaDbContext> options) : DbContext(options)
{
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<PacienteReferencia> PacientesReferencia => Set<PacienteReferencia>();
    public DbSet<PersonalReferencia> PersonalReferencia => Set<PersonalReferencia>();
    public DbSet<AtencionPacienteSolicitud> AtencionesPaciente => Set<AtencionPacienteSolicitud>();
    public DbSet<EstudioCatalogo> CatalogoEstudios => Set<EstudioCatalogo>();
    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<Modalidad> Modalidades => Set<Modalidad>();
    public DbSet<MantenimientoEquipo> MantenimientosEquipo => Set<MantenimientoEquipo>();
    public DbSet<AgendaEquipo> AgendaEquipos => Set<AgendaEquipo>();
    public DbSet<EstudioRealizado> EstudiosRealizados => Set<EstudioRealizado>();
    public DbSet<InformeRadiologico> InformesRadiologicos => Set<InformeRadiologico>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ImagenologiaDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
