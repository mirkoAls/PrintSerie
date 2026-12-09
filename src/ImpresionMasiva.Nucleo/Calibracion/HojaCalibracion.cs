using System.Collections.Generic;
using System.Windows.Media;
using ImpresionMasiva.Nucleo.Composicion;

namespace ImpresionMasiva.Nucleo.Calibracion;

/// <summary>Posiciones de diseño de la hoja de calibración, en mm desde el borde físico.</summary>
public sealed class DisenoCalibracion
{
    public const double DistanciaCruzMm = 30;
    public const double LongitudLineaMm = 100;

    public DisenoCalibracion(double anchoHojaMm, double altoHojaMm)
    {
        AnchoHojaMm = anchoHojaMm;
        AltoHojaMm = altoHojaMm;
    }

    public double AnchoHojaMm { get; }
    public double AltoHojaMm { get; }
    public PuntoMm Cruz1 => new PuntoMm(DistanciaCruzMm, DistanciaCruzMm);
    public PuntoMm Cruz2 => new PuntoMm(AnchoHojaMm - DistanciaCruzMm, AltoHojaMm - DistanciaCruzMm);
    public PuntoMm InicioLinea => new PuntoMm((AnchoHojaMm - LongitudLineaMm) / 2, AltoHojaMm / 2);
}

public static class HojaCalibracion
{
    private static readonly string[] Instrucciones =
    {
        "Medir con regla, en mm, del borde del papel al centro de la cruz 1:",
        "X desde el borde izquierdo e Y desde el borde superior, en todas las hojas.",
        "En una de las hojas, medir también la cruz 2 y el largo de la línea de 100 mm.",
        "Las reglas impresas marcan la distancia de diseño desde el borde del papel.",
    };

    public static DrawingVisual Crear(DisenoCalibracion diseno, int hoja, int totalHojas, IEnumerable<string> datosPerfil)
    {
        var visual = new DrawingVisual();
        using (var contexto = visual.RenderOpen())
        {
            var d = new DibujoMm(contexto);
            DibujarReglas(d, diseno.AnchoHojaMm, diseno.AltoHojaMm);

            var c1 = diseno.Cruz1;
            d.Cruz(c1.X, c1.Y);
            d.Texto($"Cruz 1 · X {c1.X:0} · Y {c1.Y:0} mm", c1.X + 1.5, c1.Y - 1.5, 6);

            var c2 = diseno.Cruz2;
            d.Cruz(c2.X, c2.Y);
            d.Texto($"Cruz 2 · X {c2.X:0.#} · Y {c2.Y:0.#} mm", c2.X - 1.5, c2.Y - 1.5, 6, Anclaje.Derecha);

            var l = diseno.InicioLinea;
            double fin = l.X + DisenoCalibracion.LongitudLineaMm;
            d.Linea(l.X, l.Y, fin, l.Y);
            d.Linea(l.X, l.Y - 3, l.X, l.Y + 3);
            d.Linea(fin, l.Y - 3, fin, l.Y + 3);
            d.Texto("Línea de 100 mm", (l.X + fin) / 2, l.Y - 2, 8, Anclaje.Centro);

            double x = 48;
            double y = 32;
            d.Texto($"Hoja de calibración · hoja {hoja} de {totalHojas}", x, y, 11, negrita: true);
            y += 6;
            foreach (var linea in datosPerfil)
            {
                d.Texto(linea, x, y, 8);
                y += 4.2;
            }

            y += 2;
            foreach (var linea in Instrucciones)
            {
                d.Texto(linea, x, y, 8);
                y += 4.2;
            }
        }

        return visual;
    }

    private static void DibujarReglas(DibujoMm d, double ancho, double alto)
    {
        const double reglaSuperior = 12;
        d.Linea(10, reglaSuperior, ancho - 10, reglaSuperior, 0.1);
        for (int mm = 10; mm <= ancho - 10; mm++)
        {
            d.Linea(mm, reglaSuperior, mm, reglaSuperior - LargoMarca(mm), 0.1);
            if (mm % 10 == 0)
            {
                d.Texto(mm.ToString(), mm, reglaSuperior + 3.5, 6, Anclaje.Centro);
            }
        }

        const double reglaIzquierda = 12;
        d.Linea(reglaIzquierda, 20, reglaIzquierda, alto - 10, 0.1);
        for (int mm = 20; mm <= alto - 10; mm++)
        {
            d.Linea(reglaIzquierda, mm, reglaIzquierda - LargoMarca(mm), mm, 0.1);
            if (mm % 10 == 0)
            {
                d.Texto(mm.ToString(), reglaIzquierda + 1.5, mm + 0.8, 6);
            }
        }
    }

    private static double LargoMarca(int mm) => mm % 10 == 0 ? 4 : mm % 5 == 0 ? 3 : 1.5;
}
