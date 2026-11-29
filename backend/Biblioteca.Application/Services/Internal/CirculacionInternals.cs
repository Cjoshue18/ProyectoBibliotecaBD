using System.Data;
using Biblioteca.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Application.Services.Internal;

internal static class CirculacionInternals
{
    public static string FormatearNombreCorto(string nombres, string apellidoPaterno) =>
        $"{nombres} {apellidoPaterno}".Trim();

    public static Task<DateTime?> ObtenerSuspensionVigenteAsync(
        BibliotecaDbContext db,
        int idLector,
        int? idDeudaExcluida,
        int? idPrestamoExcluido,
        CancellationToken ct)
    {
        var query = db.Deudas
            .Where(d => d.Prestamo.IdLector == idLector
                && d.FechaFinSuspension != null
                && d.EstadoDeuda != "Anulada");

        if (idDeudaExcluida.HasValue)
            query = query.Where(d => d.IdDeuda != idDeudaExcluida.Value);

        if (idPrestamoExcluido.HasValue)
            query = query.Where(d => d.IdPrestamo != idPrestamoExcluido.Value);

        return query.MaxAsync(d => d.FechaFinSuspension, ct);
    }

    public static async Task<T> EjecutarEnTransaccionSerializableAsync<T>(
        BibliotecaDbContext db,
        Func<Task<T>> operacion,
        CancellationToken ct)
    {
        if (!db.Database.IsRelational())
            return await operacion();

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var resultado = await operacion();
            await tx.CommitAsync(ct);
            return resultado;
        });
    }

    public static Task EjecutarEnTransaccionSerializableAsync(
        BibliotecaDbContext db,
        Func<Task> operacion,
        CancellationToken ct) =>
        EjecutarEnTransaccionSerializableAsync(
            db,
            async () =>
            {
                await operacion();
                return true;
            },
            ct);
}
