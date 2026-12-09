using System;
using System.Collections.Generic;

namespace ImpresionMasiva.Nucleo.Impresion;

/// <summary>Tamaño de papel en vertical (ancho menor o igual que alto).</summary>
public sealed class Papel
{
    public const string NombrePersonalizado = "Personalizado";

    public static readonly Papel A4 = new Papel("A4", 210, 297);
    public static readonly Papel Carta = new Papel("Carta", 215.9, 279.4);

    public Papel(string nombre, double anchoMm, double altoMm)
    {
        if (anchoMm <= 0 || altoMm <= 0 || anchoMm > 1000 || altoMm > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(anchoMm), "El papel debe medir entre 1 y 1000 mm por lado.");
        }

        Nombre = nombre;
        AnchoMm = anchoMm;
        AltoMm = altoMm;
    }

    public string Nombre { get; }
    public double AnchoMm { get; }
    public double AltoMm { get; }
    public bool EsPersonalizado => Nombre == NombrePersonalizado;

    public static Papel Personalizado(double anchoMm, double altoMm) => new Papel(NombrePersonalizado, anchoMm, altoMm);

    public override string ToString() => $"{Nombre} {AnchoMm:0.#} × {AltoMm:0.#} mm";
}

/// <summary>Impresora + bandeja + papel + orientación, con su ajuste de calibración.</summary>
public sealed class PerfilImpresion
{
    public string Impresora { get; set; }

    /// <summary>Nulo: la que elija el driver.</summary>
    public OpcionBandeja Bandeja { get; set; }

    public Papel Papel { get; set; } = Papel.A4;
    public bool Horizontal { get; set; }

    /// <summary>Se aplica al mandar a la impresora, como desplazamiento de toda la página. Nunca se guarda en el lote.</summary>
    public double AjusteXMm { get; set; }

    public double AjusteYMm { get; set; }

    public double AnchoPaginaMm => Horizontal ? Papel.AltoMm : Papel.AnchoMm;
    public double AltoPaginaMm => Horizontal ? Papel.AnchoMm : Papel.AltoMm;

    public IEnumerable<string> Describir()
    {
        yield return $"Impresora: {Impresora}";
        yield return $"Bandeja: {Bandeja?.ToString() ?? "la que elija el driver"}";
        yield return $"Papel: {Papel} · {(Horizontal ? "horizontal" : "vertical")}";
        yield return $"Ajuste aplicado: X {AjusteXMm:+0.00;-0.00;0.00} mm · Y {AjusteYMm:+0.00;-0.00;0.00} mm";
        yield return $"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm} · Estación: {Environment.MachineName}";
    }
}
