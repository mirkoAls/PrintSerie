using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using ImpresionMasiva.Controles;
using ImpresionMasiva.Datos;
using ImpresionMasiva.Impresion;
using ImpresionMasiva.Modelo;
using ImpresionMasiva.Util;
using Microsoft.Win32;

namespace ImpresionMasiva;

public partial class VentanaPrincipal : Window
{
    private readonly Certificado certificado = new();
    private Trabajo Trabajo => certificado.Trabajo;
    private int paso = 1, actual;
    private bool cargando, definido;
    private string excel;
    private bool[] seleccion = Array.Empty<bool>();
    private const string Imagenes = "*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff";

    public VentanaPrincipal()
    {
        InitializeComponent();
        PreviewKeyDown += AtajosLista;
        BotonRegistro.ToolTip = Registro.Ruta;
        Fuente.ItemsSource = Fonts.SystemFontFamilies.Select(f => f.Source).Distinct().OrderBy(f => f).ToList();
        Alineacion.ItemsSource = Enum.GetValues(typeof(Composicion.Anclaje));
        IniciarEditor();
        Formato.ItemsSource = Papel.Formatos.Select(p => p.EsPersonalizado ? "Personalizado" : p.ToString()).ToList();
        Formato.SelectedIndex = 0;
        Mostrar(1);
    }

    private static void Ver(UIElement elemento, bool visible) =>
        elemento.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private void Error(string mensaje, Exception ex)
    {
        Registro.Error(mensaje, ex);
        MessageBox.Show(this, mensaje, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Ir(object sender, RoutedEventArgs e) => Mostrar(int.Parse((string)((RadioButton)sender).Tag));
    private void Volver(object sender, RoutedEventArgs e) => Mostrar(paso - 1);
    private void Avanzar(object sender, RoutedEventArgs e)
    {
        if (paso == 4) Imprimir(false);
        else Mostrar(paso + 1);
    }

    private void Mostrar(int destino)
    {
        if (destino > paso && paso == 1 && Opciones.Visibility == Visibility.Visible &&
            Fila.Text.Trim() != Trabajo.Lista.FilaEncabezados.ToString())
        {
            Aplicar(null, null);
            destino = 1;
        }
        if (paso == 2 && destino > 2 && !DefinirPapel()) destino = 2;
        if (paso == 3 && destino > 3 && !AplicarEstilo()) destino = 3;
        if (destino != paso) zoom = 1;
        paso = destino;
        Ver(Herramientas, paso == 3);
        Ver(AyudaTeclas, paso == 3);
        Ver(Lista, paso == 1);
        Ver(Editor, paso > 1);
        Ver(Diseno, paso == 2);
        Ver(Ubicar, paso == 3);
        Ver(Revision, paso >= 3);
        Ver(Salida, paso == 4);
        Ver(Atras, paso > 1);
        if (paso == 4)
        {
            PrepararSalida();
            CargarImpresoras();
        }
        Refrescar();
    }

    private void Refrescar()
    {
        bool lista = Trabajo.TieneLista;
        bool[] disponibles = { true, lista, lista && definido, lista && definido && certificado.Campos.Count > 0 };
        for (int i = 0; i < 4; i++)
        {
            var indicador = (RadioButton)Pasos.Children[i];
            indicador.IsEnabled = disponibles[i];
            indicador.IsChecked = paso == i + 1;
        }
        GuardarBoton.IsEnabled = lista;
        Siguiente.Content = paso == 4 ? $"Imprimir ({seleccion.Count(s => s)})" : "Siguiente  →";
        Siguiente.IsEnabled = paso == 4 ? seleccion.Any(s => s) && Impresoras.SelectedItem != null : disponibles[paso];
        Ver(Tabla, Trabajo.Lista != null);
        Zona.Height = lista ? 58 : 300;
        Zona.Padding = new Thickness(lista ? 8 : 16);
        PanelArchivo.Orientation = lista ? Orientation.Horizontal : Orientation.Vertical;
        Archivo.MaxWidth = lista ? 600 : 800;
        Ver(Edicion, lista);
        Ver(Ayuda, Trabajo.Lista == null);
        Completo.IsEnabled = Trabajo.Fondo != null;
        Ver(Propiedades, Campos.SelectedItem != null);
        if (paso > 1 && lista) Previsualizar();
    }

    private void Elegir(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog { Filter = "Excel|*.xls;*.xlsx" };
        if (dialogo.ShowDialog(this) == true) Importar(dialogo.FileName);
    }

    private void SoltarExcel(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] archivos && archivos.Length == 1)
            Importar(archivos[0]);
    }

