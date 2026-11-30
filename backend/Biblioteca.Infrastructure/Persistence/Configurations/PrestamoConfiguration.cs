using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class PrestamoConfiguration : IEntityTypeConfiguration<Prestamo>
{
    public void Configure(EntityTypeBuilder<Prestamo> entity)
    {
        entity.ToTable("Prestamo", tb =>
        {
            tb.HasTrigger("trg_prestamo_validar_ejemplar");
            tb.HasTrigger("trg_prestamo_validar_estado_lector");
            tb.HasTrigger("trg_prestamo_validar_limite_lector");
        });
        entity.HasKey(e => e.IdPrestamo);
        entity.Property(e => e.IdPrestamo).HasColumnName("id_prestamo");
        entity.Property(e => e.FechaPrestamo).HasColumnName("fecha_prestamo").HasColumnType("datetime2(0)").IsRequired();
        entity.Property(e => e.FechaVencimiento).HasColumnName("fecha_vencimiento").HasColumnType("datetime2(0)").IsRequired();
        entity.Property(e => e.FechaDevolucionReal).HasColumnName("fecha_devolucion_real").HasColumnType("datetime2(0)");
        entity.Property(e => e.TipoPrestamo).HasColumnName("tipo_prestamo").HasMaxLength(20).IsRequired();
        entity.Property(e => e.IdLector).HasColumnName("id_lector");
        entity.Property(e => e.Isbn).HasColumnName("isbn").HasMaxLength(20).IsRequired();
        entity.Property(e => e.NumeroCopia).HasColumnName("numero_copia");

        entity.HasOne(e => e.Lector)
            .WithMany(l => l.Prestamos)
            .HasForeignKey(e => e.IdLector)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(e => e.Ejemplar)
            .WithMany(ej => ej.Prestamos)
            .HasForeignKey(e => new { e.Isbn, e.NumeroCopia })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
