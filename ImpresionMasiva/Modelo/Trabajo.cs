using System;
using System.Windows.Media.Imaging;
using ImpresionMasiva.Datos;
using ImpresionMasiva.Impresion;

namespace ImpresionMasiva.Modelo;

/// <summary>Lo que la persona va eligiendo en los pasos: la lista, el diseño y cómo se imprime.</summary>
public sealed class Trabajo
{
    public LecturaExcel Lista { get; private set; }
    public string ArchivoFondo { get; private set; }
    public BitmapSource Fondo { get; private set; }
    public Papel Papel { get; private set; } = Papel.A4;
    public bool Horizontal { get; private set; }

    /// <summary>Falso: solo los datos, sobre hojas ya impresas. Verdadero: el diseño y los datos, en hoja en blanco.</summary>
    public bool ImprimirFondo { get; private set; }

    public bool TieneLista => Lista != null && Lista.Filas.Count > 0;
    public double AnchoMm => Horizontal ? Papel.AltoMm : Papel.AnchoMm;
    public double AltoMm => Horizontal ? Papel.AnchoMm : Papel.AltoMm;

    public event EventHandler Cambio;

    public void UsarLista(LecturaExcel lista)
    {
        Lista = lista;
        Avisar();
    }

    public void UsarFondo(string archivo, BitmapSource fondo)
    {
        ArchivoFondo = archivo;
        Fondo = fondo;
        if (fondo == null)
        {
            ImprimirFondo = false;
        }
        else
        {
            Horizontal = fondo.PixelWidth > fondo.PixelHeight;
        }

        Avisar();
    }

    public void UsarHoja(Papel papel, bool horizontal)
    {
        Papel = papel;
        Horizontal = horizontal;
        Avisar();
    }

    public void UsarImpresionDeFondo(bool imprimirFondo)
    {
        ImprimirFondo = imprimirFondo && Fondo != null;
        Avisar();
    }

    private void Avisar() => Cambio?.Invoke(this, EventArgs.Empty);
}
