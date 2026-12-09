using System;
using System.Collections.Generic;
using System.Windows.Media;
using ImpresionMasiva.Nucleo.Calibracion;
using ImpresionMasiva.Nucleo.Composicion;

namespace ImpresionMasiva.App.Fase0;

public sealed class ParametrosPruebaTexto
{
    public string Texto { get; set; } = "María José De la Cruz";
    public string Fuente { get; set; } = "Arial";
    public double TamanoPt { get; set; } = 14;
    public double TamanoMinimoPt { get; set; } = 8;
    public double AnchoMaximoMm { get; set; } = 40;
    public IReadOnlyList<string> FuentesXps { get; set; } = Array.Empty<string>();
}

public sealed class MedicionPruebaTexto
{
    public MedicionPruebaTexto(TextoColocado completo, TextoColocado conAncho)
    {
        Completo = completo;
        ConAncho = conAncho;
    }

    /// <summary>Sin ancho máximo: el ancho que hay que comparar con el papel.</summary>
    public TextoColocado Completo { get; }

    /// <summary>Con ancho máximo y reducción de letra.</summary>
    public TextoColocado ConAncho { get; }
}

/// <summary>T2: hoja con el texto medido, marcas en su inicio y su fin calculados, y una línea de 100 mm.</summary>
public static class HojaPruebaTexto
{
    private const double Margen = 30;
    private const double BaseCompleto = 58;
    private const double BaseConAncho = 92;

    public static MedicionPruebaTexto Medir(ParametrosPruebaTexto p) => new MedicionPruebaTexto(
        ComposicionTexto.Colocar(new ElementoTexto { XMm = Margen, YMm = BaseCompleto, Fuente = p.Fuente, TamanoPt = p.TamanoPt }, p.Texto),
        ComposicionTexto.Colocar(new ElementoTexto
        {
            XMm = Margen,
            YMm = BaseConAncho,
            Fuente = p.Fuente,
            TamanoPt = p.TamanoPt,
            TamanoMinimoPt = p.TamanoMinimoPt,
            AnchoMaximoMm = p.AnchoMaximoMm,
        }, p.Texto));

    public static DrawingVisual Crear(ParametrosPruebaTexto p, double anchoHojaMm, double altoHojaMm, string impresora)
    {
        var m = Medir(p);
        var visual = new DrawingVisual();
        using (var contexto = visual.RenderOpen())
        {
            var d = new DibujoMm(contexto);
            d.Texto("Prueba T2 · pantalla frente a papel", Margen, 20, 12, negrita: true);
            d.Texto($"{impresora} · {DateTime.Now:yyyy-MM-dd HH:mm} · {Environment.MachineName} · texto en modo Ideal", Margen, 26, 8);

            d.Texto($"1. Sin ancho máximo, {p.Fuente} {p.TamanoPt:0.#} pt. Ancho calculado: {m.Completo.AnchoMm:0.00} mm.", Margen, 40, 9);
            d.Texto("Las marcas de abajo están en el inicio y el fin calculados. Comparar con el texto impreso.", Margen, 45, 8);
            d.Texto(m.Completo);
            Marcas(d, m.Completo.IzquierdaMm, m.Completo.IzquierdaMm + m.Completo.AnchoMm, BaseCompleto);

            string reduccion = m.ConAncho.Entra
                ? $"se usa {m.ConAncho.TamanoPt:0.#} pt, ancho {m.ConAncho.AnchoMm:0.00} mm."
                : $"no entra ni a {m.ConAncho.TamanoPt:0.#} pt: la fila quedaría pendiente.";
            d.Texto($"2. Ancho máximo {p.AnchoMaximoMm:0.#} mm, mínimo {p.TamanoMinimoPt:0.#} pt: {reduccion}", Margen, 74, 9);
            d.Texto("Las marcas de abajo limitan el ancho máximo.", Margen, 79, 8);
            d.Texto(m.ConAncho);
            Marcas(d, Margen, Margen + p.AnchoMaximoMm, BaseConAncho);

            d.Texto("3. Línea de 100 mm: debe medir 100 ± 0,5 mm.", Margen, 110, 9);
            double inicio = (anchoHojaMm - DisenoCalibracion.LongitudLineaMm) / 2;
            double fin = inicio + DisenoCalibracion.LongitudLineaMm;
            d.Linea(inicio, 120, fin, 120);
            d.Linea(inicio, 117, inicio, 123);
            d.Linea(fin, 117, fin, 123);

            d.Texto("4. Fuentes para el XPS: al guardarlo se comprueba que queden incrustadas.", Margen, 138, 9);
            double y = 148;
            foreach (var fuente in p.FuentesXps)
            {
                if (y > altoHojaMm - 15)
                {
                    break;
                }

                if (MedidorTexto.FuenteInstalada(fuente))
                {
                    d.Texto($"{fuente}: {p.Texto} · Áá Éé Ññ Üü 0123456789", Margen, y, 12, fuente: fuente);
                }
                else
                {
                    d.Texto($"{fuente}: no está instalada en esta estación", Margen, y, 10);
                }

                y += 9;
            }
        }

        return visual;
    }

    private static void Marcas(DibujoMm d, double inicioMm, double finMm, double lineaBaseMm)
    {
        d.Linea(inicioMm, lineaBaseMm + 2, inicioMm, lineaBaseMm + 6, 0.1);
        d.Linea(finMm, lineaBaseMm + 2, finMm, lineaBaseMm + 6, 0.1);
    }
}
