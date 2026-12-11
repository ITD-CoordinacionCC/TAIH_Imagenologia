using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class AtencionPacienteSolicitudConfiguration : IEntityTypeConfiguration<AtencionPacienteSolicitud>
{
    public void Configure(EntityTypeBuilder<AtencionPacienteSolicitud> builder)
    {
        builder.ToTable("atencion_paciente_solicitud");
        builder.HasKey(atencion => atencion.SolicitudId);
        builder.Property(atencion => atencion.SolicitudId).HasColumnName("solicitud_id");
        builder.Property(atencion => atencion.IdentidadVerificada).HasColumnName("identidad_verificada");
        builder.Property(atencion => atencion.PreparacionConfirmada).HasColumnName("preparacion_confirmada");
        builder.Property(atencion => atencion.ExplicacionProporcionada).HasColumnName("explicacion_proporcionada");
        builder.Property(atencion => atencion.AsistenciaRequerida).HasColumnName("asistencia_requerida");
        builder.Property(atencion => atencion.AsistenciaProporcionada).HasColumnName("asistencia_proporcionada");
        builder.Property(atencion => atencion.Observaciones).HasColumnName("observaciones");
        builder.Property(atencion => atencion.ResponsableId).HasColumnName("responsable_id").HasMaxLength(100);
        builder.Property(atencion => atencion.ActualizadaEn).HasColumnName("actualizada_en")
            .HasColumnType("timestamptz").HasDefaultValueSql("NOW()");
        builder.HasOne<Solicitud>().WithOne()
            .HasForeignKey<AtencionPacienteSolicitud>(atencion => atencion.SolicitudId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
