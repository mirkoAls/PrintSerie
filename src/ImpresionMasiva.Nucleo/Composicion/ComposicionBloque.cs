using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ImpresionMasiva.Nucleo.Datos;

namespace ImpresionMasiva.Nucleo.Composicion;

/// <summary>Un valor dentro de un bloque: una columna del Excel o un texto fijo.</summary>
public sealed class ParteBloque
{
    /// <summary>Posición original en el Excel: 1 = A. Nulo si es texto fijo.</summary>
    public int? Columna { get; set; }

    public string TextoFijo { get; set; }
    public bool Obligatoria { get; set; }
    public bool Mayusculas { get; set; }

    /// <summary>
    /// Va entre esta parte y la siguiente que se imprima. Si esta parte está vacía, su separador
    /// tampoco se imprime: con el cargo vacío no queda la coma de "Cargo, Nombre".
    /// </summary>
    public string Separador { get; set; } = " ";

    public static ParteBloque DeColumna(int columna, string separador = " ", bool obligatoria = false) =>
        new ParteBloque { Columna = columna, Separador = separador, Obligatoria = obligatoria };
}

public sealed class ResultadoBloque
{
    public ResultadoBloque(string texto, IReadOnlyList<string> obligatoriasVacias)
    {
        Texto = texto;
        ObligatoriasVacias = obligatoriasVacias;
    }

    public string Texto { get; }

    /// <summary>Si no está vacía, la fila queda pendiente.</summary>
    public IReadOnlyList<string> ObligatoriasVacias { get; }

    public bool Completo => ObligatoriasVacias.Count == 0;
}

public static class ComposicionBloque
{
    public static ResultadoBloque Componer(IEnumerable<ParteBloque> partes, Func<int, string> valorDeColumna)
    {
        var texto = new StringBuilder();
        var vacias = new List<string>();
        string separadorPendiente = null;

        foreach (var parte in partes)
        {
            string valor = parte.Columna is int columna
                ? LimpiezaTexto.Limpiar(valorDeColumna(columna), unaLinea: true)
                : parte.TextoFijo ?? string.Empty;

            if (valor.Length == 0)
            {
                if (parte.Obligatoria)
                {
                    vacias.Add(parte.Columna is int c ? $"Columna {c}" : "texto fijo");
                }

                continue;
            }

            if (parte.Mayusculas)
            {
                valor = valor.ToUpper(CultureInfo.CurrentCulture);
            }

            if (separadorPendiente != null)
            {
                texto.Append(separadorPendiente);
            }

            texto.Append(valor);
            separadorPendiente = parte.Separador ?? string.Empty;
        }

        return new ResultadoBloque(texto.ToString(), vacias);
    }
}
