using Biblioteca.Application.Domain;
using Biblioteca.Application.Domain.EstadosEjemplar;
using Biblioteca.Application.DTOs.Catalogo;
using Biblioteca.Application.Exceptions;
using Biblioteca.Infrastructure.Entities;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Application.Services;

public class CatalogoService
{
    private readonly BibliotecaDbContext _db;

    public CatalogoService(BibliotecaDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<FacultadDto>> ListarFacultadesAsync(CancellationToken ct = default) =>
        await _db.Facultades.AsNoTracking()
            .OrderBy(f => f.NombreFacultad)
            .Select(f => new FacultadDto(f.IdFacultad, f.NombreFacultad))
            .ToListAsync(ct);

    public async Task<FacultadDto> CrearFacultadAsync(GuardarFacultadRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreFacultad, nameof(req.NombreFacultad));
        var entity = new Facultad { NombreFacultad = nombre };
        _db.Facultades.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new FacultadDto(entity.IdFacultad, entity.NombreFacultad);
    }

    public async Task<IReadOnlyList<EditorialDto>> ListarEditorialesAsync(CancellationToken ct = default) =>
        await _db.Editoriales.AsNoTracking()
            .OrderBy(e => e.NombreEditorial)
            .Select(e => new EditorialDto(e.IdEditorial, e.NombreEditorial, e.PaisOrigen))
            .ToListAsync(ct);

    public async Task<EditorialDto> CrearEditorialAsync(GuardarEditorialRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreEditorial, nameof(req.NombreEditorial));
        var paisOrigen = LectorValidaciones.ValidarTextoObligatorio(req.PaisOrigen, nameof(req.PaisOrigen));
        if (await _db.Editoriales.AnyAsync(e => e.NombreEditorial == nombre, ct))
            throw new ConflictException($"Ya existe una editorial llamada '{nombre}'.");

