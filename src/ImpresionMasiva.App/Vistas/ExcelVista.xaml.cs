using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ImpresionMasiva.App.Controles;
using ImpresionMasiva.Nucleo.Datos;
using ImpresionMasiva.Nucleo.Util;
using Microsoft.Win32;

namespace ImpresionMasiva.App.Vistas;

public partial class ExcelVista : UserControl
{
    private string archivo;

    public ExcelVista()
    {
        InitializeComponent();
    }

    private async void AlAbrir(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog { Filter = "Excel (*.xlsx;*.xls)|*.xlsx;*.xls|Todos los archivos (*.*)|*.*" };
        var ventana = Window.GetWindow(this);
        if (dialogo.ShowDialog(ventana) != true)
        {
            return;
        }

        string elegido = dialogo.FileName;
        try
        {
            var hojas = await Task.Run(() => LectorExcel.ListarHojas(elegido));
            archivo = elegido;
            ArchivoElegido.Text = archivo;
            Hojas.ItemsSource = hojas;
            Hojas.SelectedItem = hojas.FirstOrDefault(h => !h.Oculta) ?? hojas.FirstOrDefault();
            BotonLeer.IsEnabled = hojas.Count > 0;
        }
        catch (Exception ex) when (ex is ExcelNoLegibleException || ex is IOException || ex is UnauthorizedAccessException)
        {
            Registro.Error($"Abrir Excel {elegido}", ex);
            Dialogos.Error(ventana, "No se pudo abrir el Excel", ex);
        }
    }

    private async void AlLeer(object sender, RoutedEventArgs e)
    {
        var ventana = Window.GetWindow(this);
        if (archivo == null || !(Hojas.SelectedItem is InfoHojaExcel hoja))
        {
            return;
        }

        if (!int.TryParse(FilaEncabezados.Text.Trim(), out int filaEncabezados) || filaEncabezados < 0)
        {
            MessageBox.Show(ventana, "La fila de encabezados debe ser un número entero: 0 si no hay encabezados.", "Fila de encabezados");
            return;
        }

        BotonLeer.IsEnabled = false;
        try
        {
            var lectura = await Task.Run(() => LectorExcel.Leer(archivo, hoja.Indice, filaEncabezados));
            Mostrar(lectura);
            Registro.Escribir("T3", $"{archivo} · {lectura.Hoja} · {lectura.Filas.Count} filas · {lectura.CantidadColumnas} columnas · en uso: {lectura.ArchivoEnUso}");
        }
        catch (Exception ex) when (ex is ExcelNoLegibleException || ex is IOException || ex is UnauthorizedAccessException)
        {
            Registro.Error($"Leer Excel {archivo}", ex);
            Dialogos.Error(ventana, "No se pudo leer el Excel", ex);
        }
        finally
        {
            BotonLeer.IsEnabled = true;
        }
    }

    private void Mostrar(LecturaExcel lectura)
    {
        var tabla = new DataTable();
        tabla.Columns.Add("Fila", typeof(int));
        tabla.Columns.Add("Oculta", typeof(string));
        for (int c = 1; c <= lectura.CantidadColumnas; c++)
        {
            string encabezado = lectura.Encabezado(c);
            tabla.Columns.Add("C" + c, typeof(string)).Caption =
                $"Columna {c} ({LectorExcel.LetraColumna(c)})" + (encabezado.Length > 0 ? Environment.NewLine + encabezado : string.Empty);
        }

        foreach (var fila in lectura.Filas)
        {
            var registro = tabla.NewRow();
            registro["Fila"] = fila.NumeroFila;
            registro["Oculta"] = fila.Oculta ? "Sí" : string.Empty;
            for (int c = 1; c <= lectura.CantidadColumnas; c++)
            {
                registro["C" + c] = LimpiezaTexto.Limpiar(fila.Valor(c));
            }

            tabla.Rows.Add(registro);
        }

        Datos.ItemsSource = null;
        Datos.Columns.Clear();
        Datos.ItemsSource = tabla.DefaultView;

        string resumen = $"«{lectura.Hoja}»: {lectura.Filas.Count} filas con datos y {lectura.CantidadColumnas} columnas. "
                         + "La tabla muestra el texto limpio: sin espacios de más y con los saltos de línea como espacios.";
        Avisos.ItemsSource = new[] { resumen }.Concat(lectura.Avisos).ToList();
        Detalle.ItemsSource = lectura.Observaciones;
    }

    private void AlGenerarColumna(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (Datos.ItemsSource is DataView vista)
        {
            e.Column.Header = vista.Table.Columns[e.PropertyName].Caption;
        }
    }
}
