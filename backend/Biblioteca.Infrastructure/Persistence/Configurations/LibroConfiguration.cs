using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class LibroConfiguration : IEntityTypeConfiguration<Libro>
{
    public void Configure(EntityTypeBuilder<Libro> entity)
    {
        entity.ToTable("Libro");
        entity.HasKey(e => e.IdLibro);
        entity.Property(e => e.IdLibro).HasColumnName("id_libro");
        entity.Property(e => e.Titulo).HasColumnName("titulo").HasMaxLength(200).IsRequired();
    }
}
