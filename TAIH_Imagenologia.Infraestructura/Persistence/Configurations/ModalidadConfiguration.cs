using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Equipos;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class ModalidadConfiguration : IEntityTypeConfiguration<Modalidad>
{
    public void Configure(EntityTypeBuilder<Modalidad> builder)
    {
        builder.ToTable("modalidades");
        builder.HasKey(modalidad => modalidad.Id);
        builder.Property(modalidad => modalidad.Id).HasColumnName("modalidad_id");
        builder.Property(modalidad => modalidad.Codigo).HasColumnName("codigo").HasMaxLength(20);
        builder.Property(modalidad => modalidad.Nombre).HasColumnName("nombre").HasMaxLength(80);
        builder.Property(modalidad => modalidad.Activa).HasColumnName("activa");
    }
}
