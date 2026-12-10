using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class EstudioRealizadoConfiguration : IEntityTypeConfiguration<EstudioRealizado>
{
    public void Configure(EntityTypeBuilder<EstudioRealizado> builder)
    {
        builder.ToTable("estudios_realizados");
        builder.HasKey(estudio => estudio.Id);
        builder.Property(estudio => estudio.Id).HasColumnName("estudio_realizado_id").ValueGeneratedOnAdd();
        builder.Property(estudio => estudio.SolicitudId).HasColumnName("solicitud_id");
        builder.Property(estudio => estudio.AgendaId).HasColumnName("agenda_id");
        builder.Property(estudio => estudio.Estado).HasColumnName("estado").HasMaxLength(20).HasDefaultValue("realizado");
        builder.Property(estudio => estudio.RealizadoEn).HasColumnName("realizado_en").HasColumnType("timestamptz");
        builder.Property(estudio => estudio.Observaciones).HasColumnName("observaciones");
        builder.Property(estudio => estudio.AccessionNumber).HasColumnName("accession_number").HasMaxLength(80);
        builder.Property(estudio => estudio.DicomStudyInstanceUid).HasColumnName("dicom_study_instance_uid").HasMaxLength(128);
        builder.Property(estudio => estudio.PacsStudyId).HasColumnName("pacs_study_id").HasMaxLength(128);
        builder.Property(estudio => estudio.CreadoEn).HasColumnName("creado_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();
        builder.HasIndex(estudio => estudio.SolicitudId).IsUnique();
        builder.HasIndex(estudio => estudio.AgendaId).IsUnique();
        builder.HasIndex(estudio => estudio.AccessionNumber).IsUnique();
        builder.HasIndex(estudio => estudio.DicomStudyInstanceUid).IsUnique();
        builder.HasOne<Solicitud>().WithMany().HasForeignKey(estudio => estudio.SolicitudId);
        builder.HasOne<AgendaEquipo>().WithMany()
            .HasForeignKey(estudio => new { estudio.SolicitudId, estudio.AgendaId })
            .HasPrincipalKey(agenda => new { agenda.SolicitudId, agenda.Id });
    }
}
