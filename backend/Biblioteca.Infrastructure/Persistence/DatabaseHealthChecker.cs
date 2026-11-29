using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Infrastructure.Persistence;

public class DatabaseHealthChecker
{
    private readonly BibliotecaDbContext _context;

    public DatabaseHealthChecker(BibliotecaDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public async Task<(bool CanConnect, int FacultadesCount)> CheckAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var facultadesCount = await _context.Facultades
                .AsNoTracking()
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);

            return (true, facultadesCount);
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            return (false, 0);
        }
    }
}
