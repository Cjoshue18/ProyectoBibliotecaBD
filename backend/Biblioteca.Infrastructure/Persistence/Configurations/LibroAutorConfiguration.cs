using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class LibroAutorConfiguration : IEntityTypeConfiguration<LibroAutor>
{
    public void Configure(EntityTypeBuilder<LibroAutor> entity)
    {
        entity.ToTable("Libro_Autor");
        entity.HasKey(e => new { e.IdLibro, e.IdAutor });
        entity.Property(e => e.IdLibro).HasColumnName("id_libro");
        entity.Property(e => e.IdAutor).HasColumnName("id_autor");

        entity.HasOne(e => e.Libro)
            .WithMany(l => l.LibroAutores)
            .HasForeignKey(e => e.IdLibro)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(e => e.Autor)
            .WithMany(a => a.LibroAutores)
            .HasForeignKey(e => e.IdAutor)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
