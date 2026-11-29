using Biblioteca.Application.Domain;
using Biblioteca.Application.DTOs.Circulacion;
using Biblioteca.Application.Exceptions;
using Biblioteca.Application.Services.Internal;
using Biblioteca.Infrastructure.Entities;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Application.Services;

public class DeudaPagoService
{
    private readonly BibliotecaDbContext _db;

    public DeudaPagoService(BibliotecaDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<DeudaDetalleDto>> ListarDeudasAsync(int? idLector, string? estado, CancellationToken ct = default)
    {
        var ahora = RelojPeru.Ahora();
        var query = _db.Deudas.AsNoTracking();

        if (idLector.HasValue)
            query = query.Where(d => d.Prestamo.IdLector == idLector.Value);
        if (!string.IsNullOrWhiteSpace(estado))
            query = query.Where(d => d.EstadoDeuda == estado.Trim());

        var deudas = await query
            .OrderByDescending(d => d.IdDeuda)
            .Select(d => new
            {
                d.IdDeuda,
                d.IdPrestamo,
                d.Prestamo.IdLector,
                d.Prestamo.Lector.Nombres,
                d.Prestamo.Lector.ApellidoPaterno,
                TituloLibro = d.Prestamo.Ejemplar.Edicion.Libro.Titulo,
                d.TarifaDiaria,
                d.Prestamo.FechaVencimiento,
                d.Prestamo.FechaDevolucionReal,
                d.FechaFinSuspension,
                d.EstadoDeuda
            })
            .ToListAsync(ct);

        return deudas.Select(d =>
        {
            var fechaCorte = d.FechaDevolucionReal ?? ahora;
            var dias = CalculadoraSanciones.CalcularDiasRetraso(d.FechaVencimiento, fechaCorte);
            var monto = CalculadoraSanciones.CalcularMontoDeuda(dias, d.TarifaDiaria);

            return new DeudaDetalleDto(
                d.IdDeuda, d.IdPrestamo, d.IdLector,
                CirculacionInternals.FormatearNombreCorto(d.Nombres, d.ApellidoPaterno),
                d.TituloLibro,
                d.TarifaDiaria, dias, monto, d.FechaFinSuspension, d.EstadoDeuda);
        }).ToList();
    }

    public Task AnularDeudaAsync(int idDeuda, CancellationToken ct = default)
    {
        var ahora = RelojPeru.Ahora();
        return CirculacionInternals.EjecutarEnTransaccionSerializableAsync(
            _db,
            () => AnularDeudaCoreAsync(idDeuda, ahora, ct),
            ct);
    }

    private async Task AnularDeudaCoreAsync(int idDeuda, DateTime ahora, CancellationToken ct)
    {
        var deuda = await _db.Deudas
            .Include(d => d.Prestamo).ThenInclude(p => p.Lector)
            .FirstOrDefaultAsync(d => d.IdDeuda == idDeuda, ct)
            ?? throw new NotFoundException($"No existe la deuda {idDeuda}.");

        if (deuda.EstadoDeuda != "Pendiente")
            throw new ConflictException($"Solo se pueden anular deudas en estado 'Pendiente' (actual: '{deuda.EstadoDeuda}').");

        deuda.EstadoDeuda = "Anulada";
        await IntentarReactivarLectorAsync(deuda.Prestamo.Lector, deuda, ahora, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PagoDto>> ListarPagosAsync(int? idLector, CancellationToken ct = default)
    {
        var query = _db.Pagos.AsNoTracking().AsQueryable();
        if (idLector.HasValue)
            query = query.Where(p => p.Deuda.Prestamo.IdLector == idLector.Value);

        return await query.OrderByDescending(p => p.FechaPago)
            .Select(p => new PagoDto(p.IdPago, p.NumeroRecibo, p.FechaPago, p.MontoPagado, p.IdDeuda))
            .ToListAsync(ct);
    }

    public Task<PagoDto> RegistrarPagoAsync(RegistrarPagoRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var numeroRecibo = LectorValidaciones.ValidarTextoObligatorio(req.NumeroRecibo, nameof(req.NumeroRecibo));
        var ahora = RelojPeru.Ahora();

        return CirculacionInternals.EjecutarEnTransaccionSerializableAsync(
            _db,
            () => RegistrarPagoCoreAsync(req.IdDeuda, numeroRecibo, ahora, ct),
            ct);
    }

    private async Task<PagoDto> RegistrarPagoCoreAsync(int idDeuda, string numeroRecibo, DateTime ahora, CancellationToken ct)
    {
        var deuda = await _db.Deudas
            .Include(d => d.Prestamo).ThenInclude(p => p.Lector)
            .Include(d => d.Pago)
            .FirstOrDefaultAsync(d => d.IdDeuda == idDeuda, ct)
            ?? throw new NotFoundException($"No existe la deuda {idDeuda}.");

        if (deuda.EstadoDeuda != "Pendiente" || deuda.Pago is not null)
            throw new ConflictException($"La deuda {idDeuda} no está pendiente de pago.");

        if (!deuda.Prestamo.FechaDevolucionReal.HasValue)
            throw new ReglaNegocioException("El ejemplar debe ser devuelto antes de pagar la deuda.");

        if (await _db.Pagos.AnyAsync(p => p.NumeroRecibo == numeroRecibo, ct))
            throw new ConflictException($"Ya existe un pago registrado con el recibo '{numeroRecibo}'.");

        var dias = CalculadoraSanciones.CalcularDiasRetraso(deuda.Prestamo.FechaVencimiento, deuda.Prestamo.FechaDevolucionReal.Value);
        var monto = CalculadoraSanciones.CalcularMontoDeuda(dias, deuda.TarifaDiaria);
        if (monto <= 0)
            throw new ReglaNegocioException("El monto calculado de la deuda debe ser mayor a cero.");

        var pago = new Pago
        {
            NumeroRecibo = numeroRecibo,
            FechaPago = ahora,
            MontoPagado = monto,
            IdDeuda = deuda.IdDeuda
        };

        deuda.EstadoDeuda = "Pagada";
        _db.Pagos.Add(pago);
        await IntentarReactivarLectorAsync(deuda.Prestamo.Lector, deuda, ahora, ct);
        await _db.SaveChangesAsync(ct);

        return new PagoDto(pago.IdPago, pago.NumeroRecibo, pago.FechaPago, pago.MontoPagado, pago.IdDeuda);
    }

    private async Task IntentarReactivarLectorAsync(Lector lector, Deuda deudaResuelta, DateTime ahora, CancellationToken ct)
    {
        if (lector.EstadoLector != "Suspendido")
            return;

        var tieneOtrasPendientes = await _db.Deudas.AnyAsync(
            d => d.Prestamo.IdLector == lector.IdLector && d.IdDeuda != deudaResuelta.IdDeuda && d.EstadoDeuda == "Pendiente", ct);
        if (tieneOtrasPendientes)
            return;

        var suspensionVigente = await CirculacionInternals.ObtenerSuspensionVigenteAsync(
            _db, lector.IdLector, deudaResuelta.IdDeuda, null, ct);

        if (suspensionVigente.HasValue && suspensionVigente.Value > ahora)
            return;

        if (deudaResuelta is { EstadoDeuda: "Pagada", FechaFinSuspension: not null } && deudaResuelta.FechaFinSuspension.Value > ahora)
            return;

        lector.EstadoLector = "Activo";
    }
}
