using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class SolicitudConfiguration : IEntityTypeConfiguration<Solicitud>
{
    public void Configure(EntityTypeBuilder<Solicitud> builder)
    {
        builder.ToTable("solicitudes");
        builder.HasKey(solicitud => solicitud.Id);

        builder.Property(solicitud => solicitud.Id)
            .HasColumnName("solicitud_id")
            .ValueGeneratedOnAdd();
        builder.Property(solicitud => solicitud.SolicitudUuid)
            .HasColumnName("solicitud_uuid")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();
        builder.Property(solicitud => solicitud.FolioSolicitud)
            .HasColumnName("folio_solicitud")
            .HasMaxLength(32)
            .HasDefaultValueSql("'IMG-' || to_char(CURRENT_DATE, 'YYYY') || '-' || lpad(nextval('solicitudes_folio_seq')::text, 6, '0')")
            .ValueGeneratedOnAdd();
        builder.Property(solicitud => solicitud.ModuloOrigen).HasColumnName("modulo_origen").HasMaxLength(30);
        builder.Property(solicitud => solicitud.SolicitudExternaId).HasColumnName("solicitud_externa_id").HasMaxLength(100);
        builder.Property(solicitud => solicitud.FolioReferencia).HasColumnName("folio_referencia").HasMaxLength(100);
        builder.Property(solicitud => solicitud.PacienteIdExterno).HasColumnName("paciente_id_externo").HasMaxLength(100);
        builder.Property(solicitud => solicitud.MedicoSolicitanteId).HasColumnName("medico_solicitante_id").HasMaxLength(100);
        builder.Property(solicitud => solicitud.EstudioCatalogoId).HasColumnName("estudio_catalogo_id");
        builder.Property(solicitud => solicitud.ModalidadId).HasColumnName("modalidad_id");
        builder.Property(solicitud => solicitud.Prioridad).HasColumnName("prioridad").HasMaxLength(20);
        builder.Property(solicitud => solicitud.Estado).HasColumnName("estado").HasMaxLength(24)
            .HasDefaultValue("SOLICITADA");
        builder.Property(solicitud => solicitud.Indicaciones).HasColumnName("indicaciones");
        builder.Property(solicitud => solicitud.MotivoDevolucion).HasColumnName("motivo_devolucion");
        builder.Property(solicitud => solicitud.MotivoCancelacion).HasColumnName("motivo_cancelacion");
        builder.Property(solicitud => solicitud.CreadaEn).HasColumnName("creada_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();
        builder.Property(solicitud => solicitud.ActualizadaEn).HasColumnName("actualizada_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();

        builder.HasIndex(solicitud => solicitud.SolicitudUuid).IsUnique();
        builder.HasIndex(solicitud => solicitud.FolioSolicitud).IsUnique();
        builder.HasIndex(solicitud => new { solicitud.ModuloOrigen, solicitud.SolicitudExternaId }).IsUnique();
        builder.HasOne<EstudioCatalogo>()
            .WithMany()
            .HasForeignKey(solicitud => new { solicitud.EstudioCatalogoId, solicitud.ModalidadId })
            .HasPrincipalKey(estudio => new { estudio.Id, estudio.ModalidadId })
            .HasConstraintName("solicitudes_estudio_catalogo_id_modalidad_id_fkey");
    }
}
