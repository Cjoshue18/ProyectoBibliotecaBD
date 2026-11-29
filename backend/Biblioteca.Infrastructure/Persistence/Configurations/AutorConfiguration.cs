using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class AutorConfiguration : IEntityTypeConfiguration<Autor>
{
    public void Configure(EntityTypeBuilder<Autor> entity)
    {
        entity.ToTable("Autor");
        entity.HasKey(e => e.IdAutor);
        entity.Property(e => e.IdAutor).HasColumnName("id_autor");
        entity.Property(e => e.NombreAutor).HasColumnName("nombre_autor").HasMaxLength(200).IsRequired();
    }
}
