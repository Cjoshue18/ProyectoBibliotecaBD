using System.ComponentModel.DataAnnotations;
using Biblioteca.Application.DTOs.Lectores;
using Biblioteca.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LectoresController : ControllerBase
{
    private readonly LectorService _service;

    public LectoresController(LectorService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LectorResumenDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<LectorResumenDto>>> Listar(
        [FromQuery, MaxLength(200)] string? q,
        CancellationToken ct) =>
        Ok(await _service.ListarAsync(q, ct));

    [HttpPost("alumnos")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarAlumno(RegistrarAlumnoRequest req, CancellationToken ct)
    {
        var id = await _service.RegistrarAlumnoAsync(req, ct);
        return CreatedAtAction(nameof(Listar), new { id });
    }

    [HttpPost("docentes")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarDocente(RegistrarDocenteRequest req, CancellationToken ct)
    {
        var id = await _service.RegistrarDocenteAsync(req, ct);
        return CreatedAtAction(nameof(Listar), new { id });
    }

    [HttpPut("{idLector:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(
        [Range(1, int.MaxValue)] int idLector,
        ActualizarLectorRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarAsync(idLector, req, ct);
        return NoContent();
    }

    [HttpPatch("{idLector:int}/estado")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        [Range(1, int.MaxValue)] int idLector,
        CambiarEstadoLectorRequest req,
        CancellationToken ct)
    {
        await _service.CambiarEstadoAsync(idLector, req, ct);
        return NoContent();
    }
}