    private bool Reemplazar() => Trabajo.Lista == null || MessageBox.Show(this,
        "Se reemplazará el trabajo actual. ¿Continuar sin guardar los últimos cambios?", Title,
        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private async void Importar(string ruta)
    {
        if (!Reemplazar()) return;
        IsEnabled = false;
        try
        {
            var hojas = await Task.Run(() => LectorExcel.ListarHojas(ruta, soloConDatos: true)
                .OrderBy(h => h.Oculta).ToList());
            if (hojas.Count == 0) throw new InvalidDataException("El archivo no tiene filas con datos.");
            var datos = await Task.Run(() => Leer(ruta, hojas[0].Indice, null));
            cargando = true;
            excel = ruta;
            Hojas.ItemsSource = hojas;
            Hojas.SelectedIndex = 0;
            Ver(Hojas, hojas.Count > 1);
            Establecer(datos);
        }
        catch (Exception ex) { Error(ex is ExcelNoLegibleException || ex is InvalidDataException ?
            ex.Message : "No pude abrir el Excel. Elige un archivo .xls o .xlsx.", ex); }
        finally { cargando = false; IsEnabled = true; }
    }

    private static LecturaExcel Leer(string ruta, int hoja, int? fila)
    {
        var datos = LectorExcel.Leer(ruta, hoja, 0);
        int n = fila ?? DeteccionEncabezados.Detectar(datos);
        if (n == 0) return datos;
        if (!datos.Filas.Any(f => f.NumeroFila == n) || datos.Filas.Last().NumeroFila <= n)
            throw new InvalidDataException("Elige una fila con títulos y personas debajo, o usa 0.");
        return LectorExcel.Leer(ruta, hoja, n);
    }

    private void TeclaFila(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Aplicar(sender, e);
    }

    private void Aplicar(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(Fila.Text, out int n) || n < 0)
        {
            MessageBox.Show(this, "Escribe un número de fila o 0.");
            return;
        }
        Recargar(n);
    }

    private void CambiarHoja(object sender, SelectionChangedEventArgs e)
    {
        if (!cargando && Hojas.SelectedItem != null) Recargar(null);
    }

    private void Recargar(int? fila)
    {
        cargando = true;
        try
        {
            if (fila == Trabajo.Lista.FilaEncabezados) return;
            if ((certificado.Campos.Count > 0 || anteriores.Count > 0 || definido) && !Reemplazar()) return;
            Establecer(Leer(excel, ((InfoHojaExcel)Hojas.SelectedItem).Indice, fila));
        }
        catch (Exception ex) { Error(ex is InvalidDataException ? ex.Message : "No pude volver a leer el Excel.", ex); }
        finally
        {
            Hojas.SelectedItem = Hojas.Items.Cast<InfoHojaExcel>().FirstOrDefault(h => h.Nombre == Trabajo.Lista.Hoja);
            Fila.Text = Trabajo.Lista.FilaEncabezados.ToString();
            cargando = false;
        }
    }

    private void Establecer(LecturaExcel datos, Borrador b = null)
    {
        var fondo = b?.Fondo == null ? null : Archivos.Decodificar(b.Fondo);
        Trabajo.UsarLista(datos);
        certificado.Campos.Clear();
        if (b != null) certificado.Campos.AddRange(b.Campos);
        Campos.ItemsSource = certificado.Campos;
        Campos.Items.Refresh();
        Campos.SelectedIndex = certificado.Campos.Count - 1;
        Trabajo.UsarFondo(b?.Nombre, fondo);
        definido = b?.Nombre != null;
        NombreFondo.Text = b?.Nombre ?? "";
        Formato.SelectedIndex = b?.Formato ?? 0;
        double corto = b?.Ancho ?? 210, largo = b?.Alto ?? 297;
        MostrarMedidas(b?.Horizontal == true ? largo : corto, b?.Horizontal == true ? corto : largo);
        DefinirPapel();
        Completo.IsChecked = b?.Completo == true && fondo != null;
        Solo.IsChecked = Completo.IsChecked != true;
        Trabajo.UsarImpresionDeFondo(Completo.IsChecked == true);
        seleccion = b?.Filas.Select(f => f.Elegida).ToArray() ?? datos.Filas.Select(f => !f.Oculta).ToArray();
        actual = Math.Max(0, Array.IndexOf(seleccion, true));
        string total = datos.Filas.Count == 1 ? "1 persona" : $"{datos.Filas.Count} personas";
        Archivo.Text = Path.GetFileName(datos.Archivo) + "   ·   " + datos.Hoja +
            (b == null ? "" : "   ·   " + total);
        Fila.Text = datos.FilaEncabezados.ToString();
        Ver(Opciones, b == null);
        Cuenta.Text = total +
            (datos.ArchivoEnUso ? "   ·   Excel abierto. Se usó la última versión guardada." : "") +
            (datos.Filas.Any(f => f.Oculta) ? "   ·   Las filas grises están ocultas y empiezan sin marcar." : "");
        foreach (string aviso in datos.Avisos) Registro.Escribir("Excel", aviso);
        IniciarLista(datos);
        ReiniciarAjuste(null, null);
        Mostrar(1);
    }

    private void AlVerRegistro(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(Registro.Ruta))
        {
            MessageBox.Show(this, $"Todavía no hay nada anotado. El registro se crea en:{Environment.NewLine}{Registro.Ruta}",
                "Registro de errores");
            return;
        }

        try
        {
            Process.Start("explorer.exe", $"/select,\"{Registro.Ruta}\"");
        }
        catch (Win32Exception ex)
        {
            Registro.Error("Abrir la carpeta del registro", ex);
            Dialogos.Error(this, "No se pudo abrir la carpeta del registro", ex);
        }
    }
}
