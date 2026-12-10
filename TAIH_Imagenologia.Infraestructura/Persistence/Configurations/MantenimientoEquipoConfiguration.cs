using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Equipos;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class MantenimientoEquipoConfiguration : IEntityTypeConfiguration<MantenimientoEquipo>
{
    public void Configure(EntityTypeBuilder<MantenimientoEquipo> builder)
    {
        builder.ToTable("mantenimientos_equipo");
        builder.HasKey(mantenimiento => mantenimiento.Id);
        builder.Property(mantenimiento => mantenimiento.Id).HasColumnName("mantenimiento_id").ValueGeneratedOnAdd();
        builder.Property(mantenimiento => mantenimiento.EquipoId).HasColumnName("equipo_id");
        builder.Property(mantenimiento => mantenimiento.Tipo).HasColumnName("tipo").HasMaxLength(20);
        builder.Property(mantenimiento => mantenimiento.Estado).HasColumnName("estado").HasMaxLength(20).HasDefaultValue("programado");
        builder.Property(mantenimiento => mantenimiento.InicioProgramado).HasColumnName("inicio_programado").HasColumnType("timestamptz");
        builder.Property(mantenimiento => mantenimiento.FinProgramado).HasColumnName("fin_programado").HasColumnType("timestamptz");
        builder.Property(mantenimiento => mantenimiento.Observaciones).HasColumnName("observaciones");
        builder.Property(mantenimiento => mantenimiento.ResponsableId).HasColumnName("responsable_id").HasMaxLength(100);
        builder.Property(mantenimiento => mantenimiento.CreadoEn).HasColumnName("creado_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();
        builder.HasOne<Equipo>().WithMany().HasForeignKey(mantenimiento => mantenimiento.EquipoId);
    }
}
