using System.ComponentModel.DataAnnotations;
using Biblioteca.Application.DTOs.Circulacion;
using Biblioteca.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrestamosController : ControllerBase
{
    private readonly PrestamoService _service;

    public PrestamosController(PrestamoService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PrestamoDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PrestamoDetalleDto>>> Listar(
        [FromQuery] bool? soloActivos,
        [FromQuery, Range(1, int.MaxValue)] int? idLector,
        CancellationToken ct) =>
        Ok(await _service.ListarAsync(soloActivos, idLector, ct));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(RegistrarPrestamoRequest req, CancellationToken ct)
    {
        var id = await _service.RegistrarPrestamoAsync(req, ct);
        return CreatedAtAction(nameof(Listar), new { id });
    }

    [HttpPost("{idPrestamo:int}/devolucion")]
    [ProducesResponseType(typeof(DevolucionResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DevolucionResultadoDto>> RegistrarDevolucion(
        [Range(1, int.MaxValue)] int idPrestamo,
        CancellationToken ct) =>
        Ok(await _service.RegistrarDevolucionAsync(idPrestamo, ct));
}
