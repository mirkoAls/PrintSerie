using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ImpresionMasiva.App.Controles;
using ImpresionMasiva.App.Fase0;
using ImpresionMasiva.Nucleo.Util;
using Microsoft.Win32;

namespace ImpresionMasiva.App.Vistas;

public partial class InventarioVista : UserControl
{
    public InventarioVista()
    {
        InitializeComponent();
    }

    private async void AlGenerar(object sender, RoutedEventArgs e)
    {
        BotonGenerar.IsEnabled = false;
        Informe.Text = "Consultando la estación y las impresoras…";
        double escala = VisualTreeHelper.GetDpi(this).DpiScaleX * 100;
        try
        {
            Informe.Text = await HiloSta.Ejecutar(() => InventarioEstacion.Generar(escala));
            BotonGuardar.IsEnabled = true;
            Registro.Escribir("T0", "Inventario generado");
        }
        catch (Exception ex)
        {
            Registro.Error("Inventario", ex);
            Informe.Text = "No se pudo generar el inventario: " + ex.Message;
        }
        finally
        {
            BotonGenerar.IsEnabled = true;
        }
    }

    private void AlGuardar(object sender, RoutedEventArgs e)
    {
        var dialogo = new SaveFileDialog
        {
            Filter = "Texto (*.txt)|*.txt",
            FileName = $"inventario-{Environment.MachineName}-{DateTime.Now:yyyy-MM-dd}.txt",
        };
        var ventana = Window.GetWindow(this);
        if (dialogo.ShowDialog(ventana) != true)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialogo.FileName, Informe.Text, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Registro.Error("Guardar inventario", ex);
            Dialogos.Error(ventana, "No se pudo guardar el inventario", ex);
        }
    }
}
