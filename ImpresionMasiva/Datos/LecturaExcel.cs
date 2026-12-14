using System;
using System.Collections.Generic;

namespace ImpresionMasiva.Datos;

public sealed class InfoHojaExcel
{
    public InfoHojaExcel(int indice, string nombre, bool oculta)
    {
        Indice = indice;
        Nombre = nombre;
        Oculta = oculta;
    }

    public int Indice { get; }
    public string Nombre { get; }
    public bool Oculta { get; }

    public override string ToString() => Oculta ? $"{Nombre} (oculta)" : Nombre;
}

public sealed class FilaExcel
{
    public FilaExcel(int numeroFila, bool oculta, IReadOnlyList<string> valores, bool revisar = false)
    {
        NumeroFila = numeroFila;
        Oculta = oculta;
        Valores = valores;
        Revisar = revisar;
    }

    /// <summary>Número de fila tal como lo muestra Excel (1 = primera).</summary>
    public int NumeroFila { get; }
    public bool Revisar { get; }
    public string Etiqueta => Revisar ? $"{NumeroFila} ⚠" : NumeroFila.ToString();

    public bool Oculta { get; }

    /// <summary>Texto tal como lo muestra Excel, sin limpiar. Valores[0] es la Columna 1 (A).</summary>
    public IReadOnlyList<string> Valores { get; }

    public string Valor(int columna) =>
        columna >= 1 && columna <= Valores.Count ? Valores[columna - 1] : string.Empty;
}

public sealed class RangoCombinado
{
    public RangoCombinado(string referencia, int primeraFila, int ultimaFila, int primeraColumna, int ultimaColumna)
    {
        Referencia = referencia;
        PrimeraFila = primeraFila;
        UltimaFila = ultimaFila;
        PrimeraColumna = primeraColumna;
        UltimaColumna = ultimaColumna;
    }

    public string Referencia { get; }

    /// <summary>Filas y columnas desde 1, como en Excel.</summary>
    public int PrimeraFila { get; }

    public int UltimaFila { get; }
    public int PrimeraColumna { get; }
    public int UltimaColumna { get; }
    public bool Vertical => UltimaFila > PrimeraFila;
}

/// <summary>Detalle de una celda con algo que mirar: fórmula, fecha, formato, saltos de línea, espacios de más.</summary>
public sealed class CeldaObservada
{
    public CeldaObservada(string celda, string tipo, string contenido, string formato, string texto, string nota)
    {
        Celda = celda;
        Tipo = tipo;
        Contenido = contenido;
        Formato = formato;
        Texto = texto;
        Nota = nota;
    }

    public string Celda { get; }
    public string Tipo { get; }

    /// <summary>Lo que guarda el archivo (número, fórmula o texto).</summary>
    public string Contenido { get; }

    public string Formato { get; }

    /// <summary>Lo que lee el programa: el texto tal como lo muestra Excel.</summary>
    public string Texto { get; }

    public string Nota { get; }
}

public sealed class LecturaExcel
{
    public string Archivo { get; set; }
    public string Hoja { get; set; }

    /// <summary>Otro programa tenía el archivo abierto: se leyó la última versión guardada.</summary>
    public bool ArchivoEnUso { get; set; }

    /// <summary>0 = sin encabezados.</summary>
    public int FilaEncabezados { get; set; }

    public int CantidadColumnas { get; set; }
    public IReadOnlyList<string> Encabezados { get; set; } = Array.Empty<string>();
    public IReadOnlyList<FilaExcel> Filas { get; set; } = Array.Empty<FilaExcel>();
    public int FilasVaciasIgnoradas { get; set; }
    public IReadOnlyList<RangoCombinado> Combinadas { get; set; } = Array.Empty<RangoCombinado>();
    public IReadOnlyList<CeldaObservada> Observaciones { get; set; } = Array.Empty<CeldaObservada>();
    public IReadOnlyList<string> Avisos { get; set; } = Array.Empty<string>();

    public string Encabezado(int columna) =>
        columna >= 1 && columna <= Encabezados.Count ? Encabezados[columna - 1] : string.Empty;
}

public sealed class ExcelNoLegibleException : Exception
{
    public ExcelNoLegibleException(string mensaje, Exception interna)
        : base(mensaje, interna)
    {
    }
}
