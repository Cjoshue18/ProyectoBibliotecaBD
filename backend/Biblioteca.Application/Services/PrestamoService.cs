using Biblioteca.Application.Domain;
using Biblioteca.Application.DTOs.Circulacion;
using Biblioteca.Application.Exceptions;
using Biblioteca.Application.Services.Internal;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Application.Services;

public class PrestamoService
{
    private readonly BibliotecaDbContext _db;
    private readonly IBibliotecaSpExecutor _spExecutor;

    public PrestamoService(BibliotecaDbContext db, IBibliotecaSpExecutor? spExecutor = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
        _spExecutor = spExecutor ?? new BibliotecaSpExecutor(db);
    }

    public async Task<IReadOnlyList<PrestamoDetalleDto>> ListarAsync(bool? soloActivos, int? idLector, CancellationToken ct = default)
    {
        var ahora = RelojPeru.Ahora();
        var query = _db.Prestamos.AsNoTracking();

        if (soloActivos == true)
            query = query.Where(p => p.FechaDevolucionReal == null);
        if (idLector.HasValue)
            query = query.Where(p => p.IdLector == idLector.Value);

        var items = await query
            .OrderByDescending(p => p.FechaPrestamo)
            .Select(p => new
            {
                p.IdPrestamo,
                p.FechaPrestamo,
                p.FechaVencimiento,
                p.FechaDevolucionReal,
                p.TipoPrestamo,
                p.IdLector,
                p.Lector.Nombres,
                p.Lector.ApellidoPaterno,
                p.Isbn,
                p.NumeroCopia,
                TituloLibro = p.Ejemplar.Edicion.Libro.Titulo
            })
            .ToListAsync(ct);

        return items.Select(p =>
        {
            var estado = p.FechaDevolucionReal.HasValue
                ? "Devuelto"
                : p.FechaVencimiento < ahora ? "Vencido" : "Activo";

            return new PrestamoDetalleDto(
                p.IdPrestamo, p.FechaPrestamo, p.FechaVencimiento, p.FechaDevolucionReal,
                p.TipoPrestamo, estado, p.IdLector,
                CirculacionInternals.FormatearNombreCorto(p.Nombres, p.ApellidoPaterno),
                p.Isbn, p.NumeroCopia, p.TituloLibro);
        }).ToList();
    }

    public Task<int> RegistrarPrestamoAsync(RegistrarPrestamoRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var isbn = LectorValidaciones.ValidarTextoObligatorio(req.Isbn, nameof(req.Isbn));
        var tipoPrestamo = LectorValidaciones.ValidarTextoObligatorio(req.TipoPrestamo, nameof(req.TipoPrestamo));
        if (req.NumeroCopia < 1)
            throw new ReglaNegocioException("El número de copia debe ser mayor o igual a 1.");

        return SqlErrorMapper.EjecutarAsync(() => _spExecutor.RegistrarPrestamoAsync(
            new RegistrarPrestamoSpParams(req.IdLector, isbn, req.NumeroCopia, tipoPrestamo),
            ct));
    }

    public async Task<DevolucionResultadoDto> RegistrarDevolucionAsync(int idPrestamo, CancellationToken ct = default)
    {
        var resultado = await SqlErrorMapper.EjecutarAsync(() =>
            _spExecutor.RegistrarDevolucionAsync(idPrestamo, ct));

        return new DevolucionResultadoDto(
            resultado.IdPrestamo,
            resultado.FechaDevolucionReal,
            resultado.DiasRetraso,
            resultado.IdDeuda,
            resultado.MontoDeuda,
            resultado.FechaFinSuspension);
    }
}
