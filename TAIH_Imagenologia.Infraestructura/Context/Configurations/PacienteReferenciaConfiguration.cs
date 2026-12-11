using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Entidades.Pacientes;

namespace TAIH_Imagenologia.Infraestructura.Context.Configurations;

public sealed class PacienteReferenciaConfiguration : IEntityTypeConfiguration<PacienteReferencia>
{
    public void Configure(EntityTypeBuilder<PacienteReferencia> builder)
    {
        builder.ToTable("pacientes_referencia");
        builder.HasKey(paciente => paciente.PacienteUuid);

        builder.Property(paciente => paciente.PacienteUuid)
            .HasColumnName("paciente_uuid")
            .HasColumnType("uuid");
        builder.Property(paciente => paciente.NumeroExpediente)
            .HasColumnName("numero_expediente")
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(paciente => paciente.NombreCompleto)
            .HasColumnName("nombre_completo")
            .HasMaxLength(200)
            .IsRequired();
        builder.HasIndex(paciente => paciente.NumeroExpediente).IsUnique();
    }
}
