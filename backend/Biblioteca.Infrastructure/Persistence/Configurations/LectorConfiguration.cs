using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class LectorConfiguration : IEntityTypeConfiguration<Lector>
{
    public void Configure(EntityTypeBuilder<Lector> entity)
    {
        entity.ToTable("Lector");
        entity.HasKey(e => e.IdLector);
        entity.Property(e => e.IdLector).HasColumnName("id_lector");
        entity.Property(e => e.TipoDoc).HasColumnName("tipo_doc").HasMaxLength(10).IsRequired();
        entity.Property(e => e.NumeroDoc).HasColumnName("numero_doc").HasMaxLength(20).IsRequired();
        entity.Property(e => e.Nombres).HasColumnName("nombres").HasMaxLength(100).IsRequired();
        entity.Property(e => e.ApellidoPaterno).HasColumnName("apellido_paterno").HasMaxLength(50).IsRequired();
        entity.Property(e => e.ApellidoMaterno).HasColumnName("apellido_materno").HasMaxLength(50);
        entity.Property(e => e.CorreoInstitucional).HasColumnName("correo_institucional").HasMaxLength(100).IsRequired();
        entity.Property(e => e.Telefono).HasColumnName("telefono").HasMaxLength(15);
        entity.Property(e => e.Direccion).HasColumnName("direccion").HasMaxLength(200);
        entity.Property(e => e.TipoLector).HasColumnName("tipo_lector").HasMaxLength(20).IsRequired();
        entity.Property(e => e.EstadoLector).HasColumnName("estado_lector").HasMaxLength(20).HasDefaultValue("Activo").IsRequired();
        entity.Property(e => e.IdFacultad).HasColumnName("id_facultad");

        entity.HasIndex(e => new { e.TipoDoc, e.NumeroDoc }).IsUnique();
        entity.HasIndex(e => e.CorreoInstitucional).IsUnique();

        entity.HasOne(e => e.Facultad)
            .WithMany(f => f.Lectores)
            .HasForeignKey(e => e.IdFacultad)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
