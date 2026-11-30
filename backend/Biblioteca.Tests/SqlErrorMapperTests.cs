using Biblioteca.Application.Exceptions;
using Biblioteca.Application.Services.Internal;

namespace Biblioteca.Tests;

public class SqlErrorMapperTests
{
    [Theory]
    [InlineData(50002)]
    [InlineData(50042)]
    [InlineData(2627)]
    [InlineData(2601)]
    public void Traducir_CodigosDeConflicto_DevuelveConflictException(int numero)
    {
        var ex = SqlErrorMapper.Traducir(numero, "conflicto");

        Assert.IsType<ConflictException>(ex);
    }

    [Theory]
    [InlineData(50014)]
    [InlineData(50032)]
    [InlineData(50033)]
    [InlineData(50041)]
    public void Traducir_CodigosNoEncontrado_DevuelveNotFoundException(int numero)
    {
        var ex = SqlErrorMapper.Traducir(numero, "no encontrado");

        Assert.IsType<NotFoundException>(ex);
    }

    [Theory]
    [InlineData(50001)]
    [InlineData(50003)]
    [InlineData(50004)]
    [InlineData(50005)]
    [InlineData(50006)]
    [InlineData(50007)]
    [InlineData(50034)]
    [InlineData(547)]
    public void Traducir_CodigosDeRegla_DevuelveReglaNegocioException(int numero)
    {
        var ex = SqlErrorMapper.Traducir(numero, "regla incumplida");

        Assert.IsType<ReglaNegocioException>(ex);
    }
}
