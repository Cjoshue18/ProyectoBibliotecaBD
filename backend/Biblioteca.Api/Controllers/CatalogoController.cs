using System.ComponentModel.DataAnnotations;
using Biblioteca.Application.DTOs.Catalogo;
using Biblioteca.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogoController : ControllerBase
{
    private readonly CatalogoService _service;

    public CatalogoController(CatalogoService service) => _service = service;

    [HttpGet("facultades")]
    [ProducesResponseType(typeof(IReadOnlyList<FacultadDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultadDto>>> ListarFacultades(CancellationToken ct) =>
        Ok(await _service.ListarFacultadesAsync(ct));

    [HttpPost("facultades")]
    [ProducesResponseType(typeof(FacultadDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacultadDto>> CrearFacultad(GuardarFacultadRequest req, CancellationToken ct)
    {
        var created = await _service.CrearFacultadAsync(req, ct);
        return CreatedAtAction(nameof(ListarFacultades), created);
    }

    [HttpGet("editoriales")]
    [ProducesResponseType(typeof(IReadOnlyList<EditorialDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EditorialDto>>> ListarEditoriales(CancellationToken ct) =>
        Ok(await _service.ListarEditorialesAsync(ct));

    [HttpPost("editoriales")]
    [ProducesResponseType(typeof(EditorialDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EditorialDto>> CrearEditorial(GuardarEditorialRequest req, CancellationToken ct)
    {
        var created = await _service.CrearEditorialAsync(req, ct);
        return CreatedAtAction(nameof(ListarEditoriales), created);
    }

    [HttpGet("autores")]
    [ProducesResponseType(typeof(IReadOnlyList<AutorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AutorDto>>> ListarAutores(CancellationToken ct) =>
        Ok(await _service.ListarAutoresAsync(ct));

    [HttpPost("autores")]
    [ProducesResponseType(typeof(AutorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AutorDto>> CrearAutor(GuardarAutorRequest req, CancellationToken ct)
    {
        var created = await _service.CrearAutorAsync(req, ct);
        return CreatedAtAction(nameof(ListarAutores), created);
    }

    [HttpGet("libros")]
    [ProducesResponseType(typeof(IReadOnlyList<LibroCatalogoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<LibroCatalogoDto>>> ListarCatalogo(
        [FromQuery, MaxLength(200)] string? q,
        CancellationToken ct) =>
        Ok(await _service.ListarCatalogoAsync(q, ct));

    [HttpPost("libros")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CrearLibro(CrearLibroRequest req, CancellationToken ct)
    {
        var id = await _service.CrearLibroAsync(req, ct);
        return CreatedAtAction(nameof(ListarCatalogo), new { id });
    }

    [HttpPut("libros/{idLibro:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarLibro(
        [Range(1, int.MaxValue)] int idLibro,
        ActualizarLibroRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarLibroAsync(idLibro, req, ct);
        return NoContent();
    }

    [HttpPost("ediciones")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearEdicion(CrearEdicionRequest req, CancellationToken ct)
    {
        await _service.CrearEdicionAsync(req, ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("ejemplares")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearEjemplar(CrearEjemplarRequest req, CancellationToken ct)
    {
        await _service.CrearEjemplarAsync(req, ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPatch("ejemplares/{isbn}/{numeroCopia:int}/estado")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstadoEjemplar(
        [Required, StringLength(20, MinimumLength = 1)] string isbn,
        [Range(1, short.MaxValue)] short numeroCopia,
        CambiarEstadoEjemplarRequest req,
        CancellationToken ct)
    {
        var estado = await _service.CambiarEstadoEjemplarAsync(isbn, numeroCopia, req, ct);
        return Ok(new { isbn, numeroCopia, tipoEstadoFisico = estado });
    }

    [HttpPatch("ejemplares/{isbn}/{numeroCopia:int}/facultad")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TrasladarEjemplar(
        [Required, StringLength(20, MinimumLength = 1)] string isbn,
        [Range(1, short.MaxValue)] short numeroCopia,
        TrasladarEjemplarRequest req,
        CancellationToken ct)
    {
        await _service.TrasladarEjemplarAsync(isbn, numeroCopia, req, ct);
        return NoContent();
    }

    [HttpPut("facultades/{idFacultad:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarFacultad(
        [Range(1, int.MaxValue)] int idFacultad,
        GuardarFacultadRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarFacultadAsync(idFacultad, req, ct);
        return NoContent();
    }

    [HttpPut("editoriales/{idEditorial:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActualizarEditorial(
        [Range(1, int.MaxValue)] int idEditorial,
        GuardarEditorialRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarEditorialAsync(idEditorial, req, ct);
        return NoContent();
    }

    [HttpPut("autores/{idAutor:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarAutor(
        [Range(1, int.MaxValue)] int idAutor,
        GuardarAutorRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarAutorAsync(idAutor, req, ct);
        return NoContent();
    }

    [HttpPut("ediciones/{isbn}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarEdicion(
        [Required, StringLength(20, MinimumLength = 1)] string isbn,
        ActualizarEdicionRequest req,
        CancellationToken ct)
    {
        await _service.ActualizarEdicionAsync(isbn, req, ct);
        return NoContent();
    }
}
