using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class EditorialConfiguration : IEntityTypeConfiguration<Editorial>
{
    public void Configure(EntityTypeBuilder<Editorial> entity)
    {
        entity.ToTable("Editorial");
        entity.HasKey(e => e.IdEditorial);
        entity.Property(e => e.IdEditorial).HasColumnName("id_editorial");
        entity.Property(e => e.NombreEditorial).HasColumnName("nombre_editorial").HasMaxLength(100).IsRequired();
        entity.Property(e => e.PaisOrigen).HasColumnName("pais_origen").HasMaxLength(50).IsRequired();

        entity.HasIndex(e => e.NombreEditorial).IsUnique();
    }
}
