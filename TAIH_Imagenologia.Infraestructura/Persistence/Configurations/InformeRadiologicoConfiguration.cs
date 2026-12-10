using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class InformeRadiologicoConfiguration : IEntityTypeConfiguration<InformeRadiologico>
{
    public void Configure(EntityTypeBuilder<InformeRadiologico> builder)
    {
        builder.ToTable("informes_radiologicos");
        builder.HasKey(informe => informe.Id);
        builder.Property(informe => informe.Id)
            .HasColumnName("informe_id")
            .ValueGeneratedOnAdd();
        builder.Property(informe => informe.EstudioRealizadoId)
            .HasColumnName("estudio_realizado_id");
        builder.Property(informe => informe.RadiologoId)
            .HasColumnName("radiologo_id")
            .HasMaxLength(100);
        builder.Property(informe => informe.Hallazgos).HasColumnName("hallazgos");
        builder.Property(informe => informe.Impresion).HasColumnName("impresion");
        builder.Property(informe => informe.Estado)
            .HasColumnName("estado")
            .HasMaxLength(12)
            .HasDefaultValue("borrador");
        builder.Property(informe => informe.CreadoEn)
            .HasColumnName("creado_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();
        builder.Property(informe => informe.FirmadoEn).HasColumnName("firmado_en");
        builder.HasIndex(informe => informe.EstudioRealizadoId).IsUnique();
        builder.HasOne<EstudioRealizado>()
            .WithOne()
            .HasForeignKey<InformeRadiologico>(informe => informe.EstudioRealizadoId);
    }
}
