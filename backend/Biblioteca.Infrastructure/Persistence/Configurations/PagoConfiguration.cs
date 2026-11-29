using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class PagoConfiguration : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> entity)
    {
        entity.ToTable("Pago");
        entity.HasKey(e => e.IdPago);
        entity.Property(e => e.IdPago).HasColumnName("id_pago");
        entity.Property(e => e.NumeroRecibo).HasColumnName("numero_recibo").HasMaxLength(20).IsRequired();
        entity.Property(e => e.FechaPago).HasColumnName("fecha_pago").HasColumnType("datetime2(0)").IsRequired();
        entity.Property(e => e.MontoPagado).HasColumnName("monto_pagado").HasColumnType("decimal(10,2)").IsRequired();
        entity.Property(e => e.IdDeuda).HasColumnName("id_deuda");

        entity.HasIndex(e => e.IdDeuda).IsUnique();
        entity.HasIndex(e => e.NumeroRecibo).IsUnique();

        entity.HasOne(e => e.Deuda)
            .WithOne(d => d.Pago)
            .HasForeignKey<Pago>(e => e.IdDeuda)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
