using Biblioteca.Application.Domain;
using Biblioteca.Application.Exceptions;

namespace Biblioteca.Tests;

public class LectorValidacionesTests
{
    [Fact]
    public void ValidarDocumento_DniDe8Digitos_EsValido()
    {
        LectorValidaciones.ValidarDocumento("DNI", "71234561");
    }

    [Theory]
    [InlineData("DNI", "1234567")]
    [InlineData("DNI", "123456789")]
    [InlineData("DNI", "7123456A")]
    [InlineData("Carnet", "12345678")]
    public void ValidarDocumento_Invalido_LanzaReglaNegocioException(string tipoDoc, string numeroDoc)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarDocumento(tipoDoc, numeroDoc));
    }

    [Theory]
    [InlineData("202210101")]
    [InlineData("000123456")]
    public void ValidarCodigoAlumno_9Digitos_EsValido(string codigo)
    {
        LectorValidaciones.ValidarCodigoAlumno(codigo);
    }

    [Theory]
    [InlineData("20221010")]
    [InlineData("20221010A")]
    public void ValidarCodigoAlumno_Invalido_LanzaReglaNegocioException(string codigo)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarCodigoAlumno(codigo));
    }

    [Fact]
    public void ValidarCorreoInstitucional_DominioIncorrecto_LanzaReglaNegocioException()
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarCorreoInstitucional("juan@gmail.com"));
    }

    [Theory]
    [InlineData("Pasaporte", "PA123456")]
    [InlineData("CE", "001234567")]
    public void ValidarDocumento_PasaporteOCeValido_NoLanzaExcepcion(string tipoDoc, string numeroDoc)
    {
        LectorValidaciones.ValidarDocumento(tipoDoc, numeroDoc);
    }

    [Theory]
    [InlineData("DNI", "")]
    [InlineData("Pasaporte", "   ")]
    [InlineData("CE", "123456789012345678901")]
    public void ValidarDocumento_VacioOExcedeLongitud_LanzaReglaNegocioException(string tipoDoc, string numeroDoc)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarDocumento(tipoDoc, numeroDoc));
    }

    [Theory]
    [InlineData("202210101@urp.edu.pe")]
    [InlineData("Elena.Campos@URP.EDU.PE")]
    public void ValidarCorreoInstitucional_Valido_NoLanzaExcepcion(string correo)
    {
        LectorValidaciones.ValidarCorreoInstitucional(correo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("@urp.edu.pe")]
    [InlineData("juan perez@urp.edu.pe")]
    public void ValidarCorreoInstitucional_FormatoInvalido_LanzaReglaNegocioException(string correo)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarCorreoInstitucional(correo));
    }

    [Theory]
    [InlineData("Temporal")]
    [InlineData("Principal")]
    [InlineData("Titular")]
    public void ValidarCategoriaDocente_Valida_NoLanzaExcepcion(string categoria)
    {
        LectorValidaciones.ValidarCategoriaDocente(categoria);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Invitado")]
    public void ValidarCategoriaDocente_Invalida_LanzaReglaNegocioException(string categoria)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarCategoriaDocente(categoria));
    }

    [Theory]
    [InlineData((byte)1)]
    [InlineData((byte)14)]
    public void ValidarCiclo_EnRango_NoLanzaExcepcion(byte ciclo)
    {
        LectorValidaciones.ValidarCiclo(ciclo);
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)15)]
    public void ValidarCiclo_FueraDeRango_LanzaReglaNegocioException(byte ciclo)
    {
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarCiclo(ciclo));
    }

    [Fact]
    public void ValidarTextoObligatorio_RecortaEspaciosYRechazaVacios()
    {
        Assert.Equal("Ingeniería", LectorValidaciones.ValidarTextoObligatorio("  Ingeniería  ", "Nombre"));
        Assert.Throws<ReglaNegocioException>(() => LectorValidaciones.ValidarTextoObligatorio("   ", "Nombre"));
    }
}
