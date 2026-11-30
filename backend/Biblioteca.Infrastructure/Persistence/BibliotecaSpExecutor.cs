using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Infrastructure.Persistence;

public interface IBibliotecaSpExecutor
{
    Task<int> RegistrarLectorAsync(RegistrarLectorSpParams p, CancellationToken ct = default);
    Task<int> RegistrarPrestamoAsync(RegistrarPrestamoSpParams p, CancellationToken ct = default);
    Task<RegistrarDevolucionSpResult> RegistrarDevolucionAsync(int idPrestamo, CancellationToken ct = default);
}

public sealed record RegistrarLectorSpParams(
    string TipoDoc,
    string NumeroDoc,
    string Nombres,
    string ApellidoPaterno,
    string? ApellidoMaterno,
    string CorreoInstitucional,
    string? Telefono,
    string? Direccion,
    string TipoLector,
    int IdFacultad,
    string? CodigoAlumno,
    byte? Ciclo,
    string? CategoriaDocente);

public sealed record RegistrarPrestamoSpParams(
    int IdLector,
    string Isbn,
    short NumeroCopia,
    string TipoPrestamo);

public sealed record RegistrarDevolucionSpResult(
    int IdPrestamo,
    DateTime FechaDevolucionReal,
    int DiasRetraso,
    int? IdDeuda,
    decimal? MontoDeuda,
    DateTime? FechaFinSuspension);

public sealed class BibliotecaSpExecutor : IBibliotecaSpExecutor
{
    private readonly BibliotecaDbContext _db;

    public BibliotecaSpExecutor(BibliotecaDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<int> RegistrarLectorAsync(RegistrarLectorSpParams p, CancellationToken ct = default) =>
        EjecutarAsync(async conn =>
        {
            await using var cmd = CrearSpCommand(conn, "dbo.sp_registrar_lector");
            cmd.Parameters.Add(new SqlParameter("@tipo_doc", SqlDbType.VarChar, 10) { Value = p.TipoDoc });
            cmd.Parameters.Add(new SqlParameter("@numero_doc", SqlDbType.VarChar, 20) { Value = p.NumeroDoc });
            cmd.Parameters.Add(new SqlParameter("@nombres", SqlDbType.VarChar, 100) { Value = p.Nombres });
            cmd.Parameters.Add(new SqlParameter("@apellido_paterno", SqlDbType.VarChar, 50) { Value = p.ApellidoPaterno });
            cmd.Parameters.Add(new SqlParameter("@apellido_materno", SqlDbType.VarChar, 50) { Value = (object?)p.ApellidoMaterno ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@correo_institucional", SqlDbType.VarChar, 100) { Value = p.CorreoInstitucional });
            cmd.Parameters.Add(new SqlParameter("@telefono", SqlDbType.VarChar, 15) { Value = (object?)p.Telefono ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@direccion", SqlDbType.VarChar, 200) { Value = (object?)p.Direccion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@tipo_lector", SqlDbType.VarChar, 20) { Value = p.TipoLector });
            cmd.Parameters.Add(new SqlParameter("@id_facultad", SqlDbType.Int) { Value = p.IdFacultad });
            cmd.Parameters.Add(new SqlParameter("@codigo_alumno", SqlDbType.VarChar, 9) { Value = (object?)p.CodigoAlumno ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@ciclo", SqlDbType.TinyInt) { Value = (object?)p.Ciclo ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@categoria_docente", SqlDbType.VarChar, 20) { Value = (object?)p.CategoriaDocente ?? DBNull.Value });

            var outId = new SqlParameter("@id_lector", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(outId);

            await cmd.ExecuteNonQueryAsync(ct);
            return (int)outId.Value;
        }, ct);

    public Task<int> RegistrarPrestamoAsync(RegistrarPrestamoSpParams p, CancellationToken ct = default) =>
        EjecutarAsync(async conn =>
        {
            await using var cmd = CrearSpCommand(conn, "dbo.sp_registrar_prestamo");
            cmd.Parameters.Add(new SqlParameter("@id_lector", SqlDbType.Int) { Value = p.IdLector });
            cmd.Parameters.Add(new SqlParameter("@isbn", SqlDbType.VarChar, 20) { Value = p.Isbn });
            cmd.Parameters.Add(new SqlParameter("@numero_copia", SqlDbType.SmallInt) { Value = p.NumeroCopia });
            cmd.Parameters.Add(new SqlParameter("@tipo_prestamo", SqlDbType.VarChar, 20) { Value = p.TipoPrestamo });

            var outId = new SqlParameter("@id_prestamo", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(outId);

            await cmd.ExecuteNonQueryAsync(ct);
            return (int)outId.Value;
        }, ct);

    public Task<RegistrarDevolucionSpResult> RegistrarDevolucionAsync(int idPrestamo, CancellationToken ct = default) =>
        EjecutarAsync(async conn =>
        {
            await using var cmd = CrearSpCommand(conn, "dbo.sp_registrar_devolucion");
            cmd.Parameters.Add(new SqlParameter("@id_prestamo", SqlDbType.Int) { Value = idPrestamo });

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                throw new InvalidOperationException("El procedimiento sp_registrar_devolucion no devolvió resultados.");

            return new RegistrarDevolucionSpResult(
                reader.GetInt32(0),
                reader.GetDateTime(1),
                reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetDateTime(5));
        }, ct);

    private SqlCommand CrearSpCommand(System.Data.Common.DbConnection conn, string nombreSp)
    {
        var cmd = (SqlCommand)conn.CreateCommand();
        cmd.CommandText = nombreSp;
        cmd.CommandType = CommandType.StoredProcedure;
        var timeout = _db.Database.GetCommandTimeout();
        if (timeout.HasValue)
            cmd.CommandTimeout = timeout.Value;
        return cmd;
    }

    private async Task<T> EjecutarAsync<T>(Func<System.Data.Common.DbConnection, Task<T>> accion, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var conn = _db.Database.GetDbConnection();
            var cerrarAlFinal = conn.State != ConnectionState.Open;
            if (cerrarAlFinal)
                await _db.Database.OpenConnectionAsync(ct);

            try
            {
                return await accion(conn);
            }
            finally
            {
                if (cerrarAlFinal)
                    await _db.Database.CloseConnectionAsync();
            }
        });
    }
}
