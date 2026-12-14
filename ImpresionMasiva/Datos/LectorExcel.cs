using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NPOI.SS.UserModel;
using NPOI.SS.Util;

namespace ImpresionMasiva.Datos;

/// <summary>Lee .xlsx y .xls sin Excel instalado. Las columnas se identifican por su posición original.</summary>
public static class LectorExcel
{
    private const int MaximoObservaciones = 2000;
    private const short FormatoFechaEstandar = 14;

    public static string LetraColumna(int columna) => CellReference.ConvertNumToColString(columna - 1);

    public static IReadOnlyList<InfoHojaExcel> ListarHojas(string archivo, bool soloConDatos = false)
    {
        var libro = AbrirLibro(archivo, out _);
        try
        {
            var formato = new DataFormatter(CultureInfo.CurrentCulture);
            return Enumerable.Range(0, libro.NumberOfSheets)
                .Where(i => !soloConDatos || TieneDatos(libro.GetSheetAt(i), formato))
                .Select(i => new InfoHojaExcel(i, libro.GetSheetName(i), libro.IsSheetHidden(i)))
                .ToList();
        }
        finally
        {
            libro.Close();
        }
    }

    private static bool TieneDatos(ISheet hoja, DataFormatter formato)
    {
        foreach (IRow fila in hoja)
            if (fila.Cells.Any(c => LimpiezaTexto.Limpiar(TextoCelda(c, formato)).Length > 0))
                return true;
        return false;
    }

    /// <param name="filaEncabezados">Número de fila como en Excel (1 = primera); 0 si no hay encabezados.</param>
    public static LecturaExcel Leer(string archivo, int indiceHoja, int filaEncabezados, CultureInfo cultura = null)
    {
        if (filaEncabezados < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(filaEncabezados), "La fila de encabezados no puede ser negativa.");
        }

