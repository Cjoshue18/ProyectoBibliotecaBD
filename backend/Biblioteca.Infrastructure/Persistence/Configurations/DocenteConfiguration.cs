using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class DocenteConfiguration : IEntityTypeConfiguration<Docente>
{
    public void Configure(EntityTypeBuilder<Docente> entity)
    {
        entity.ToTable("Docente");
        entity.HasKey(e => e.IdLector);
        entity.Property(e => e.IdLector).HasColumnName("id_lector");
        entity.Property(e => e.CategoriaDocente).HasColumnName("categoria_docente").HasMaxLength(20).IsRequired();

        entity.HasOne(e => e.Lector)
            .WithOne(l => l.Docente)
            .HasForeignKey<Docente>(e => e.IdLector)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
