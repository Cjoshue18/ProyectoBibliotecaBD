using Biblioteca.Infrastructure.Entities;
using Biblioteca.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Infrastructure.Persistence;

public class BibliotecaDbContext : DbContext
{
    public BibliotecaDbContext(DbContextOptions<BibliotecaDbContext> options)
        : base(options)
    {
    }

    public DbSet<Facultad> Facultades => Set<Facultad>();
    public DbSet<Lector> Lectores => Set<Lector>();
    public DbSet<Alumno> Alumnos => Set<Alumno>();
    public DbSet<Docente> Docentes => Set<Docente>();
    public DbSet<Editorial> Editoriales => Set<Editorial>();
    public DbSet<Libro> Libros => Set<Libro>();
    public DbSet<Autor> Autores => Set<Autor>();
    public DbSet<LibroAutor> LibroAutores => Set<LibroAutor>();
    public DbSet<Edicion> Ediciones => Set<Edicion>();
    public DbSet<Ejemplar> Ejemplares => Set<Ejemplar>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();
    public DbSet<Deuda> Deudas => Set<Deuda>();
    public DbSet<Pago> Pagos => Set<Pago>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Alinea todas las columnas string con VARCHAR en SQL Server para evitar conversiones implícitas en índices.
        configurationBuilder.Properties<string>().AreUnicode(false);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new FacultadConfiguration());
        modelBuilder.ApplyConfiguration(new LectorConfiguration());
        modelBuilder.ApplyConfiguration(new AlumnoConfiguration());
        modelBuilder.ApplyConfiguration(new DocenteConfiguration());
        modelBuilder.ApplyConfiguration(new EditorialConfiguration());
        modelBuilder.ApplyConfiguration(new LibroConfiguration());
        modelBuilder.ApplyConfiguration(new AutorConfiguration());
        modelBuilder.ApplyConfiguration(new LibroAutorConfiguration());

        modelBuilder.Entity<Edicion>(entity =>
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
        });

        modelBuilder.Entity<Ejemplar>(entity =>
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
        });

        modelBuilder.Entity<Prestamo>(entity =>
        {
            entity.ToTable("Prestamo");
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
        });

        modelBuilder.Entity<Deuda>(entity =>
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
        });

        modelBuilder.Entity<Pago>(entity =>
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
        });
    }
}
