namespace ImpresionMasiva.Nucleo;

/// <summary>WPF trabaja en unidades independientes del dispositivo (DIP): 96 por pulgada.</summary>
public static class Unidades
{
    public const double DipPorMm = 96.0 / 25.4;
    public const double DipPorPunto = 96.0 / 72.0;

    public static double MmADip(double mm) => mm * DipPorMm;

    public static double DipAMm(double dip) => dip / DipPorMm;

    public static double PuntosADip(double puntos) => puntos * DipPorPunto;
}

public readonly struct PuntoMm
{
    public PuntoMm(double x, double y)
    {
        X = x;
        Y = y;
    }

    public double X { get; }
    public double Y { get; }
}

public readonly struct RectMm
{
    public RectMm(double izquierda, double arriba, double ancho, double alto)
    {
        Izquierda = izquierda;
        Arriba = arriba;
        Ancho = ancho;
        Alto = alto;
    }

    public double Izquierda { get; }
    public double Arriba { get; }
    public double Ancho { get; }
    public double Alto { get; }
    public double Derecha => Izquierda + Ancho;
    public double Abajo => Arriba + Alto;
}
