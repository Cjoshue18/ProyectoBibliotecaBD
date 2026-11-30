using Biblioteca.Infrastructure;
using Biblioteca.Infrastructure.Entities;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Tests;

public class InfrastructureTests
{
    private static IConfiguration CrearConfiguracion(params (string Key, string? Value)[] entries)
    {
        var dict = entries.ToDictionary(e => e.Key, e => e.Value);
        return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
    }

    private static BibliotecaDbContext CrearDbContextSinConexion()
    {
        var options = new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=BibliotecaModelCheck;Trusted_Connection=True;")
            .Options;

        return new BibliotecaDbContext(options);
    }

    [Fact]
    public void AddInfrastructure_ServiciosNulos_LanzaArgumentNullException()
    {
        var config = CrearConfiguracion(("ConnectionStrings:DefaultConnection", "Server=.;Database=Bib;"));

        Assert.Throws<ArgumentNullException>(() =>
            Biblioteca.Infrastructure.DependencyInjection.AddInfrastructure(null!, config));
    }

    [Fact]
    public void AddInfrastructure_ConfiguracionNula_LanzaArgumentNullException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => services.AddInfrastructure(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddInfrastructure_CadenaConexionFaltanteOVacia_LanzaInvalidOperationException(string? conn)
    {
        var services = new ServiceCollection();
        var config = CrearConfiguracion(("ConnectionStrings:DefaultConnection", conn));

        Assert.Throws<InvalidOperationException>(() => services.AddInfrastructure(config));
    }

    [Theory]
    [InlineData("Database:CommandTimeoutSeconds", "0")]
    [InlineData("Database:CommandTimeoutSeconds", "-10")]
    [InlineData("Database:CommandTimeoutSeconds", "abc")]
    [InlineData("Database:MaxRetryCount", "-1")]
    [InlineData("Database:MaxRetryDelaySeconds", "0")]
    public void AddInfrastructure_ParametroResilienciaInvalido_LanzaInvalidOperationException(string key, string value)
    {
        var services = new ServiceCollection();
        var config = CrearConfiguracion(
            ("ConnectionStrings:DefaultConnection", "Server=.;Database=Bib;Trusted_Connection=True;"),
            (key, value));

        Assert.Throws<InvalidOperationException>(() => services.AddInfrastructure(config));
    }

    [Fact]
    public void AddInfrastructure_ConfiguracionValida_RegistraDbContextYHealthChecker()
    {
        var services = new ServiceCollection();
        var config = CrearConfiguracion(
            ("ConnectionStrings:DefaultConnection", "Server=(localdb)\\mssqllocaldb;Database=Bib;Trusted_Connection=True;"),
            ("Database:CommandTimeoutSeconds", "45"),
            ("Database:MaxRetryCount", "0"),
            ("Database:MaxRetryDelaySeconds", "5"));

        services.AddInfrastructure(config);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<BibliotecaDbContext>();
        var healthChecker = scope.ServiceProvider.GetRequiredService<DatabaseHealthChecker>();

        Assert.NotNull(dbContext);
        Assert.NotNull(healthChecker);
    }

    [Fact]
    public void DbContext_ModeloEfCore_MapeaTodasLasEntidadesYReglasDeEsquema()
    {
        using var db = CrearDbContextSinConexion();
        var model = db.Model;

        Assert.Equal(13, model.GetEntityTypes().Count());

        var lector = model.FindEntityType(typeof(Lector))!;
        Assert.Equal("Lector", lector.GetTableName());
        Assert.False(lector.FindProperty(nameof(Lector.NumeroDoc))!.IsUnicode()!.Value);
        Assert.Equal(2, lector.GetIndexes().Count(i => i.IsUnique));
        Assert.Equal(DeleteBehavior.NoAction,
            lector.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Facultad)).DeleteBehavior);

        var alumno = model.FindEntityType(typeof(Alumno))!;
        Assert.Equal(DeleteBehavior.Cascade,
            alumno.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Lector)).DeleteBehavior);

        var docente = model.FindEntityType(typeof(Docente))!;
        Assert.Equal(DeleteBehavior.Cascade,
            docente.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Lector)).DeleteBehavior);

        var libroAutor = model.FindEntityType(typeof(LibroAutor))!;
        Assert.Equal("Libro_Autor", libroAutor.GetTableName());
        Assert.Equal(2, libroAutor.FindPrimaryKey()!.Properties.Count);

        var ejemplar = model.FindEntityType(typeof(Ejemplar))!;
        Assert.Equal(2, ejemplar.FindPrimaryKey()!.Properties.Count);

        var prestamo = model.FindEntityType(typeof(Prestamo))!;
        Assert.Equal("datetime2(0)", prestamo.FindProperty(nameof(Prestamo.FechaPrestamo))!.GetColumnType());

        var deuda = model.FindEntityType(typeof(Deuda))!;
        Assert.Equal("decimal(10,2)", deuda.FindProperty(nameof(Deuda.TarifaDiaria))!.GetColumnType());
        Assert.Single(deuda.GetIndexes(), i => i.IsUnique);

        var pago = model.FindEntityType(typeof(Pago))!;
        Assert.Equal("decimal(10,2)", pago.FindProperty(nameof(Pago.MontoPagado))!.GetColumnType());
        Assert.Equal(2, pago.GetIndexes().Count(i => i.IsUnique));

        var prestamoEntity = model.FindEntityType(typeof(Prestamo))!;
        var triggers = prestamoEntity.GetDeclaredTriggers().Select(t => t.GetDatabaseName()).ToList();
        Assert.Contains("trg_prestamo_validar_ejemplar", triggers);
        Assert.Contains("trg_prestamo_validar_estado_lector", triggers);
        Assert.Contains("trg_prestamo_validar_limite_lector", triggers);
    }

    [Fact]
    public void DatabaseHealthChecker_ContextoNulo_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DatabaseHealthChecker(null!));
    }

    [Fact]
    public async Task DatabaseHealthChecker_TokenCancelado_PropagaOperationCanceledException()
    {
        using var db = CrearDbContextSinConexion();
        var checker = new DatabaseHealthChecker(db);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checker.CheckAsync(cts.Token));
    }
}
