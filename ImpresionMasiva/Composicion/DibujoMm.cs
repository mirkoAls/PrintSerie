using System.Windows;
using System.Windows.Media;

namespace ImpresionMasiva.Composicion;

/// <summary>Dibuja sobre un DrawingContext con coordenadas en mm desde la esquina superior izquierda del papel.</summary>
public sealed class DibujoMm
{
    private readonly DrawingContext contexto;

    public DibujoMm(DrawingContext contexto) => this.contexto = contexto;

    public void Linea(double x1, double y1, double x2, double y2, double grosorMm = 0.2) =>
        contexto.DrawLine(Lapiz(grosorMm), Punto(x1, y1), Punto(x2, y2));

    public void Cruz(double x, double y, double brazoMm = 10, double grosorMm = 0.15)
    {
        Linea(x - brazoMm, y, x + brazoMm, y, grosorMm);
        Linea(x, y - brazoMm, x, y + brazoMm, grosorMm);
    }

    public void Rectangulo(RectMm rect, double grosorMm = 0.2, Brush relleno = null) =>
        contexto.DrawRectangle(relleno, grosorMm > 0 ? Lapiz(grosorMm) : null,
            new Rect(Dip(rect.Izquierda), Dip(rect.Arriba), Dip(rect.Ancho), Dip(rect.Alto)));

    public TextoColocado Texto(string texto, double xMm, double lineaBaseMm, double tamanoPt = 9,
        Anclaje anclaje = Anclaje.Izquierda, string fuente = "Arial", bool negrita = false)
    {
        var colocado = ComposicionTexto.Colocar(new ElementoTexto
        {
            XMm = xMm,
            YMm = lineaBaseMm,
            Anclaje = anclaje,
            Fuente = fuente,
            Negrita = negrita,
            TamanoPt = tamanoPt,
        }, texto);
        Texto(colocado);
        return colocado;
    }

    public void Texto(TextoColocado colocado)
    {
        var formato = MedidorTexto.Formatear(colocado.Texto, colocado.Fuente, colocado.TamanoPt, colocado.Negrita, colocado.Cursiva);
        if (colocado.Subrayado) formato.SetTextDecorations(System.Windows.TextDecorations.Underline);
        if (colocado.ColorHex != "#000000")
            formato.SetForegroundBrush(new SolidColorBrush((Color)ColorConverter.ConvertFromString(colocado.ColorHex)));
        contexto.DrawText(formato, new Point(Dip(colocado.IzquierdaMm), Dip(colocado.LineaBaseMm) - formato.Baseline));
    }

    private static Pen Lapiz(double grosorMm)
    {
        var lapiz = new Pen(Brushes.Black, Dip(grosorMm));
        lapiz.Freeze();
        return lapiz;
    }

    private static Point Punto(double xMm, double yMm) => new Point(Dip(xMm), Dip(yMm));

    private static double Dip(double mm) => Unidades.MmADip(mm);
}
