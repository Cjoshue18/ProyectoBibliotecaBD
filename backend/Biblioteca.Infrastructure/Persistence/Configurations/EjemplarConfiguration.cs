using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class EjemplarConfiguration : IEntityTypeConfiguration<Ejemplar>
{
    public void Configure(EntityTypeBuilder<Ejemplar> entity)
    {
        entity.ToTable("Ejemplar");
        entity.HasKey(e => new { e.Isbn, e.NumeroCopia });
        entity.Property(e => e.Isbn).HasColumnName("isbn").HasMaxLength(20);
        entity.Property(e => e.NumeroCopia).HasColumnName("numero_copia");
        entity.Property(e => e.TipoEstadoFisico).HasColumnName("tipo_estado_fisico").HasMaxLength(20).HasDefaultValue("Bueno").IsRequired();
        entity.Property(e => e.IdFacultad).HasColumnName("id_facultad");

        entity.HasOne(e => e.Edicion)
            .WithMany(ed => ed.Ejemplares)
            .HasForeignKey(e => e.Isbn)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(e => e.Facultad)
            .WithMany(f => f.Ejemplares)
            .HasForeignKey(e => e.IdFacultad)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
