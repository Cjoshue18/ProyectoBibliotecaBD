using Biblioteca.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Biblioteca.Infrastructure.Persistence.Configurations;

internal sealed class AlumnoConfiguration : IEntityTypeConfiguration<Alumno>
{
    public void Configure(EntityTypeBuilder<Alumno> entity)
    {
        entity.ToTable("Alumno");
        entity.HasKey(e => e.IdLector);
        entity.Property(e => e.IdLector).HasColumnName("id_lector");
        entity.Property(e => e.CodigoAlumno).HasColumnName("codigo_alumno").HasMaxLength(9).IsRequired();
        entity.Property(e => e.Ciclo).HasColumnName("ciclo").IsRequired();

        entity.HasIndex(e => e.CodigoAlumno).IsUnique();

        entity.HasOne(e => e.Lector)
            .WithOne(l => l.Alumno)
            .HasForeignKey<Alumno>(e => e.IdLector)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
