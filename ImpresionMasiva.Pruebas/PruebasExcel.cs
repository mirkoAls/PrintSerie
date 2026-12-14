using System;
using System.Globalization;
using System.IO;
using System.Linq;
using ImpresionMasiva.Datos;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using Xunit;

namespace ImpresionMasiva.Pruebas;

/// <summary>El Excel de T3 y V1: título arriba, encabezados en la fila 4, columna B vacía, 00125, fila oculta…</summary>
public class PruebasExcel : IDisposable
{
    private readonly string carpeta = Path.Combine(Path.GetTempPath(), "PruebasImpresionMasiva", Guid.NewGuid().ToString("N"));

    public PruebasExcel()
    {
        Directory.CreateDirectory(carpeta);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(carpeta, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string CrearExcel(IWorkbook libro, string nombre)
    {
        var hoja = libro.CreateSheet("Inscritos");
        libro.CreateSheet("Notas");

        var formatoCodigo = libro.CreateCellStyle();
        formatoCodigo.DataFormat = libro.CreateDataFormat().GetFormat("00000");
        var formatoFecha = libro.CreateCellStyle();
        formatoFecha.DataFormat = 14;

        hoja.CreateRow(0).CreateCell(0).SetCellValue("Certificados · Congreso 2026");
        hoja.CreateRow(2).CreateCell(0).SetCellValue("Organiza: Sociedad de prueba");

        var encabezados = hoja.CreateRow(3);
        string[] titulos = { "Código", "", "Nombre", "Apellido", "Cargo", "Fecha", "Fecha texto", "Doble" };
        for (int c = 0; c < titulos.Length; c++)
        {
            if (titulos[c].Length > 0)
            {
                encabezados.CreateCell(c).SetCellValue(titulos[c]);
            }
        }

        void Fila(int indice, double codigo, string nombre, string apellido, string cargo, bool oculta = false)
        {
            var fila = hoja.CreateRow(indice);
            var celdaCodigo = fila.CreateCell(0);
            celdaCodigo.SetCellValue(codigo);
            celdaCodigo.CellStyle = formatoCodigo;
            fila.CreateCell(2).SetCellValue(nombre);
            fila.CreateCell(3).SetCellValue(apellido);
            if (cargo != null)
            {
                fila.CreateCell(4).SetCellValue(cargo);
            }

            fila.CreateCell(7).SetCellFormula($"A{indice + 1}*2");
            fila.ZeroHeight = oculta;
        }

        Fila(4, 125, "  María   José ", "De la\nCruz", "Dra.");
        var fecha = hoja.GetRow(4).CreateCell(5);
        fecha.SetCellValue(new DateTime(2026, 12, 8));
        fecha.CellStyle = formatoFecha;
        hoja.GetRow(4).CreateCell(6).SetCellValue("08/12/2026");

        Fila(5, 126, "Ana", "Paz", null, oculta: true);
        hoja.CreateRow(6);
        Fila(7, 127, "Luis", "Ramos", "Dr.");
        Fila(8, 128, "Rosa", "Quispe", null);
        hoja.AddMergedRegion(new CellRangeAddress(7, 8, 4, 4));
        var totales = hoja.CreateRow(10);
        totales.CreateCell(2).SetCellValue("Total");
        totales.CreateCell(7).SetCellFormula("SUM(H5:H9)");

        libro.GetCreationHelper().CreateFormulaEvaluator().EvaluateAll();
        string ruta = Path.Combine(carpeta, nombre);
        using (var archivo = File.Create(ruta))
        {
            libro.Write(archivo);
        }

        return ruta;
    }

    public static TheoryData<string> Formatos => new TheoryData<string> { "xlsx", "xls" };

    private string Crear(string formato) =>
        formato == "xlsx" ? CrearExcel(new XSSFWorkbook(), "inscritos.xlsx") : CrearExcel(new HSSFWorkbook(), "inscritos.xls");

    [Theory]
    [MemberData(nameof(Formatos))]
    public void ListaLasPestanas(string formato)
    {
        string archivo = Crear(formato);
        var hojas = LectorExcel.ListarHojas(archivo);
        Assert.Equal(new[] { "Inscritos", "Notas" }, hojas.Select(h => h.Nombre));
        Assert.Equal("Inscritos", Assert.Single(LectorExcel.ListarHojas(archivo, soloConDatos: true)).Nombre);
        Assert.Equal(4, DeteccionEncabezados.Detectar(LectorExcel.Leer(archivo, 0, 0)));
    }

    [Theory]
    [MemberData(nameof(Formatos))]
    public void LeeComoV1(string formato)
    {
        var lectura = LectorExcel.Leer(Crear(formato), 0, 4, new CultureInfo("es-PE"));

        Assert.False(lectura.ArchivoEnUso);
        Assert.Equal(8, lectura.CantidadColumnas);
        Assert.Equal("Código", lectura.Encabezado(1));
        Assert.Equal(string.Empty, lectura.Encabezado(2));
        Assert.Equal("Nombre", lectura.Encabezado(3));

        // Las filas vacías no aparecen; la de totales queda al final.
        Assert.Equal(new[] { 5, 6, 8, 9, 11 }, lectura.Filas.Select(f => f.NumeroFila));
        Assert.Equal(2, lectura.FilasVaciasIgnoradas);
        Assert.Equal("Total", lectura.Filas.Last().Valor(3));

        var maria = lectura.Filas[0];
        Assert.Equal("00125", maria.Valor(1));
        Assert.Equal(string.Empty, maria.Valor(2));
        Assert.Equal("Nombre", lectura.Encabezado(3));
        Assert.Equal("María José", LimpiezaTexto.Limpiar(maria.Valor(3)));
        Assert.Equal("De la Cruz", LimpiezaTexto.Limpiar(maria.Valor(4)));
        Assert.Equal("Dra.", maria.Valor(5));
        Assert.False(string.IsNullOrEmpty(maria.Valor(6)));
        Assert.Equal("08/12/2026", maria.Valor(7));
        Assert.Equal("250", maria.Valor(8));

        var ana = lectura.Filas[1];
        Assert.True(ana.Oculta);
        Assert.False(maria.Oculta);

        // Celda combinada en vertical: el valor queda en la primera celda.
        Assert.Equal("Dr.", lectura.Filas[2].Valor(5));
        Assert.Equal(string.Empty, lectura.Filas[3].Valor(5));
        Assert.Contains(lectura.Combinadas, c => c.Referencia == "E8:E9" && c.Vertical);
    }

    [Theory]
    [MemberData(nameof(Formatos))]
    public void InformaLoQueHayQueRevisar(string formato)
    {
        var cultura = new CultureInfo("es-PE");
        var lectura = LectorExcel.Leer(Crear(formato), 0, 4, cultura);

        Assert.Contains(lectura.Avisos, a => a.Contains("1 filas ocultas"));
        Assert.Contains(lectura.Avisos, a => a.Contains("2 filas vacías"));
        Assert.Contains(lectura.Avisos, a => a.Contains("salto de línea"));
        Assert.Contains(lectura.Avisos, a => a.Contains("E8:E9"));
        Assert.Contains(lectura.Avisos, a => a.Contains("fórmulas"));
        Assert.Contains(lectura.Avisos, a => a.Contains("fecha estándar"));

        var fecha = lectura.Observaciones.Single(o => o.Celda == "F5");
        Assert.Equal("fecha", fecha.Tipo);
        // La fecha corta cambia con la región: en es-PE es 8/12/2026, en es-ES sería 08/12/2026.
        Assert.Contains(new DateTime(2026, 12, 8).ToString(cultura.DateTimeFormat.ShortDatePattern, cultura), fecha.Nota);
        Assert.Equal("fórmula → número", lectura.Observaciones.Single(o => o.Celda == "H5").Tipo);
        Assert.Contains("espacios de más", lectura.Observaciones.Single(o => o.Celda == "C5").Nota);
        Assert.Contains("salto de línea", lectura.Observaciones.Single(o => o.Celda == "D5").Nota);
    }

    [Fact]
    public void SinEncabezadosLeeDesdeLaPrimeraFila()
    {
        var lectura = LectorExcel.Leer(Crear("xlsx"), 0, 0);

        Assert.Empty(lectura.Encabezados);
        Assert.Equal(1, lectura.Filas[0].NumeroFila);
        Assert.Equal("Certificados · Congreso 2026", lectura.Filas[0].Valor(1));
    }

    [Fact]
    public void ArchivoAbiertoEnOtroProgramaSeLeeIgualYSeAvisa()
    {
        string ruta = Crear("xlsx");
        using (new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
        {
            var lectura = LectorExcel.Leer(ruta, 0, 4);

            Assert.True(lectura.ArchivoEnUso);
            Assert.Contains(lectura.Avisos, a => a.Contains("última versión guardada"));
            Assert.Equal(5, lectura.Filas.Count);
        }
    }

    [Fact]
    public void ArchivoQueNoEsExcelDaUnErrorClaro()
    {
        string ruta = Path.Combine(carpeta, "no-es-excel.xlsx");
        File.WriteAllText(ruta, "esto no es un Excel");

        var error = Assert.Throws<ExcelNoLegibleException>(() => LectorExcel.ListarHojas(ruta));
        Assert.Contains("no es un Excel válido", error.Message);
    }

    [Fact]
    public void LetrasDeColumna()
    {
        Assert.Equal("A", LectorExcel.LetraColumna(1));
        Assert.Equal("C", LectorExcel.LetraColumna(3));
        Assert.Equal("AA", LectorExcel.LetraColumna(27));
    }
}
