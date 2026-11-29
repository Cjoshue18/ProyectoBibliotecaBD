using Biblioteca.Application.Domain;
using Biblioteca.Application.Exceptions;

namespace Biblioteca.Tests;

public class CirculacionReglasTests
{
    [Theory]
    [InlineData("Alumno", 3)]
    [InlineData("Docente", 5)]
    public void ObtenerCupoMaximo_RespetaRegla13(string tipoLector, int esperado)
    {
        Assert.Equal(esperado, CalculadoraSanciones.ObtenerCupoMaximo(tipoLector));
    }

    [Fact]
    public void CalcularFechaVencimiento_Sala_MismoDiaALas21()
    {
        var prestamo = new DateTime(2026, 11, 24, 15, 0, 0);

        var vencimiento = RelojPeru.CalcularFechaVencimiento(prestamo, "Sala");

        Assert.Equal(new DateTime(2026, 11, 24, 21, 0, 0), vencimiento);
    }

    [Fact]
    public void CalcularFechaVencimiento_SalaDespuesDeCierre_LanzaReglaNegocioException()
    {
        var prestamo = new DateTime(2026, 11, 24, 21, 30, 0);

        Assert.Throws<ReglaNegocioException>(() => RelojPeru.CalcularFechaVencimiento(prestamo, "Sala"));
    }

    [Fact]
    public void CalcularFechaVencimiento_Domicilio_TresDiasALas21()
    {
        var prestamo = new DateTime(2026, 11, 24, 15, 0, 0);

        var vencimiento = RelojPeru.CalcularFechaVencimiento(prestamo, "Domicilio");

        Assert.Equal(new DateTime(2026, 11, 27, 21, 0, 0), vencimiento);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 3)]
    [InlineData(2, 3)]
    [InlineData(3, 5)]
    [InlineData(4, 7)]
    [InlineData(5, 9)]
    public void CalcularDiasSuspension_RespetaFormulaPorTramos(int diasRetraso, int esperado)
    {
        Assert.Equal(esperado, CalculadoraSanciones.CalcularDiasSuspension(diasRetraso));
    }

    [Fact]
    public void CalcularDiasRetraso_AntesDeVencimiento_EsCero()
    {
        var vencimiento = new DateTime(2026, 11, 27, 21, 0, 0);
        var devolucion = new DateTime(2026, 11, 27, 18, 0, 0);

        Assert.Equal(0, CalculadoraSanciones.CalcularDiasRetraso(vencimiento, devolucion));
    }

    [Fact]
    public void CalcularDiasRetraso_DosDiasDespues_EsDos()
    {
        var vencimiento = new DateTime(2026, 11, 27, 21, 0, 0);
        var devolucion = new DateTime(2026, 11, 29, 10, 0, 0);

        Assert.Equal(2, CalculadoraSanciones.CalcularDiasRetraso(vencimiento, devolucion));
    }

    [Fact]
    public void CalcularFechaFinSuspension_CuandoYaTieneSuspensionVigente_AcumulaDias()
    {
        var devolucion = new DateTime(2026, 11, 25, 16, 0, 0);
        var vigenteHasta = new DateTime(2026, 11, 28, 16, 0, 0);

        var fin = CalculadoraSanciones.CalcularFechaFinSuspension(devolucion, vigenteHasta, 3);

        Assert.Equal(new DateTime(2026, 12, 1, 16, 0, 0), fin);
    }

    [Fact]
    public void CalcularMontoDeuda_MultiplicaDiasPorTarifa()
    {
        Assert.Equal(15.00m, CalculadoraSanciones.CalcularMontoDeuda(3, 5.00m));
    }

    [Fact]
    public void ObtenerCupoMaximo_TipoInvalido_LanzaReglaNegocioException()
    {
        Assert.Throws<ReglaNegocioException>(() => CalculadoraSanciones.ObtenerCupoMaximo("Externo"));
    }

    [Fact]
    public void CalcularFechaVencimiento_TipoInvalido_LanzaReglaNegocioException()
    {
        var prestamo = new DateTime(2026, 11, 24, 15, 0, 0);

        Assert.Throws<ReglaNegocioException>(() => RelojPeru.CalcularFechaVencimiento(prestamo, "Virtual"));
    }

    [Fact]
    public void CalcularFechaVencimiento_SalaExactamenteALas21_LanzaReglaNegocioException()
    {
        var prestamo = new DateTime(2026, 11, 24, 21, 0, 0);

        Assert.Throws<ReglaNegocioException>(() => RelojPeru.CalcularFechaVencimiento(prestamo, "Sala"));
    }

    [Fact]
    public void CalcularDiasRetraso_MismoDiaDespuesDeCierre_RetornaMinimoUnDia()
    {
        var vencimiento = new DateTime(2026, 11, 24, 21, 0, 0);
        var devolucion = new DateTime(2026, 11, 24, 21, 0, 1);

        Assert.Equal(1, CalculadoraSanciones.CalcularDiasRetraso(vencimiento, devolucion));
    }

    [Fact]
    public void CalcularDiasSuspension_RetrasoNegativo_EsCero()
    {
        Assert.Equal(0, CalculadoraSanciones.CalcularDiasSuspension(-2));
    }

    [Fact]
    public void CalcularFechaFinSuspension_SinSuspensionPreviaOExpirada_ParteDeDevolucion()
    {
        var devolucion = new DateTime(2026, 11, 25, 16, 0, 0);
        var expirada = new DateTime(2026, 11, 20, 16, 0, 0);

        Assert.Equal(new DateTime(2026, 11, 28, 16, 0, 0),
            CalculadoraSanciones.CalcularFechaFinSuspension(devolucion, null, 3));
        Assert.Equal(new DateTime(2026, 11, 28, 16, 0, 0),
            CalculadoraSanciones.CalcularFechaFinSuspension(devolucion, expirada, 3));
        Assert.Null(CalculadoraSanciones.CalcularFechaFinSuspension(devolucion, null, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CalcularMontoDeuda_DiasNoPositivos_EsCero(int dias)
    {
        Assert.Equal(0m, CalculadoraSanciones.CalcularMontoDeuda(dias, 5.00m));
    }
}
