using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ImpresionMasiva.Nucleo.Impresion;

/// <summary>
/// Crea cada página cuando se la pide y no la guarda, para no tener cientos de páginas en memoria.
/// El ajuste de calibración se aplica como desplazamiento de toda la página.
/// </summary>
public sealed class PaginadorHojas : DocumentPaginator
{
    private readonly Func<int, Visual> crearPagina;
    private readonly int cantidad;
    private readonly double desplazamientoX;
    private readonly double desplazamientoY;

    public PaginadorHojas(Size tamanoPaginaDip, int cantidad, Func<int, Visual> crearPagina, double ajusteXMm = 0, double ajusteYMm = 0)
    {
        if (cantidad < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "Hace falta al menos una página.");
        }

        PageSize = tamanoPaginaDip;
        this.cantidad = cantidad;
        this.crearPagina = crearPagina;
        desplazamientoX = Unidades.MmADip(ajusteXMm);
        desplazamientoY = Unidades.MmADip(ajusteYMm);
    }

    public override bool IsPageCountValid => true;
    public override int PageCount => cantidad;
    public override Size PageSize { get; set; }
    public override IDocumentPaginatorSource Source => null;

    public override DocumentPage GetPage(int pageNumber)
    {
        if (pageNumber < 0 || pageNumber >= cantidad)
        {
            return DocumentPage.Missing;
        }

        Visual pagina = crearPagina(pageNumber);
        if (desplazamientoX != 0 || desplazamientoY != 0)
        {
            var contenedor = new ContainerVisual { Transform = new TranslateTransform(desplazamientoX, desplazamientoY) };
            contenedor.Children.Add(pagina);
            pagina = contenedor;
        }

        var marco = new Rect(PageSize);
        return new DocumentPage(pagina, PageSize, marco, marco);
    }
}