        var entity = new Editorial { NombreEditorial = nombre, PaisOrigen = paisOrigen };
        _db.Editoriales.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new EditorialDto(entity.IdEditorial, entity.NombreEditorial, entity.PaisOrigen);
    }

    public async Task<IReadOnlyList<AutorDto>> ListarAutoresAsync(CancellationToken ct = default) =>
        await _db.Autores.AsNoTracking()
            .OrderBy(a => a.NombreAutor)
            .Select(a => new AutorDto(a.IdAutor, a.NombreAutor))
            .ToListAsync(ct);

    public async Task<AutorDto> CrearAutorAsync(GuardarAutorRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreAutor, nameof(req.NombreAutor));
        var entity = new Autor { NombreAutor = nombre };
        _db.Autores.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new AutorDto(entity.IdAutor, entity.NombreAutor);
    }

    public async Task<IReadOnlyList<LibroCatalogoDto>> ListarCatalogoAsync(string? q, CancellationToken ct = default)
    {
        var query = _db.Libros.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(l =>
                l.Titulo.Contains(term) ||
                l.LibroAutores.Any(la => la.Autor.NombreAutor.Contains(term)) ||
                l.Ediciones.Any(ed => ed.Isbn.Contains(term)));
        }

        var libros = await query
            .AsSplitQuery()
            .OrderBy(l => l.Titulo)
            .Select(l => new
            {
                l.IdLibro,
                l.Titulo,
                Autores = l.LibroAutores
                    .OrderBy(la => la.Autor.NombreAutor)
                    .Select(la => new AutorDto(la.IdAutor, la.Autor.NombreAutor))
                    .ToList(),
                Ediciones = l.Ediciones
                    .OrderBy(ed => ed.NumeroEdicion)
                    .ThenBy(ed => ed.Isbn)
                    .Select(ed => new
                    {
                        ed.Isbn,
                        ed.NumeroEdicion,
                        ed.AnioPublicacion,
                        ed.IdEditorial,
                        NombreEditorial = ed.Editorial.NombreEditorial,
                        Ejemplares = ed.Ejemplares
                            .OrderBy(ej => ej.NumeroCopia)
                            .Select(ej => new
                            {
                                ej.NumeroCopia,
                                ej.TipoEstadoFisico,
                                ej.IdFacultad,
                                NombreFacultad = ej.Facultad.NombreFacultad,
                                TienePrestamoActivo = ej.Prestamos.Any(p => p.FechaDevolucionReal == null)
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .ToListAsync(ct);

        return libros.Select(l => new LibroCatalogoDto(
            l.IdLibro,
            l.Titulo,
            l.Autores,
            l.Ediciones.Select(ed => new EdicionCatalogoDto(
                ed.Isbn,
                ed.NumeroEdicion,
                ed.AnioPublicacion,
                ed.IdEditorial,
                ed.NombreEditorial,
                ed.Ejemplares.Select(ej => new EjemplarDto(
                    ej.NumeroCopia,
                    ej.TipoEstadoFisico,
                    ej.IdFacultad,
                    ej.NombreFacultad,
                    EstadoEjemplarFactory.Crear(ej.TipoEstadoFisico).PuedePrestarse && !ej.TienePrestamoActivo
                )).ToList()
            )).ToList()
        )).ToList();
    }

    public async Task<int> CrearLibroAsync(CrearLibroRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var titulo = LectorValidaciones.ValidarTextoObligatorio(req.Titulo, nameof(req.Titulo));
        if (req.IdsAutores is null || req.IdsAutores.Count == 0)
            throw new ReglaNegocioException("El libro debe tener al menos un autor.");

        var idsUnicos = req.IdsAutores.Distinct().ToList();
        var autoresExistentes = await _db.Autores.CountAsync(a => idsUnicos.Contains(a.IdAutor), ct);
        if (autoresExistentes != idsUnicos.Count)
            throw new NotFoundException("Uno o más autores indicados no existen.");

        var libro = new Libro { Titulo = titulo };
        foreach (var idAutor in idsUnicos)
            libro.LibroAutores.Add(new LibroAutor { IdAutor = idAutor });

        _db.Libros.Add(libro);
        await _db.SaveChangesAsync(ct);
        return libro.IdLibro;
    }

    public async Task ActualizarLibroAsync(int idLibro, ActualizarLibroRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var titulo = LectorValidaciones.ValidarTextoObligatorio(req.Titulo, nameof(req.Titulo));
        var libro = await _db.Libros.FindAsync([idLibro], ct)
            ?? throw new NotFoundException($"No existe el libro con id {idLibro}.");
        libro.Titulo = titulo;
        await _db.SaveChangesAsync(ct);
    }

    public async Task CrearEdicionAsync(CrearEdicionRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbn = LectorValidaciones.ValidarTextoObligatorio(req.Isbn, nameof(req.Isbn));
        if (req.NumeroEdicion < 1)
            throw new ReglaNegocioException("El número de edición debe ser mayor o igual a 1.");

        var anioActual = RelojPeru.Ahora().Year;
        if (req.AnioPublicacion < 1900 || req.AnioPublicacion > anioActual)
            throw new ReglaNegocioException($"El año de publicación debe estar entre 1900 y {anioActual}.");

        if (await _db.Ediciones.AnyAsync(e => e.Isbn == isbn, ct))
            throw new ConflictException($"Ya existe una edición con ISBN '{isbn}'.");
        if (!await _db.Libros.AnyAsync(l => l.IdLibro == req.IdLibro, ct))
            throw new NotFoundException($"No existe el libro {req.IdLibro}.");
        if (!await _db.Editoriales.AnyAsync(e => e.IdEditorial == req.IdEditorial, ct))
            throw new NotFoundException($"No existe la editorial {req.IdEditorial}.");

        _db.Ediciones.Add(new Edicion
        {
            Isbn = isbn,
            NumeroEdicion = req.NumeroEdicion,
            AnioPublicacion = req.AnioPublicacion,
            IdEditorial = req.IdEditorial,
            IdLibro = req.IdLibro
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task CrearEjemplarAsync(CrearEjemplarRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbn = LectorValidaciones.ValidarTextoObligatorio(req.Isbn, nameof(req.Isbn));
        if (req.NumeroCopia < 1)
            throw new ReglaNegocioException("El número de copia debe ser mayor o igual a 1.");

        if (!await _db.Ediciones.AnyAsync(e => e.Isbn == isbn, ct))
            throw new NotFoundException($"No existe la edición con ISBN '{isbn}'.");
        if (!await _db.Facultades.AnyAsync(f => f.IdFacultad == req.IdFacultad, ct))
            throw new NotFoundException($"No existe la facultad {req.IdFacultad}.");
        if (await _db.Ejemplares.AnyAsync(e => e.Isbn == isbn && e.NumeroCopia == req.NumeroCopia, ct))
            throw new ConflictException($"Ya existe la copia #{req.NumeroCopia} para el ISBN '{isbn}'.");

        _db.Ejemplares.Add(new Ejemplar
        {
            Isbn = isbn,
            NumeroCopia = req.NumeroCopia,
            TipoEstadoFisico = "Bueno",
            IdFacultad = req.IdFacultad
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<string> CambiarEstadoEjemplarAsync(string isbn, short numeroCopia, CambiarEstadoEjemplarRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbnNormalizado = LectorValidaciones.ValidarTextoObligatorio(isbn, nameof(isbn));
        if (numeroCopia < 1)
            throw new ReglaNegocioException("El número de copia debe ser mayor o igual a 1.");

        var nuevoEstadoSolicitado = LectorValidaciones.ValidarTextoObligatorio(req.NuevoEstado, nameof(req.NuevoEstado));
        var ejemplar = await _db.Ejemplares.FindAsync([isbnNormalizado, numeroCopia], ct)
            ?? throw new NotFoundException($"No existe el ejemplar {isbnNormalizado} copia #{numeroCopia}.");

        var estadoActual = EstadoEjemplarFactory.Crear(ejemplar.TipoEstadoFisico);
        var nuevoEstado = estadoActual.TransicionarA(nuevoEstadoSolicitado);

        ejemplar.TipoEstadoFisico = nuevoEstado.Nombre;
        await _db.SaveChangesAsync(ct);
        return ejemplar.TipoEstadoFisico;
    }

    public async Task TrasladarEjemplarAsync(string isbn, short numeroCopia, TrasladarEjemplarRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbnNormalizado = LectorValidaciones.ValidarTextoObligatorio(isbn, nameof(isbn));
        if (numeroCopia < 1)
            throw new ReglaNegocioException("El número de copia debe ser mayor o igual a 1.");

        var ejemplar = await _db.Ejemplares.FindAsync([isbnNormalizado, numeroCopia], ct)
            ?? throw new NotFoundException($"No existe el ejemplar {isbnNormalizado} copia #{numeroCopia}.");
        if (!await _db.Facultades.AnyAsync(f => f.IdFacultad == req.IdFacultad, ct))
            throw new NotFoundException($"No existe la facultad {req.IdFacultad}.");

        ejemplar.IdFacultad = req.IdFacultad;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActualizarFacultadAsync(int idFacultad, GuardarFacultadRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreFacultad, nameof(req.NombreFacultad));
        var entity = await _db.Facultades.FindAsync([idFacultad], ct)
            ?? throw new NotFoundException($"No existe la facultad {idFacultad}.");

        entity.NombreFacultad = nombre;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActualizarEditorialAsync(int idEditorial, GuardarEditorialRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreEditorial, nameof(req.NombreEditorial));
        var paisOrigen = LectorValidaciones.ValidarTextoObligatorio(req.PaisOrigen, nameof(req.PaisOrigen));
        var entity = await _db.Editoriales.FindAsync([idEditorial], ct)
            ?? throw new NotFoundException($"No existe la editorial {idEditorial}.");

        if (await _db.Editoriales.AnyAsync(e => e.NombreEditorial == nombre && e.IdEditorial != idEditorial, ct))
            throw new ConflictException($"Ya existe una editorial llamada '{nombre}'.");

        entity.NombreEditorial = nombre;
        entity.PaisOrigen = paisOrigen;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActualizarAutorAsync(int idAutor, GuardarAutorRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var nombre = LectorValidaciones.ValidarTextoObligatorio(req.NombreAutor, nameof(req.NombreAutor));
        var entity = await _db.Autores.FindAsync([idAutor], ct)
            ?? throw new NotFoundException($"No existe el autor {idAutor}.");

        entity.NombreAutor = nombre;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActualizarEdicionAsync(string isbn, ActualizarEdicionRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbnNormalizado = LectorValidaciones.ValidarTextoObligatorio(isbn, nameof(isbn));
        if (req.NumeroEdicion < 1)
            throw new ReglaNegocioException("El número de edición debe ser mayor o igual a 1.");

        var anioActual = RelojPeru.Ahora().Year;
        if (req.AnioPublicacion < 1900 || req.AnioPublicacion > anioActual)
            throw new ReglaNegocioException($"El año de publicación debe estar entre 1900 y {anioActual}.");

        var entity = await _db.Ediciones.FindAsync([isbnNormalizado], ct)
            ?? throw new NotFoundException($"No existe la edición con ISBN '{isbnNormalizado}'.");
        if (!await _db.Editoriales.AnyAsync(e => e.IdEditorial == req.IdEditorial, ct))
            throw new NotFoundException($"No existe la editorial {req.IdEditorial}.");

        entity.NumeroEdicion = req.NumeroEdicion;
        entity.AnioPublicacion = req.AnioPublicacion;
        entity.IdEditorial = req.IdEditorial;
        await _db.SaveChangesAsync(ct);
    }
}
