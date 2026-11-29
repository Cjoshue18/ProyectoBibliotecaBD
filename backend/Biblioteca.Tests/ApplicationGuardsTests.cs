using Biblioteca.Application;
using Biblioteca.Application.Services;
using Biblioteca.Application.Services.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Tests;

public class ApplicationGuardsTests
{
    [Fact]
    public void AddApplication_ConServiciosNulos_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DependencyInjection.AddApplication(null!));
    }

    [Fact]
    public void AddApplication_RegistraServiciosDeAplicacion()
    {
        var services = new ServiceCollection();

        services.AddApplication();

        Assert.Contains(services, s => s.ServiceType == typeof(CatalogoService) && s.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, s => s.ServiceType == typeof(LectorService) && s.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, s => s.ServiceType == typeof(AuthService) && s.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, s => s.ServiceType == typeof(PrestamoService) && s.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, s => s.ServiceType == typeof(DeudaPagoService) && s.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void ConstructoresDeServicios_ConDbContextNulo_LanzanArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CatalogoService(null!));
        Assert.Throws<ArgumentNullException>(() => new LectorService(null!));
        Assert.Throws<ArgumentNullException>(() => new PrestamoService(null!));
        Assert.Throws<ArgumentNullException>(() => new DeudaPagoService(null!));
    }

    [Fact]
    public void FormatearNombreCorto_RecortaEspaciosSobrantes()
    {
        Assert.Equal("Carlos Mendoza", CirculacionInternals.FormatearNombreCorto("Carlos", "Mendoza"));
        Assert.Equal("Carlos", CirculacionInternals.FormatearNombreCorto("Carlos", ""));
    }
}
