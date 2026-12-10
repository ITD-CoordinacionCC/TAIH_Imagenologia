using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Equipos;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class EquipoConfiguration : IEntityTypeConfiguration<Equipo>
{
    public void Configure(EntityTypeBuilder<Equipo> builder)
    {
        builder.ToTable("equipos");
        builder.HasKey(equipo => equipo.Id);
        builder.Property(equipo => equipo.Id).HasColumnName("equipo_id").ValueGeneratedOnAdd();
        builder.Property(equipo => equipo.Codigo).HasColumnName("codigo").HasMaxLength(40);
        builder.Property(equipo => equipo.Nombre).HasColumnName("nombre").HasMaxLength(120);
        builder.Property(equipo => equipo.ModalidadId).HasColumnName("modalidad_id");
        builder.Property(equipo => equipo.Sala).HasColumnName("sala").HasMaxLength(80);
        builder.Property(equipo => equipo.Estado).HasColumnName("estado").HasMaxLength(20);
        builder.HasAlternateKey(equipo => new { equipo.Id, equipo.ModalidadId });
    }
}
