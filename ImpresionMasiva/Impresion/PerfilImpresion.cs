using System;
using System.Collections.Generic;

namespace ImpresionMasiva.Impresion;

/// <summary>Tamaño de papel en vertical (ancho menor o igual que alto).</summary>
public sealed class Papel
{
    public const string NombrePersonalizado = "Personalizado";

    public static readonly Papel A4 = new Papel("A4", 210, 297);
    public static readonly Papel Carta = new Papel("Carta", 215.9, 279.4);

    // Los tres primeros índices conservan la compatibilidad con los trabajos guardados.
    public static IReadOnlyList<Papel> Formatos { get; } = Array.AsReadOnly(new[]
    {
        A4, Carta, Personalizado(210, 297),
        new Papel("A3", 297, 420), new Papel("A5", 148, 210), new Papel("A6", 105, 148),
        new Papel("A2", 420, 594), new Papel("A1", 594, 841),
        new Papel("B4 ISO", 250, 353), new Papel("B5 ISO", 176, 250),
        new Papel("Oficio", 216, 330), new Papel("Legal", 215.9, 355.6),
        new Papel("Media carta", 139.7, 215.9), new Papel("Tabloide", 279.4, 431.8),
        new Papel("Ejecutivo", 184.15, 266.7), new Papel("Foto 10 × 15 cm", 100, 150),
        new Papel("Foto 13 × 18 cm", 130, 180), new Papel("Foto 20 × 25 cm", 200, 250)
    });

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
        yield return $"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm} · Equipo: {Environment.MachineName}";
    }
}
