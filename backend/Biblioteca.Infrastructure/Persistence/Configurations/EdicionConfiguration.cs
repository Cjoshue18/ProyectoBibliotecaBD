using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class EdicionConfiguration : IEntityTypeConfiguration<Edicion>
{
    public void Configure(EntityTypeBuilder<Edicion> entity)
    {
        entity.ToTable("Edicion");
        entity.HasKey(e => e.Isbn);
        entity.Property(e => e.Isbn).HasColumnName("isbn").HasMaxLength(20);
        entity.Property(e => e.NumeroEdicion).HasColumnName("numero_edicion").IsRequired();
        entity.Property(e => e.AnioPublicacion).HasColumnName("anio_publicacion").IsRequired();
        entity.Property(e => e.IdEditorial).HasColumnName("id_editorial");
        entity.Property(e => e.IdLibro).HasColumnName("id_libro");

        entity.HasOne(e => e.Editorial)
            .WithMany(ed => ed.Ediciones)
            .HasForeignKey(e => e.IdEditorial)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(e => e.Libro)
            .WithMany(l => l.Ediciones)
            .HasForeignKey(e => e.IdLibro)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
