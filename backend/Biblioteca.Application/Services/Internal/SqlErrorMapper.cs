using Biblioteca.Application.Exceptions;
using Microsoft.Data.SqlClient;

namespace Biblioteca.Application.Services.Internal;

public static class SqlErrorMapper
{
    public static async Task<T> EjecutarAsync<T>(Func<Task<T>> accion)
    {
        try
        {
            return await accion();
        }
        catch (SqlException ex)
        {
            throw Traducir(ex.Number, ex.Message);
        }
    }

    public static Exception Traducir(int numero, string mensaje) => numero switch
    {
        50002 or 50024 or 50042 => new ConflictException(mensaje),
        2627 or 2601 => new ConflictException("Ya existe un registro con los mismos datos únicos (documento, correo o código)."),
        50014 or 50032 or 50033 or 50041 => new NotFoundException(mensaje),
        >= 50000 and <= 50099 or 547 => new ReglaNegocioException(mensaje),
        _ => new ReglaNegocioException(mensaje)
    };
}
