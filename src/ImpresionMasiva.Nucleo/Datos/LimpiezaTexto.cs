using System.Linq;
using System.Text.RegularExpressions;

namespace ImpresionMasiva.Nucleo.Datos;

public static class LimpiezaTexto
{
    // Incluye el espacio duro (U+00A0), que llega a menudo en datos copiados de una página web.
    private static readonly Regex Espacios = new Regex(@"[ \t ]+", RegexOptions.Compiled);

    /// <summary>
    /// Quita los espacios del principio y del final y los espacios dobles. En los campos de una línea,
    /// el salto de línea dentro de la celda (Alt+Enter) se reemplaza por un espacio.
    /// </summary>
    public static string Limpiar(string texto, bool unaLinea = true)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return string.Empty;
        }

        string resultado = texto.Replace("\r\n", "\n").Replace('\r', '\n');
        if (unaLinea)
        {
            resultado = resultado.Replace('\n', ' ');
        }

        resultado = Espacios.Replace(resultado, " ");
        if (!unaLinea)
        {
            resultado = string.Join("\n", resultado.Split('\n').Select(l => l.Trim()));
        }

        return resultado.Trim();
    }

    public static bool TieneSaltoDeLinea(string texto) =>
        texto != null && (texto.IndexOf('\n') >= 0 || texto.IndexOf('\r') >= 0);
}
