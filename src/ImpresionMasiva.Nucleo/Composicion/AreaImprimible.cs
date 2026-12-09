namespace ImpresionMasiva.Nucleo.Composicion;

/// <summary>Zona que puede imprimir un perfil, medida sobre la hoja física.</summary>
public sealed class AreaImprimible
{
    private const double Tolerancia = 0.01;

    public AreaImprimible(RectMm zona) => Zona = zona;

    public RectMm Zona { get; }

    /// <summary>Los valores de PageImageableArea vienen en DIP.</summary>
    public static AreaImprimible DesdeDip(double origenX, double origenY, double ancho, double alto) =>
        new AreaImprimible(new RectMm(Unidades.DipAMm(origenX), Unidades.DipAMm(origenY), Unidades.DipAMm(ancho), Unidades.DipAMm(alto)));

    /// <summary>
    /// Recibe la posición de diseño, sin sumar el ajuste de calibración: el ajuste también corrige
    /// el 0,0 del driver, y sumarlo mezclaría dos sistemas de coordenadas.
    /// </summary>
    public bool Contiene(RectMm diseno) =>
        diseno.Izquierda >= Zona.Izquierda - Tolerancia
        && diseno.Arriba >= Zona.Arriba - Tolerancia
        && diseno.Derecha <= Zona.Derecha + Tolerancia
        && diseno.Abajo <= Zona.Abajo + Tolerancia;

    public string DescribirMargenes(double anchoHojaMm, double altoHojaMm) =>
        $"izquierdo {Zona.Izquierda:0.0} · superior {Zona.Arriba:0.0} · derecho {anchoHojaMm - Zona.Derecha:0.0} · inferior {altoHojaMm - Zona.Abajo:0.0} mm";
}
