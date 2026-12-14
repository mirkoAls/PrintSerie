using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ImpresionMasiva.Composicion;

public static class MedidorTexto
{
    public static Typeface CrearTypeface(string fuente, bool negrita, bool cursiva = false) =>
        new Typeface(new FontFamily(fuente), cursiva ? FontStyles.Italic : FontStyles.Normal, negrita ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);

    /// <summary>
    /// Siempre en modo Ideal: el modo Display ajusta los anchos a los píxeles de la pantalla
    /// y el texto mediría distinto que en el papel.
    /// </summary>
    public static FormattedText Formatear(string texto, string fuente, double tamanoPt, bool negrita = false, bool cursiva = false) =>
        new FormattedText(texto ?? string.Empty, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            CrearTypeface(fuente, negrita, cursiva), Unidades.PuntosADip(tamanoPt), Brushes.Black, null,
            TextFormattingMode.Ideal, 1.0);

    public static double AnchoMm(string texto, string fuente, double tamanoPt, bool negrita = false) =>
        Unidades.DipAMm(Formatear(texto, fuente, tamanoPt, negrita).Width);

    /// <summary>WPF reemplaza en silencio una fuente que falta; esto detecta ese caso.</summary>
    public static bool FuenteInstalada(string fuente, bool negrita = false) =>
        !string.IsNullOrWhiteSpace(fuente) && CrearTypeface(fuente, negrita).TryGetGlyphTypeface(out _);

    public static string DerechosDeIncrustacion(string fuente)
    {
        if (string.IsNullOrWhiteSpace(fuente) || !CrearTypeface(fuente, false).TryGetGlyphTypeface(out var glifos))
        {
            return "no está instalada";
        }

        string derechos = glifos.EmbeddingRights.ToString();
        string texto;
        if (derechos.StartsWith("RestrictedLicense"))
        {
            texto = "su licencia no permite incrustarla";
        }
        else if (derechos.StartsWith("PreviewAndPrint"))
        {
            texto = "se puede incrustar para ver e imprimir";
        }
        else if (derechos.StartsWith("Editable"))
        {
            texto = "se puede incrustar (editable)";
        }
        else
        {
            texto = "se puede incrustar";
        }

        if (derechos.Contains("BitmapsOnly"))
        {
            texto += ", solo como imagen";
        }

        return $"{texto} ({derechos})";
    }
}
