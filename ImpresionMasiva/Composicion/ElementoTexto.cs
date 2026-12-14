namespace ImpresionMasiva.Composicion;

public enum Anclaje
{
    Izquierda,
    Centro,
    Derecha,
}

/// <summary>
/// Texto colocado en la hoja. X es el punto de anclaje e Y es la línea base, en mm desde la
/// esquina superior izquierda del papel. Al reducir la letra, el texto sigue apoyado en la misma línea.
/// </summary>
public sealed class ElementoTexto
{
    internal ElementoTexto Copiar() => (ElementoTexto)MemberwiseClone();
    public double XMm { get; set; }
    public double YMm { get; set; }
    public Anclaje Anclaje { get; set; }
    public string Fuente { get; set; } = "Arial";
    public bool Negrita { get; set; }
    public bool Cursiva { get; set; }
    public bool Subrayado { get; set; }
    public string ColorHex { get; set; } = "#000000";
    public double TamanoPt { get; set; } = 12;

    /// <summary>0 = no se reduce.</summary>
    public double TamanoMinimoPt { get; set; }

    public double? AnchoMaximoMm { get; set; }
}

public sealed class TextoColocado
{
    public TextoColocado(string texto, string fuente, bool negrita, double tamanoPt, double izquierdaMm,
        double lineaBaseMm, double anchoMm, RectMm caja, bool entra, bool reducido)
    {
        Texto = texto;
        Fuente = fuente;
        Negrita = negrita;
        TamanoPt = tamanoPt;
        IzquierdaMm = izquierdaMm;
        LineaBaseMm = lineaBaseMm;
        AnchoMm = anchoMm;
        Caja = caja;
        Entra = entra;
        Reducido = reducido;
    }

    public string Texto { get; }
    public string Fuente { get; }
    public bool Negrita { get; }
    public bool Cursiva { get; internal set; }
    public bool Subrayado { get; internal set; }
    public string ColorHex { get; internal set; } = "#000000";

    /// <summary>Tamaño usado, después de la reducción si hizo falta.</summary>
    public double TamanoPt { get; }

    public double IzquierdaMm { get; }
    public double LineaBaseMm { get; }
    public double AnchoMm { get; }

    /// <summary>Caja de la línea completa (ascendentes y descendentes), para comprobar el área imprimible.</summary>
    public RectMm Caja { get; }

    /// <summary>Falso si no entra en el ancho máximo ni con el tamaño mínimo: la fila queda pendiente.</summary>
    public bool Entra { get; }

    public bool Reducido { get; }
}
