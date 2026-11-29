using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class FacultadConfiguration : IEntityTypeConfiguration<Facultad>
{
    public void Configure(EntityTypeBuilder<Facultad> entity)
    {
        entity.ToTable("Facultad");
        entity.HasKey(e => e.IdFacultad);
        entity.Property(e => e.IdFacultad).HasColumnName("id_facultad");
        entity.Property(e => e.NombreFacultad).HasColumnName("nombre_facultad").HasMaxLength(100).IsRequired();
    }
}
