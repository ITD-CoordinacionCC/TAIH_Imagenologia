using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class EstudioCatalogoConfiguration : IEntityTypeConfiguration<EstudioCatalogo>
{
    public void Configure(EntityTypeBuilder<EstudioCatalogo> builder)
    {
        builder.ToTable("catalogo_estudios");
        builder.HasKey(estudio => estudio.Id);
        builder.Property(estudio => estudio.Id).HasColumnName("estudio_catalogo_id");
        builder.Property(estudio => estudio.Codigo).HasColumnName("codigo").HasMaxLength(40);
        builder.Property(estudio => estudio.Nombre).HasColumnName("nombre").HasMaxLength(160);
        builder.Property(estudio => estudio.ModalidadId).HasColumnName("modalidad_id");
        builder.Property(estudio => estudio.DuracionMinutos).HasColumnName("duracion_minutos");
        builder.Property(estudio => estudio.Indicaciones).HasColumnName("indicaciones");
        builder.Property(estudio => estudio.RequiereContraste).HasColumnName("requiere_contraste");
        builder.Property(estudio => estudio.Activo).HasColumnName("activo");
    }
}
