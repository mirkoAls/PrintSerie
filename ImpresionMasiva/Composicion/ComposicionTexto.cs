using System;

namespace ImpresionMasiva.Composicion;

public static class ComposicionTexto
{
    public const double PasoReduccionPt = 0.5;
    private const double Tolerancia = 0.001;

    public static TextoColocado Colocar(ElementoTexto elemento, string texto)
    {
        texto ??= string.Empty;
        double tamano = elemento.TamanoPt;
        double minimo = elemento.TamanoMinimoPt > 0 ? Math.Min(elemento.TamanoMinimoPt, tamano) : tamano;
        var formato = MedidorTexto.Formatear(texto, elemento.Fuente, tamano, elemento.Negrita, elemento.Cursiva);
        bool reducido = false;

        if (elemento.AnchoMaximoMm is double maximo)
        {
            while (Unidades.DipAMm(formato.Width) > maximo + Tolerancia && tamano - PasoReduccionPt >= minimo - Tolerancia)
            {
                tamano = Math.Round(tamano - PasoReduccionPt, 3);
                formato = MedidorTexto.Formatear(texto, elemento.Fuente, tamano, elemento.Negrita, elemento.Cursiva);
                reducido = true;
            }
        }

        double ancho = Unidades.DipAMm(formato.Width);
        bool entra = elemento.AnchoMaximoMm is not double limite || ancho <= limite + Tolerancia;
        double izquierda = elemento.Anclaje switch
        {
            Anclaje.Centro => elemento.XMm - ancho / 2,
            Anclaje.Derecha => elemento.XMm - ancho,
            _ => elemento.XMm,
        };

        double baseDesdeArriba = Unidades.DipAMm(formato.Baseline);
        var caja = new RectMm(izquierda, elemento.YMm - baseDesdeArriba, ancho, Unidades.DipAMm(formato.Height));
        return new TextoColocado(texto, elemento.Fuente, elemento.Negrita, tamano, izquierda, elemento.YMm, ancho, caja, entra, reducido)
        {
            Cursiva = elemento.Cursiva,
            Subrayado = elemento.Subrayado,
            ColorHex = elemento.ColorHex
        };
    }
}
