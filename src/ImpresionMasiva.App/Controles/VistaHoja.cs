using System.Windows;
using System.Windows.Media;
using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Composicion;

namespace ImpresionMasiva.App.Controles;

/// <summary>
/// Muestra una página compuesta sobre una hoja blanca. Con zoom 100 % el tamaño en el monitor es aproximado:
/// Windows supone 96 DIP por pulgada según su escala, no mide el monitor. Las medidas valen sobre el papel.
/// </summary>
public sealed class VistaHoja : FrameworkElement
{
    private static readonly Brush SombraFuera = Congelar(new SolidColorBrush(Color.FromArgb(70, 120, 120, 120)));
    private static readonly Pen BordeHoja = Congelar(new Pen(Brushes.Gray, 1));

    private Visual contenido;
    private Size tamano = new Size(Unidades.MmADip(210), Unidades.MmADip(297));
    private AreaImprimible area;

    public VistaHoja()
    {
        // El lienzo de la hoja siempre en Ideal: en Display los anchos se ajustan a los píxeles y no coinciden con el papel.
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
    }

    protected override int VisualChildrenCount => contenido == null ? 0 : 1;

    public void Mostrar(Visual pagina, double anchoMm, double altoMm, AreaImprimible areaImprimible)
    {
        if (contenido != null)
        {
            RemoveVisualChild(contenido);
        }

        contenido = pagina;
        tamano = new Size(Unidades.MmADip(anchoMm), Unidades.MmADip(altoMm));
        area = areaImprimible;
        if (contenido != null)
        {
            AddVisualChild(contenido);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override Visual GetVisualChild(int index) => contenido;

    protected override Size MeasureOverride(Size disponible) => tamano;

    protected override Size ArrangeOverride(Size final) => tamano;

    protected override void OnRender(DrawingContext dibujo)
    {
        var hoja = new Rect(tamano);
        dibujo.DrawRectangle(Brushes.White, null, hoja);
        if (area != null)
        {
            var zona = new Rect(
                Unidades.MmADip(area.Zona.Izquierda), Unidades.MmADip(area.Zona.Arriba),
                Unidades.MmADip(area.Zona.Ancho), Unidades.MmADip(area.Zona.Alto));
            var fuera = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(hoja), new RectangleGeometry(zona));
            dibujo.DrawGeometry(SombraFuera, null, fuera);
        }

        dibujo.DrawRectangle(null, BordeHoja, hoja);
    }

    private static T Congelar<T>(T objeto)
        where T : Freezable
    {
        objeto.Freeze();
        return objeto;
    }
}
