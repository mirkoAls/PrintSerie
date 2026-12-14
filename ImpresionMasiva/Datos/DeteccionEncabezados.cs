using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpresionMasiva.Datos;

public static class DeteccionEncabezados
{
    private const int FilasRevisadas = 15;

    /// <summary>
    /// Adivina en qué fila están los títulos de las columnas, para no preguntárselo a la persona.
    /// Los organizadores suelen poner arriba un título o un logo, que ocupa una sola celda. Los títulos
    /// de las columnas ocupan casi tanto ancho como los datos y no son números. Devuelve 0 si no hay títulos.
    /// </summary>
    /// <param name="sinEncabezados">La hoja leída con fila de encabezados 0: cada fila conserva su número real.</param>
    public static int Detectar(LecturaExcel sinEncabezados)
    {
        var primeras = sinEncabezados.Filas.Take(FilasRevisadas).ToList();
        if (primeras.Count < 2)
        {
            return 0;
        }

        int maximo = primeras.Max(f => Llenas(f).Count());
        int minimo = Math.Max(1, (int)Math.Ceiling(maximo * 0.6));
        var titulos = primeras.FirstOrDefault(f =>
        {
            var llenas = Llenas(f).ToList();
            return llenas.Count >= minimo && !llenas.Any(EsNumero);
        });

        return titulos == null || titulos == sinEncabezados.Filas.Last() ? 0 : titulos.NumeroFila;
    }

    private static IEnumerable<string> Llenas(FilaExcel fila) =>
        fila.Valores.Select(v => LimpiezaTexto.Limpiar(v)).Where(v => v.Length > 0);

    private static bool EsNumero(string texto) =>
        double.TryParse(texto, NumberStyles.Any, CultureInfo.CurrentCulture, out _)
        || double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out _);
}
