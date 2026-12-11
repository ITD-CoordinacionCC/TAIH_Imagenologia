using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TAIH_Imagenologia.Domain.Entidades.Personal;

namespace TAIH_Imagenologia.Infraestructura.Context.Configurations;

public sealed class PersonalReferenciaConfiguration : IEntityTypeConfiguration<PersonalReferencia>
{
    public void Configure(EntityTypeBuilder<PersonalReferencia> builder)
    {
        builder.ToTable("personal_referencia");
        builder.HasKey(personal => personal.PersonalUuid);

        builder.Property(personal => personal.PersonalUuid)
            .HasColumnName("personal_uuid")
            .HasColumnType("uuid");
        builder.Property(personal => personal.NombreCompleto)
            .HasColumnName("nombre_completo")
            .HasMaxLength(200)
            .IsRequired();
    }
}
