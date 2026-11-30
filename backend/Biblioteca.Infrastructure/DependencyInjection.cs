using System.Globalization;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Infrastructure;

public static class DependencyInjection
{
    private const int DefaultCommandTimeoutSeconds = 90;
    private const int DefaultMaxRetryCount = 5;
    private const int DefaultMaxRetryDelaySeconds = 15;

    /// <summary>
    /// Registra la capa de acceso a datos con resiliencia configurada para Azure SQL Serverless.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'. Configúrala en User Secrets.");

        var commandTimeoutSeconds = ObtenerEnteroConfigurado(
            configuration, "Database:CommandTimeoutSeconds", DefaultCommandTimeoutSeconds, permitirCero: false);
        var maxRetryCount = ObtenerEnteroConfigurado(
            configuration, "Database:MaxRetryCount", DefaultMaxRetryCount, permitirCero: true);
        var maxRetryDelaySeconds = ObtenerEnteroConfigurado(
            configuration, "Database:MaxRetryDelaySeconds", DefaultMaxRetryDelaySeconds, permitirCero: false);

        services.AddDbContext<BibliotecaDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.CommandTimeout(commandTimeoutSeconds);
                if (maxRetryCount > 0)
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: maxRetryCount,
                        maxRetryDelay: TimeSpan.FromSeconds(maxRetryDelaySeconds),
                        errorNumbersToAdd: null);
                }
            }));

        services.AddScoped<DatabaseHealthChecker>();
        services.AddScoped<IBibliotecaSpExecutor, BibliotecaSpExecutor>();

        return services;
    }

    private static int ObtenerEnteroConfigurado(
        IConfiguration configuration,
        string key,
        int valorPorDefecto,
        bool permitirCero)
    {
        var raw = configuration[key];
        if (string.IsNullOrWhiteSpace(raw))
            return valorPorDefecto;

        if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            || (permitirCero ? parsed < 0 : parsed <= 0))
        {
            throw new InvalidOperationException($"El parámetro de configuración '{key}' tiene un valor inválido: '{raw}'.");
        }

        return parsed;
    }
}
