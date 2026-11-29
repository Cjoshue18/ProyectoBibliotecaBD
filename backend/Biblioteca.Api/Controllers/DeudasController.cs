using System.ComponentModel.DataAnnotations;
using Biblioteca.Application.DTOs.Circulacion;
using Biblioteca.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DeudasController : ControllerBase
{
    private readonly DeudaPagoService _service;

    public DeudasController(DeudaPagoService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DeudaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<DeudaDetalleDto>>> Listar(
        [FromQuery, Range(1, int.MaxValue)] int? idLector,
        [FromQuery, MaxLength(20)] string? estado,
        CancellationToken ct) =>
        Ok(await _service.ListarDeudasAsync(idLector, estado, ct));

    [HttpPatch("{idDeuda:int}/anular")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Anular([Range(1, int.MaxValue)] int idDeuda, CancellationToken ct)
    {
        await _service.AnularDeudaAsync(idDeuda, ct);
        return NoContent();
    }
}
