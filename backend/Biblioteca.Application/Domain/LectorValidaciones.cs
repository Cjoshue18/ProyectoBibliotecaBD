using Biblioteca.Application.Exceptions;

namespace Biblioteca.Application.Domain;

public static class LectorValidaciones
{
    private static readonly HashSet<string> TiposDocValidos = new(StringComparer.Ordinal) { "DNI", "Pasaporte", "CE" };
    private static readonly HashSet<string> CategoriasDocenteValidas = new(StringComparer.Ordinal) { "Temporal", "Principal", "Titular" };

    public static void ValidarDocumento(string tipoDoc, string numeroDoc)
    {
        if (string.IsNullOrWhiteSpace(tipoDoc) || !TiposDocValidos.Contains(tipoDoc))
            throw new ReglaNegocioException($"Tipo de documento inválido: '{tipoDoc}'.");

        if (string.IsNullOrWhiteSpace(numeroDoc))
            throw new ReglaNegocioException("El número de documento es obligatorio.");

        if (numeroDoc.Length > 20)
            throw new ReglaNegocioException("El número de documento no puede superar los 20 caracteres.");

        if (tipoDoc == "DNI" && (numeroDoc.Length != 8 || !numeroDoc.All(char.IsAsciiDigit)))
            throw new ReglaNegocioException("El DNI debe tener exactamente 8 dígitos numéricos.");
    }

    public static void ValidarCorreoInstitucional(string correo)
    {
        const string dominio = "@urp.edu.pe";
        if (string.IsNullOrWhiteSpace(correo)
            || correo.Length > 100
            || correo.Any(char.IsWhiteSpace)
            || correo.Length <= dominio.Length
            || !correo.EndsWith(dominio, StringComparison.OrdinalIgnoreCase))
        {
            throw new ReglaNegocioException("El correo debe pertenecer al dominio @urp.edu.pe.");
        }
    }

    public static void ValidarCodigoAlumno(string codigoAlumno)
    {
        if (string.IsNullOrWhiteSpace(codigoAlumno) || codigoAlumno.Length != 9 || !codigoAlumno.All(char.IsAsciiDigit))
            throw new ReglaNegocioException("El código de alumno debe tener exactamente 9 dígitos numéricos.");
    }

    public static void ValidarCategoriaDocente(string categoria)
    {
        if (string.IsNullOrWhiteSpace(categoria) || !CategoriasDocenteValidas.Contains(categoria))
            throw new ReglaNegocioException($"Categoría docente inválida: '{categoria}'.");
    }

    internal static void ValidarCiclo(byte ciclo)
    {
        if (ciclo < 1 || ciclo > 14)
            throw new ReglaNegocioException("El ciclo del alumno debe estar entre 1 y 14.");
    }

    internal static string ValidarTextoObligatorio(string? valor, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ReglaNegocioException($"El campo '{nombreCampo}' es obligatorio.");

        return valor.Trim();
    }
}
