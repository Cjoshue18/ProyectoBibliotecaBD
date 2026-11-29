using System.Diagnostics;
using Biblioteca.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Api.Filters;

public class ApiExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter>? _logger;

    public ApiExceptionFilter()
    {
    }

    [ActivatorUtilitiesConstructor]
    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        var (status, title) = context.Exception switch
        {
            ReglaNegocioException => (StatusCodes.Status400BadRequest, "Regla de negocio"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "No autorizado"),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto de datos"),
            _ => (0, "")
        };

        if (status == 0) return;

        var traceId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        var path = context.HttpContext.Request.Path.Value;

        if (status == StatusCodes.Status401Unauthorized)
        {
            _logger?.LogWarning(
                "Acceso no autorizado en {Path} (TraceId: {TraceId}): {Message}",
                path,
                traceId,
                context.Exception.Message);
        }
        else
        {
            _logger?.LogInformation(
                "Excepcion de dominio HTTP {Status} en {Path} (TraceId: {TraceId}): {Message}",
                status,
                path,
                traceId,
                context.Exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = context.Exception.Message,
            Instance = path
        };
        problemDetails.Extensions["traceId"] = traceId;

        context.Result = new ObjectResult(problemDetails)
        {
            StatusCode = status
        };

        context.ExceptionHandled = true;
    }
}
