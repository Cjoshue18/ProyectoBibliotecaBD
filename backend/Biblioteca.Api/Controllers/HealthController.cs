using Biblioteca.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly DatabaseHealthChecker _healthChecker;
    private readonly ILogger<HealthController>? _logger;

    public HealthController(DatabaseHealthChecker healthChecker)
    {
        _healthChecker = healthChecker;
    }

    [ActivatorUtilitiesConstructor]
    public HealthController(DatabaseHealthChecker healthChecker, ILogger<HealthController> logger)
    {
        _healthChecker = healthChecker;
        _logger = logger;
    }

    [HttpGet("db")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CheckDatabase(CancellationToken cancellationToken)
    {
        try
        {
            var (canConnect, facultadesCount) = await _healthChecker.CheckAsync(cancellationToken);
            if (!canConnect)
            {
                _logger?.LogWarning("La verificacion de salud de base de datos reporto indisponibilidad.");
                return DatabaseUnavailable();
            }

            return Ok(new
            {
                status = "Healthy",
                database = "Azure SQL / SQL Server",
                facultadesRegistradas = facultadesCount
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error inesperado al verificar la salud de la base de datos.");
            return DatabaseUnavailable();
        }
    }

    private ObjectResult DatabaseUnavailable() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            status = "Error",
            message = "No se pudo conectar a Azure SQL Database."
        });
}
