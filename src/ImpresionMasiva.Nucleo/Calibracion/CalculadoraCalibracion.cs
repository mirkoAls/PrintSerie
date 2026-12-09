using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpresionMasiva.Nucleo.Calibracion;

public sealed class EntradaCalibracion
{
    public PuntoMm DisenoCruz1 { get; set; }
    public PuntoMm DisenoCruz2 { get; set; }
    public double LongitudLineaDisenoMm { get; set; } = DisenoCalibracion.LongitudLineaMm;

    /// <summary>Ajuste del perfil con el que se imprimieron las hojas medidas.</summary>
    public double AjusteAplicadoXMm { get; set; }

    public double AjusteAplicadoYMm { get; set; }

    /// <summary>Una medida por hoja, desde el borde izquierdo (X) y el superior (Y) hasta el centro de la cruz 1.</summary>
    public IList<PuntoMm> MedidasCruz1 { get; } = new List<PuntoMm>();

    public PuntoMm? MedidaCruz2 { get; set; }
    public double? MedidaLineaMm { get; set; }
    public double ToleranciaNecesariaMm { get; set; } = 1.0;
    public double ToleranciaLineaMm { get; set; } = 0.5;
}

public sealed class ResultadoCalibracion
{
    /// <summary>Ajuste que hay que guardar en el perfil para que la cruz 1 caiga en su posición de diseño.</summary>
    public double AjusteXMm { get; set; }

    public double AjusteYMm { get; set; }

    /// <summary>Cuánto corre el driver la salida cuando no hay ajuste: lo que mide T4 en "Origen".</summary>
    public double CorrimientoXMm { get; set; }

    public double CorrimientoYMm { get; set; }
    public int CantidadMedidas { get; set; }
    public double PromedioXMm { get; set; }
    public double PromedioYMm { get; set; }

    /// <summary>Máximo menos mínimo de las medidas.</summary>
    public double VariacionXMm { get; set; }

    public double VariacionYMm { get; set; }

    /// <summary>Desvío estándar muestral; 0 con una sola medida.</summary>
    public double DesvioXMm { get; set; }

    public double DesvioYMm { get; set; }

    /// <summary>Diferencia entre el ajuste que da la cruz 2 y el que da la cruz 1.</summary>
    public double? DiferenciaCruz2XMm { get; set; }

    public double? DiferenciaCruz2YMm { get; set; }
    public double? ErrorLineaMm { get; set; }

    /// <summary>Escala o arrastre: no se corrige con el ajuste.</summary>
    public bool ProblemaEscala { get; set; }

    public List<string> Avisos { get; } = new List<string>();
}

public static class CalculadoraCalibracion
{
    public static ResultadoCalibracion Calcular(EntradaCalibracion entrada)
    {
        if (entrada.MedidasCruz1.Count == 0)
        {
            throw new ArgumentException("Hace falta al menos una medida de la cruz 1.");
        }

        var xs = entrada.MedidasCruz1.Select(m => m.X).ToList();
        var ys = entrada.MedidasCruz1.Select(m => m.Y).ToList();
        double promedioX = xs.Average();
        double promedioY = ys.Average();

        // medida = diseño + corrimiento del driver + ajuste aplicado
        double corrimientoX = promedioX - entrada.DisenoCruz1.X - entrada.AjusteAplicadoXMm;
        double corrimientoY = promedioY - entrada.DisenoCruz1.Y - entrada.AjusteAplicadoYMm;

        var resultado = new ResultadoCalibracion
        {
            AjusteXMm = -corrimientoX,
            AjusteYMm = -corrimientoY,
            CorrimientoXMm = corrimientoX,
            CorrimientoYMm = corrimientoY,
            CantidadMedidas = xs.Count,
            PromedioXMm = promedioX,
            PromedioYMm = promedioY,
            VariacionXMm = xs.Max() - xs.Min(),
            VariacionYMm = ys.Max() - ys.Min(),
            DesvioXMm = Desvio(xs),
            DesvioYMm = Desvio(ys),
        };

        if (entrada.MedidaCruz2 is PuntoMm cruz2)
        {
            double ajuste2X = entrada.AjusteAplicadoXMm + entrada.DisenoCruz2.X - cruz2.X;
            double ajuste2Y = entrada.AjusteAplicadoYMm + entrada.DisenoCruz2.Y - cruz2.Y;
            resultado.DiferenciaCruz2XMm = ajuste2X - resultado.AjusteXMm;
            resultado.DiferenciaCruz2YMm = ajuste2Y - resultado.AjusteYMm;

            if (Math.Abs(resultado.DiferenciaCruz2XMm.Value) > entrada.ToleranciaNecesariaMm
                || Math.Abs(resultado.DiferenciaCruz2YMm.Value) > entrada.ToleranciaNecesariaMm)
            {
                resultado.ProblemaEscala = true;
                resultado.Avisos.Add(
                    $"La cruz 2 pide un ajuste distinto del de la cruz 1 (X {resultado.DiferenciaCruz2XMm:+0.00;-0.00} mm, " +
                    $"Y {resultado.DiferenciaCruz2YMm:+0.00;-0.00} mm), más que la tolerancia necesaria de ±{entrada.ToleranciaNecesariaMm:0.0#} mm. " +
                    "Es un problema de escala o de arrastre del papel y el ajuste no lo corrige.");
            }
        }

        if (entrada.MedidaLineaMm is double linea)
        {
            resultado.ErrorLineaMm = linea - entrada.LongitudLineaDisenoMm;
            if (Math.Abs(resultado.ErrorLineaMm.Value) > entrada.ToleranciaLineaMm)
            {
                resultado.ProblemaEscala = true;
                resultado.Avisos.Add(
                    $"La línea de {entrada.LongitudLineaDisenoMm:0} mm mide {linea:0.0#} mm: el driver está escalando la salida. " +
                    "Hay que corregirlo en la configuración del driver (por ejemplo, desactivar «Ajustar a la página»); el ajuste no lo corrige.");
            }
        }

        return resultado;
    }

    private static double Desvio(IReadOnlyCollection<double> valores)
    {
        if (valores.Count < 2)
        {
            return 0;
        }

        double promedio = valores.Average();
        return Math.Sqrt(valores.Sum(v => (v - promedio) * (v - promedio)) / (valores.Count - 1));
    }
}

public static class PresupuestoTolerancia
{
    /// <summary>
    /// Las fuentes de error son independientes: se combinan con la raíz cuadrada de la suma de sus
    /// cuadrados. Cuatro fuentes de ±0,5 mm dan ±1 mm, no ±2 mm.
    /// </summary>
    public static double Combinar(IEnumerable<double> fuentesMm) => Math.Sqrt(fuentesMm.Sum(f => f * f));
}
