using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpresionMasiva.Datos;

// Cada cambio crea una versión nueva. Las filas que no cambian se comparten.
public static class EdicionLista
{
    public static string[] Titulos(LecturaExcel lista) =>
        Enumerable.Range(1, lista.CantidadColumnas).Select(i =>
            string.IsNullOrWhiteSpace(lista.Encabezado(i)) ? "Columna " + LectorExcel.LetraColumna(i) : lista.Encabezado(i)).ToArray();

    private static LecturaExcel Version(LecturaExcel lista, string[] titulos, IReadOnlyList<FilaExcel> filas) => new()
    {
        Archivo = lista.Archivo, Hoja = lista.Hoja, ArchivoEnUso = lista.ArchivoEnUso,
        FilaEncabezados = lista.FilaEncabezados, FilasVaciasIgnoradas = lista.FilasVaciasIgnoradas,
        Avisos = lista.Avisos, Observaciones = lista.Observaciones, Combinadas = lista.Combinadas,
        CantidadColumnas = titulos.Length, Encabezados = titulos, Filas = filas
    };

    public static LecturaExcel Renombrar(LecturaExcel lista, string[] titulos)
    {
        if (titulos.Length != lista.CantidadColumnas || titulos.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Escribe un título para cada columna.");
        return Version(lista, titulos.Select(t => t.Trim()).ToArray(), lista.Filas);
    }

    public static LecturaExcel Reordenar(LecturaExcel lista, int[] orden)
    {
        if (!orden.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, lista.CantidadColumnas)))
            throw new ArgumentException("Cada columna debe aparecer una sola vez.");
        return Conservar(lista, orden);
    }

    public static LecturaExcel Conservar(LecturaExcel lista, int[] orden)
    {
        if (orden.Length == 0 || orden.Distinct().Count() != orden.Length ||
            orden.Any(i => i < 0 || i >= lista.CantidadColumnas))
            throw new ArgumentException("Elige al menos una columna válida sin repetirla.");
        var titulos = Titulos(lista);
        var filas = lista.Filas.Select(f => new FilaExcel(f.NumeroFila, f.Oculta,
            orden.Select(i => f.Valor(i + 1)).ToArray(), f.Revisar)).ToArray();
        return Version(lista, orden.Select(i => titulos[i]).ToArray(), filas);
    }

    public static LecturaExcel EditarCelda(LecturaExcel lista, int fila, int columna, string texto)
    {
        if (columna < 0 || columna >= lista.CantidadColumnas)
            throw new ArgumentOutOfRangeException(nameof(columna));
        var origen = lista.Filas[fila];
        if (origen.Valor(columna + 1) == texto) return lista;
        var valores = Enumerable.Range(1, lista.CantidadColumnas).Select(origen.Valor).ToArray();
        valores[columna] = texto ?? "";
        var filas = lista.Filas.ToArray();
        filas[fila] = new FilaExcel(origen.NumeroFila, origen.Oculta, valores, origen.Revisar);
        return Version(lista, Titulos(lista), filas);
    }

    public static LecturaExcel Intercambiar(LecturaExcel lista, int fila, int a, int b)
    {
        var filas = lista.Filas.ToArray();
        var origen = filas[fila];
        var valores = Enumerable.Range(1, lista.CantidadColumnas).Select(origen.Valor).ToArray();
        (valores[a], valores[b]) = (valores[b], valores[a]);
        filas[fila] = new FilaExcel(origen.NumeroFila, origen.Oculta, valores);
        return Version(lista, Titulos(lista), filas);
    }

    public static LecturaExcel Ordenar(LecturaExcel lista, int columna, bool descendente)
    {
        // El número original de Excel se mantiene aun cuando cambie la posición visual.
        if (columna < 0)
            return Version(lista, Titulos(lista), lista.Filas.OrderBy(f => f.NumeroFila).ToArray());
        string Clave(FilaExcel f) => f.Valor(columna + 1).Trim();
        var grupos = lista.Filas.OrderBy(f => string.IsNullOrEmpty(Clave(f)));
        var orden = descendente ? grupos.ThenByDescending(Clave, StringComparer.CurrentCultureIgnoreCase)
                                 : grupos.ThenBy(Clave, StringComparer.CurrentCultureIgnoreCase);
        return Version(lista, Titulos(lista), orden.ToArray());
    }

    public static LecturaExcel Separar(LecturaExcel lista, int columna, string separador, bool conservar) =>
        AplicarSeparacion(lista, columna, Separacion.Analizar(lista, columna, separador), conservar);

    public static LecturaExcel AplicarSeparacion(LecturaExcel lista, int columna, Separacion analisis, bool conservar)
    {
        int cantidad = analisis.Cantidad;
        if (cantidad < 2) throw new ArgumentException("No hay datos para separar.");
        if (lista.CantidadColumnas + cantidad - (conservar ? 0 : 1) > 16384)
            throw new ArgumentException("El resultado supera el ancho de una hoja de Excel. Revisa el separador.");
        int inicio = columna + (conservar ? 1 : 0);
        var titulos = Titulos(lista);
        var nuevos = Enumerable.Range(1, cantidad).Select(i => $"{titulos[columna]} {i}");
        string[] Insertar(IEnumerable<string> origen, IEnumerable<string> datos) =>
            origen.Take(inicio).Concat(datos).Concat(origen.Skip(columna + 1)).ToArray();
        var filas = lista.Filas.Select((f, i) =>
        {
            var fila = analisis.Filas[i];
            var datos = Enumerable.Range(0, cantidad).Select(j => j < fila.Partes.Length ? fila.Partes[j] : "");
            var valores = Insertar(Enumerable.Range(1, lista.CantidadColumnas).Select(f.Valor), datos);
            return new FilaExcel(f.NumeroFila, f.Oculta, valores, f.Revisar || fila.Revisar);
        }).ToArray();
        return Version(lista, Insertar(titulos, nuevos), filas);
    }
}
