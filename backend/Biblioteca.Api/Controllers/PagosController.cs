using System.ComponentModel.DataAnnotations;
using Biblioteca.Application.DTOs.Circulacion;
using Biblioteca.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PagosController : ControllerBase
{
    private readonly DeudaPagoService _service;

    public PagosController(DeudaPagoService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PagoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PagoDto>>> Listar(
        [FromQuery, Range(1, int.MaxValue)] int? idLector,
        CancellationToken ct) =>
        Ok(await _service.ListarPagosAsync(idLector, ct));

    [HttpPost]
    [ProducesResponseType(typeof(PagoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PagoDto>> Registrar(RegistrarPagoRequest req, CancellationToken ct)
    {
        var pago = await _service.RegistrarPagoAsync(req, ct);
        return CreatedAtAction(nameof(Listar), pago);
    }
}
