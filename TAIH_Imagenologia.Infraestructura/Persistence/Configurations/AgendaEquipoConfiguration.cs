using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Equipos;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Infraestructura.Persistence.Configurations;

public sealed class AgendaEquipoConfiguration : IEntityTypeConfiguration<AgendaEquipo>
{
    public void Configure(EntityTypeBuilder<AgendaEquipo> builder)
    {
        builder.ToTable("agenda_equipo");
        builder.HasKey(agenda => agenda.Id);
        builder.Property(agenda => agenda.Id).HasColumnName("agenda_id").ValueGeneratedOnAdd();
        builder.Property(agenda => agenda.SolicitudId).HasColumnName("solicitud_id");
        builder.Property(agenda => agenda.EquipoId).HasColumnName("equipo_id");
        builder.Property(agenda => agenda.ModalidadId).HasColumnName("modalidad_id");
        builder.Property(agenda => agenda.Inicio).HasColumnName("inicio").HasColumnType("timestamptz");
        builder.Property(agenda => agenda.Fin).HasColumnName("fin").HasColumnType("timestamptz");
        builder.Property(agenda => agenda.Estado).HasColumnName("estado").HasMaxLength(20).HasDefaultValue("programada");
        builder.Property(agenda => agenda.CreadaEn).HasColumnName("creada_en")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();

        builder.HasIndex(agenda => agenda.SolicitudId).IsUnique();
        builder.HasOne<Solicitud>()
            .WithMany()
            .HasForeignKey(agenda => new { agenda.SolicitudId, agenda.ModalidadId })
            .HasPrincipalKey(solicitud => new { solicitud.Id, solicitud.ModalidadId });
        builder.HasOne<Equipo>()
            .WithMany()
            .HasForeignKey(agenda => new { agenda.EquipoId, agenda.ModalidadId })
            .HasPrincipalKey(equipo => new { equipo.Id, equipo.ModalidadId });
    }
}
