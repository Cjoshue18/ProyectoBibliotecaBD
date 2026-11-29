using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class DeudaConfiguration : IEntityTypeConfiguration<Deuda>
{
    public void Configure(EntityTypeBuilder<Deuda> entity)
    {
        entity.ToTable("Deuda");
        entity.HasKey(e => e.IdDeuda);
        entity.Property(e => e.IdDeuda).HasColumnName("id_deuda");
        entity.Property(e => e.TarifaDiaria).HasColumnName("tarifa_diaria").HasColumnType("decimal(10,2)").HasDefaultValue(5.00m).IsRequired();
        entity.Property(e => e.FechaFinSuspension).HasColumnName("fecha_fin_suspension").HasColumnType("datetime2(0)");
        entity.Property(e => e.EstadoDeuda).HasColumnName("estado_deuda").HasMaxLength(20).HasDefaultValue("Pendiente").IsRequired();
        entity.Property(e => e.IdPrestamo).HasColumnName("id_prestamo");

        entity.HasIndex(e => e.IdPrestamo).IsUnique();

        entity.HasOne(e => e.Prestamo)
            .WithOne(p => p.Deuda)
            .HasForeignKey<Deuda>(e => e.IdPrestamo)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
