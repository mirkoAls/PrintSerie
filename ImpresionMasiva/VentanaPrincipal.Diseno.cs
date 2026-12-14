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
    private bool sincronizando;
    private double unidadMm = 1;

    private void SinEventos(Action accion)
    {
        bool anterior = sincronizando;
        sincronizando = true;
        try { accion(); }
        finally { sincronizando = anterior; }
    }

    private void MostrarMedidas(double ancho, double alto)
    {
        SinEventos(() =>
        {
            Ancho.Text = (ancho / unidadMm).ToString("0.#####");
            Alto.Text = (alto / unidadMm).ToString("0.#####");
            Horizontal.IsChecked = ancho > alto;
        });
    }

    private void CambiarPapel(object sender, SelectionChangedEventArgs e)
    {
        if (sincronizando || cargando || Formato.SelectedIndex < 0) return;
        var p = Papel.Formatos[Formato.SelectedIndex];
        if (!p.EsPersonalizado)
        {
            bool horizontal = Horizontal.IsChecked == true;
            MostrarMedidas(horizontal ? p.AltoMm : p.AnchoMm, horizontal ? p.AnchoMm : p.AltoMm);
        }
        DefinirPapel();
    }

    private void MedidaEditada(object sender, TextChangedEventArgs e)
    {
        if (sincronizando || cargando) return;
        SinEventos(() => Formato.SelectedIndex = 2);
        DefinirPapel();
    }

    private void Girar(object sender, RoutedEventArgs e)
    {
        MostrarMedidas(Trabajo.AltoMm, Trabajo.AnchoMm);
        DefinirPapel();
    }

    private bool DefinirPapel()
    {
        if (!Util.Numero.TryLeer(Ancho.Text, out double w) || !Util.Numero.TryLeer(Alto.Text, out double h)
            || !(w * unidadMm >= 1 && w * unidadMm <= 1000 && h * unidadMm >= 1 && h * unidadMm <= 1000))
        {
            ErrorPapel.Text = unidadMm == 1 ? "Cada lado debe medir entre 1 y 1000 mm." : "Cada lado debe medir entre 0,1 y 100 cm.";
            return false;
        }
        ErrorPapel.Text = "";
        w *= unidadMm;
        h *= unidadMm;
        var papel = Papel.Formatos[Formato.SelectedIndex];
        if (papel.EsPersonalizado) papel = Papel.Personalizado(Math.Min(w, h), Math.Max(w, h));
        Horizontal.IsChecked = w > h;
        if (Trabajo.Papel.AnchoMm != papel.AnchoMm || Trabajo.Papel.AltoMm != papel.AltoMm ||
            Trabajo.Horizontal != (w > h)) ReiniciarAjuste(null, null);
        Trabajo.UsarHoja(papel, w > h);
        if (!cargando) Refrescar();
        return true;
    }

    private async void Fondo(object sender, RoutedEventArgs e)
    {
        var elegir = new OpenFileDialog { Filter = "Diseño|*.pdf;*.docx;*.doc;" + Imagenes };
        if (elegir.ShowDialog(this) != true) return;
        IsEnabled = false;
        try
        {
            var imagen = await Archivos.AbrirDiseno(elegir.FileName);
            definido = true;
            NombreFondo.Text = Path.GetFileName(elegir.FileName);
            Trabajo.UsarFondo(NombreFondo.Text, imagen);
            MostrarMedidas(Trabajo.AnchoMm, Trabajo.AltoMm);
            ReiniciarAjuste(null, null);
            Refrescar();
        }
        catch (Exception ex) { Error(ex is InvalidOperationException ? ex.Message :
            "No pude abrir el diseño. Intenta con un PDF de una página o una imagen.", ex); }
        finally { IsEnabled = true; }
    }

    private void SinFondo(object sender, RoutedEventArgs e)
    {
        definido = true;
        NombreFondo.Text = "Hojas ya impresas";
        Trabajo.UsarFondo(null, null);
        Solo.IsChecked = true;
        Refrescar();
    }

    private void Modo(object sender, RoutedEventArgs e)
    {
        Trabajo.UsarImpresionDeFondo(Completo.IsChecked == true);
        Refrescar();
    }

    private void Previsualizar()
    {
        ExplicarVista();
        var fila = paso == 2 ? null : Trabajo.Lista.Filas[actual];
        cajas.Clear();
        var visual = certificado.Dibujar(fila, paso != 4, out string problema,
            paso == 4 ? dx : 0, paso == 4 ? dy : 0, paso == 3 ? RegistrarCaja : null);
        DimensionarVista();
        if (paso == 3) visual = ConSeleccion(visual);
        if (paso == 4)
        {
            var contenedor = new ContainerVisual { Transform = new TranslateTransform(Unidades.MmADip(dx), Unidades.MmADip(dy)) };
            contenedor.Children.Add(visual);
            visual = contenedor;
        }
        Vista.Mostrar(visual, Trabajo.AnchoMm, Trabajo.AltoMm, null);
        Numero.Text = $"Ejemplo {actual + 1} de {seleccion.Length}   ·   Fila {Trabajo.Lista.Filas[actual].NumeroFila}" +
            (seleccion[actual] ? "" : " · Sin marcar");
        var mensajes = new List<string>();
        if (problema.Length > 0) mensajes.Add(problema);
        if (Trabajo.Fondo != null && paso == 2)
        {
            double x = Trabajo.Fondo.PixelWidth / Trabajo.AnchoMm;
            double y = Trabajo.Fondo.PixelHeight / Trabajo.AltoMm;
            if (Math.Abs(x / y - 1) > 0.01) mensajes.Add("El diseño se estirará para cubrir esta hoja.");
            if (Trabajo.ImprimirFondo && Math.Min(x, y) * 25.4 < 150) mensajes.Add("La imagen puede salir borrosa al imprimir.");
        }
        if (paso == 4) mensajes.Add(Trabajo.ImprimirFondo ? "Se imprimirá el diseño completo." : "Se imprimirá solo lo que añadiste, incluidas las imágenes.");
        Aviso.Text = string.Join("  ", mensajes);
    }

    private Point? origenColumna;

    private void InicioColumna(object sender, MouseButtonEventArgs e)
    {
        origenColumna = ItemsControl.ContainerFromElement(Columnas, e.OriginalSource as DependencyObject)
            is ListBoxItem ? e.GetPosition(Columnas) : null;
    }

    private void Arrastrar(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || Columnas.SelectedIndex < 0 || origenColumna == null) return;
        var distancia = e.GetPosition(Columnas) - origenColumna.Value;
        if (Math.Abs(distancia.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(distancia.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        origenColumna = null;
        DragDrop.DoDragDrop(Columnas, new DataObject("ColumnaExcel", Columnas.SelectedIndex), DragDropEffects.Copy);
    }

    private void Colocar(object sender, DragEventArgs e)
    {
        SobreHoja(sender, e);
        if (e.Effects == DragDropEffects.None) return;
        var p = Posicion(e.GetPosition(Vista));
        if (e.Data.GetData(DataFormats.FileDrop) is string[] archivos)
            InsertarImagenes(archivos, p);
        else if (e.Data.GetData("ColumnaExcel", false) is int i && i >= 0 && i < Columnas.Items.Count)
            AgregarColumna(i, p.X, p.Y);
    }


    private void Centrar(object sender, MouseButtonEventArgs e)
    {
        if (Columnas.SelectedIndex >= 0)
            AgregarColumna(Columnas.SelectedIndex, Trabajo.AnchoMm / 2, Trabajo.AltoMm / 2);
    }

    private void AgregarColumna(int i, double x, double y) =>
        Agregar(new Campo { Nombre = (string)Columnas.Items[i], Columnas = { i + 1 } }, x, y);

    private void Agregar(Campo campo, double x, double y, bool recordar = true)
    {
        if (recordar) RecordarHoja();
        if (campo.Imagen == null)
        {
            campo.Estilo.XMm = Math.Round(x, 1);
            campo.Estilo.YMm = Math.Round(y, 1);
            campo.Estilo.AnchoMaximoMm = Math.Min(140, Trabajo.AnchoMm * 0.9);
        }
        else
        {
            campo.Estilo.XMm = x;
            campo.Estilo.YMm = y;
            AjustarEnHoja(campo);
        }
        certificado.Campos.Add(campo);
        Campos.Items.Refresh();
        Campos.SelectedItem = campo;
        Vista.Focus();
        Refrescar();
    }

    private void Fijo(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Literal.Text)) return;
        Agregar(new Campo { Nombre = Literal.Text, Literal = Literal.Text }, Trabajo.AnchoMm / 2, Trabajo.AltoMm / 2);
        Literal.Clear();
    }

    private void Firma(object sender, RoutedEventArgs e)
    {
        var elegir = new OpenFileDialog { Filter = "Imagen|" + Imagenes, Multiselect = true };
        if (elegir.ShowDialog(this) == true)
            InsertarImagenes(elegir.FileNames, new Point(Trabajo.AnchoMm / 2, Trabajo.AltoMm / 2));
    }

    private void Unir(object sender, RoutedEventArgs e)
    {
        if (!(Campos.SelectedItem is Campo c) || c.Columnas.Count == 0 || Columnas.SelectedIndex < 0)
        {
            MessageBox.Show(this, "Selecciona una línea de Excel en la hoja y otra columna para unirlas.");
            return;
        }
        RecordarHoja();
        c.Columnas.Add(Columnas.SelectedIndex + 1);
        c.Nombre += " + " + Columnas.SelectedItem;
        Campos.Items.Refresh();
        Campos.SelectedItem = c;
        Refrescar();
    }

    private void Quitar(object sender, RoutedEventArgs e)
    {
        if (!(Campos.SelectedItem is Campo c) || c.Bloqueada) return;
        RecordarHoja();
        certificado.Campos.Remove(c);
        Campos.Items.Refresh();
        Campos.SelectedIndex = certificado.Campos.Count - 1;
        Refrescar();
    }

    private void Editar(object sender, SelectionChangedEventArgs e)
    {
        controlAnterior = null;
        Ver(Propiedades, Campos.SelectedItem != null);
        Eliminar.IsEnabled = Campos.SelectedItem is Campo activo && !activo.Bloqueada;
        Propiedades.IsEnabled = Eliminar.IsEnabled;
        AyudaTeclas.Text = Campos.SelectedItem is Campo seleccionado && seleccionado.Imagen != null
            ? seleccionado.Bloqueada ? "Posición bloqueada · Clic derecho para desbloquear"
                : "Arrastra una esquina para cambiar el tamaño · ↻ para girar · Clic derecho para más opciones"
            : "Flechas para mover 0,1 mm   ·   Mayús + flechas para 1 mm   ·   Supr para eliminar";
        if (Campos.SelectedItem is Campo campo) SinEventos(() => LeerEstilo(campo));
        if (!cargando && !restaurando && paso == 3) Previsualizar();
    }

    private void LeerEstilo(Campo c)
    {
        Negrita.IsChecked = c.Estilo.Negrita;
        Cursiva.IsChecked = c.Estilo.Cursiva;
        Subrayado.IsChecked = c.Estilo.Subrayado;
        Tinta.Text = c.Estilo.ColorHex;
        var t = c.Estilo;
        X.Text = t.XMm.ToString("0.###");
        Y.Text = t.YMm.ToString("0.###");
        Maximo.Text = t.AnchoMaximoMm?.ToString("0.###");
        Puntos.Text = t.TamanoPt.ToString();
        Fuente.SelectedItem = t.Fuente;
        Alineacion.SelectedItem = t.Anclaje;
        Obligatorio.IsChecked = c.Obligatorio;
        Ver(Tipografia, c.Imagen == null);
    }

    private void CambioEnVivo(object sender, RoutedEventArgs e)
    {
        if (sincronizando || cargando || restaurando || paso != 3 || Campos.SelectedItem == null) return;
        var estado = CapturarHoja();
        if (AplicarEstilo(false))
        {
            RecordarHoja(estado, sender as TextBox);
            Previsualizar();
        }
        else Aviso.Text = "Revisa la posición, el ancho, el tamaño y el color (#RRGGBB).";
    }

    private bool AplicarEstilo(bool avisar = true)
    {
        if (!(Campos.SelectedItem is Campo c) || c.Bloqueada) return true;
        if (!Util.Numero.TryLeer(X.Text, out double x) || !Util.Numero.TryLeer(Y.Text, out double y)
            || !Util.Numero.TryLeer(Maximo.Text, out double w) || !Util.Numero.TryLeer(Puntos.Text, out double pt)
            || !(w > 0 && w <= 1000 && x >= 0 && y >= 0 && x <= Trabajo.AnchoMm && y <= Trabajo.AltoMm
                && pt >= 1 && pt <= 300) || (c.Imagen == null && Fuente.SelectedItem == null)
            || !System.Text.RegularExpressions.Regex.IsMatch(Tinta.Text, "^#[a-fA-F0-9]{6}$"))
        {
            if (avisar) MessageBox.Show(this, "Revisa la posición, el ancho, el color y la fuente (1 a 300 puntos).");
            return false;
        }
        var t = c.Estilo;
        if (t.XMm.ToString("0.###") != X.Text) t.XMm = x;
        if (t.YMm.ToString("0.###") != Y.Text) t.YMm = y;
        if (t.AnchoMaximoMm?.ToString("0.###") != Maximo.Text) t.AnchoMaximoMm = w;
        t.Fuente = (string)Fuente.SelectedItem ?? t.Fuente;
        t.Negrita = Negrita.IsChecked == true;
        t.Cursiva = Cursiva.IsChecked == true;
        t.Subrayado = Subrayado.IsChecked == true;
        t.ColorHex = Tinta.Text;
        t.TamanoPt = pt;
        t.Anclaje = (Composicion.Anclaje)Alineacion.SelectedItem;
        c.Obligatorio = Obligatorio.IsChecked == true;
        return true;
    }
}