        cultura ??= CultureInfo.CurrentCulture;
        var libro = AbrirLibro(archivo, out bool enUso);
        try
        {
            var hoja = libro.GetSheetAt(indiceHoja);
            var formateador = new DataFormatter(cultura);
            var combinadas = LeerCombinadas(hoja);
            var inicioCombinadas = combinadas.ToDictionary(c => (c.PrimeraFila, c.PrimeraColumna));
            var observaciones = new List<CeldaObservada>();

            int indiceEncabezados = filaEncabezados - 1;
            int primeraFilaDatos = filaEncabezados;
            int columnas = ContarColumnas(hoja, filaEncabezados > 0 ? indiceEncabezados : 0);

            var encabezados = new List<string>();
            if (filaEncabezados > 0)
            {
                var fila = hoja.GetRow(indiceEncabezados);
                for (int c = 0; c < columnas; c++)
                {
                    encabezados.Add(LimpiezaTexto.Limpiar(TextoCelda(fila?.GetCell(c), formateador)));
                }
            }

            var filas = new List<FilaExcel>();
            int vacias = 0, ocultas = 0, saltos = 0, formulas = 0, fechasEstandar = 0;

            for (int r = primeraFilaDatos; r <= hoja.LastRowNum; r++)
            {
                var fila = hoja.GetRow(r);
                if (fila == null)
                {
                    vacias++;
                    continue;
                }

                var valores = new string[columnas];
                for (int c = 0; c < columnas; c++)
                {
                    var celda = fila.GetCell(c);
                    valores[c] = TextoCelda(celda, formateador);
                    if (celda == null)
                    {
                        continue;
                    }

                    inicioCombinadas.TryGetValue((r + 1, c + 1), out var combinada);
                    var observada = Observar(celda, valores[c], combinada, cultura);
                    if (observada == null)
                    {
                        continue;
                    }

                    if (observaciones.Count < MaximoObservaciones)
                    {
                        observaciones.Add(observada);
                    }

                    if (LimpiezaTexto.TieneSaltoDeLinea(valores[c]))
                    {
                        saltos++;
                    }

                    if (celda.CellType == CellType.Formula)
                    {
                        formulas++;
                    }

                    if (EsFechaEstandar(celda))
                    {
                        fechasEstandar++;
                    }
                }

                if (valores.All(v => LimpiezaTexto.Limpiar(v).Length == 0))
                {
                    vacias++;
                    continue;
                }

                if (fila.ZeroHeight)
                {
                    ocultas++;
                }

                filas.Add(new FilaExcel(r + 1, fila.ZeroHeight, valores));
            }

            var avisos = new List<string>();
            if (enUso)
            {
                avisos.Add("El archivo está abierto en otro programa: se leyó la última versión guardada. Los cambios sin guardar no entran.");
            }

            if (ocultas > 0)
            {
                avisos.Add($"{ocultas} filas ocultas: se importan, se marcan y quedan sin seleccionar.");
            }

            if (vacias > 0)
            {
                avisos.Add($"{vacias} filas vacías ignoradas.");
            }

            if (saltos > 0)
            {
                avisos.Add($"{saltos} celdas con salto de línea: en los campos de una línea se reemplaza por un espacio.");
            }

            var verticales = combinadas.Where(c => c.Vertical && c.UltimaFila > filaEncabezados).Select(c => c.Referencia).ToList();
            if (verticales.Count > 0)
            {
                avisos.Add($"Celdas combinadas en vertical: {string.Join(", ", verticales)}. El valor queda en la primera celda y las demás quedan vacías.");
            }

            if (formulas > 0)
            {
                avisos.Add($"{formulas} fórmulas: se usa el último valor calculado que guardó Excel.");
            }

            if (fechasEstandar > 0)
            {
                avisos.Add($"{fechasEstandar} fechas con el formato de fecha estándar de Excel: su texto depende de la configuración regional. Revisar el detalle.");
            }

            var columnasOcultas = Enumerable.Range(0, columnas).Where(hoja.IsColumnHidden).Select(c => LetraColumna(c + 1)).ToList();
            if (columnasOcultas.Count > 0)
            {
                avisos.Add($"Columnas ocultas: {string.Join(", ", columnasOcultas)}. Se leen igual que las demás.");
            }

            return new LecturaExcel
            {
                Archivo = archivo,
                Hoja = libro.GetSheetName(indiceHoja),
                ArchivoEnUso = enUso,
                FilaEncabezados = filaEncabezados,
                CantidadColumnas = columnas,
                Encabezados = encabezados,
                Filas = filas,
                FilasVaciasIgnoradas = vacias,
                Combinadas = combinadas,
                Observaciones = observaciones,
                Avisos = avisos,
            };
        }
        finally
        {
            libro.Close();
        }
    }

    /// <summary>Texto tal como lo muestra Excel: valor más formato de celda. En las fórmulas, el último valor calculado.</summary>
    private static string TextoCelda(ICell celda, DataFormatter formateador)
    {
        if (celda == null)
        {
            return string.Empty;
        }

        if (celda.CellType != CellType.Formula)
        {
            return formateador.FormatCellValue(celda) ?? string.Empty;
        }

        switch (celda.CachedFormulaResultType)
        {
            case CellType.Numeric:
                return formateador.FormatRawCellContents(celda.NumericCellValue, celda.CellStyle.DataFormat, celda.CellStyle.GetDataFormatString());
            case CellType.String:
                return celda.StringCellValue ?? string.Empty;
            case CellType.Boolean:
                return celda.BooleanCellValue ? "TRUE" : "FALSE";
            case CellType.Error:
                return FormulaError.ForInt(celda.ErrorCellValue).String;
            default:
                return string.Empty;
        }
    }

    private static CeldaObservada Observar(ICell celda, string texto, RangoCombinado combinada, CultureInfo cultura)
    {
        var notas = new List<string>();
        bool esFormula = celda.CellType == CellType.Formula;
        var tipoValor = esFormula ? celda.CachedFormulaResultType : celda.CellType;
        string formato = celda.CellStyle?.GetDataFormatString() ?? string.Empty;
        string tipo;
        string contenido;

        switch (tipoValor)
        {
            case CellType.Numeric:
                tipo = "número";
                contenido = celda.NumericCellValue.ToString("R", CultureInfo.InvariantCulture);
                if (DateUtil.IsADateFormat(celda.CellStyle.DataFormat, formato))
                {
                    tipo = "fecha";
                    var fecha = DateUtil.GetJavaDate(celda.NumericCellValue);
                    if (celda.CellStyle.DataFormat == FormatoFechaEstandar)
                    {
                        notas.Add("fecha con el formato de fecha estándar de Excel, que cambia según la configuración regional; " +
                                  $"con la fecha corta de esta PC sería {fecha.ToString(cultura.DateTimeFormat.ShortDatePattern, cultura)}");
                    }
                    else
                    {
                        notas.Add("fecha con un formato elegido en Excel");
                    }
                }
                else if (formato != "General")
                {
                    notas.Add("número con formato de celda");
                }

                break;
            case CellType.String:
                tipo = "texto";
                contenido = celda.StringCellValue ?? string.Empty;
                break;
            case CellType.Boolean:
                tipo = "verdadero/falso";
                contenido = celda.BooleanCellValue.ToString();
                break;
            case CellType.Error:
                tipo = "error";
                contenido = texto;
                notas.Add("la celda tiene un error");
                break;
            default:
                tipo = "vacía";
                contenido = string.Empty;
                break;
        }

        if (esFormula)
        {
            tipo = "fórmula → " + tipo;
            contenido = "=" + celda.CellFormula;
            notas.Insert(0, "se usa el último valor calculado");
        }

        if (LimpiezaTexto.TieneSaltoDeLinea(texto))
        {
            notas.Add("salto de línea dentro de la celda");
        }
        else if (LimpiezaTexto.Limpiar(texto) != texto)
        {
            notas.Add("espacios de más");
        }

        if (combinada != null)
        {
            notas.Add(combinada.Vertical
                ? $"celda combinada en vertical ({combinada.Referencia}): las demás filas quedan vacías"
                : $"celda combinada ({combinada.Referencia})");
        }

        if (notas.Count == 0)
        {
            return null;
        }

        return new CeldaObservada(
            new CellReference(celda.RowIndex, celda.ColumnIndex).FormatAsString(),
            tipo,
            Visible(contenido),
            formato,
            Visible(texto),
            string.Join("; ", notas));
    }

    private static bool EsFechaEstandar(ICell celda)
    {
        var tipoValor = celda.CellType == CellType.Formula ? celda.CachedFormulaResultType : celda.CellType;
        return tipoValor == CellType.Numeric && celda.CellStyle?.DataFormat == FormatoFechaEstandar;
    }

    private static string Visible(string texto) =>
        (texto ?? string.Empty).Replace("\r\n", "↵").Replace('\n', '↵').Replace('\r', '↵');

    private static int ContarColumnas(ISheet hoja, int desdeIndice)
    {
        int columnas = 0;
        for (int r = Math.Max(0, desdeIndice); r <= hoja.LastRowNum; r++)
        {
            var fila = hoja.GetRow(r);
            if (fila != null && fila.LastCellNum > columnas)
            {
                columnas = fila.LastCellNum;
            }
        }

        return columnas;
    }

    private static List<RangoCombinado> LeerCombinadas(ISheet hoja)
    {
        var lista = new List<RangoCombinado>();
        for (int i = 0; i < hoja.NumMergedRegions; i++)
        {
            var rango = hoja.GetMergedRegion(i);
            lista.Add(new RangoCombinado(
                rango.FormatAsString(),
                rango.FirstRow + 1,
                rango.LastRow + 1,
                rango.FirstColumn + 1,
                rango.LastColumn + 1));
        }

        return lista;
    }

    private static IWorkbook AbrirLibro(string archivo, out bool enUso)
    {
        enUso = EstaEnUso(archivo);
        byte[] contenido;
        try
        {
            using var flujo = new FileStream(archivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var memoria = new MemoryStream();
            flujo.CopyTo(memoria);
            contenido = memoria.ToArray();
        }
        catch (FileNotFoundException)
        {
            throw;
        }
        catch (IOException ex)
        {
            throw new ExcelNoLegibleException("No se pudo leer el archivo. Si está abierto en Excel, ciérrelo y vuelva a intentarlo.", ex);
        }

        try
        {
            return WorkbookFactory.Create(new MemoryStream(contenido));
        }
        catch (Exception ex) when (ex.GetType().Name.Contains("Encrypted"))
        {
            throw new ExcelNoLegibleException("El archivo está protegido con contraseña. Guárdelo sin contraseña y vuelva a intentarlo.", ex);
        }
        catch (Exception ex)
        {
            throw new ExcelNoLegibleException("El archivo no es un Excel válido (.xlsx o .xls) o está dañado.", ex);
        }
    }

    /// <summary>Si otro programa lo tiene abierto para escribir, no se puede abrir sin compartir la escritura.</summary>
    private static bool EstaEnUso(string archivo)
    {
        try
        {
            using (new FileStream(archivo, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
            }

            return false;
        }
        catch (IOException) when (File.Exists(archivo))
        {
            return true;
        }
    }
}
