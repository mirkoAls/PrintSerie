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
    private int dx, dy;
    private bool buscando;
    private sealed class Persona
    {
        public string Nombre { get; set; }
        public bool Elegida { get; set; }
    }

    private void Anterior(object sender, RoutedEventArgs e) => RevisarFila(actual - 1);
    private void Posterior(object sender, RoutedEventArgs e) => RevisarFila(actual + 1);
    private void Revisar(object sender, SelectionChangedEventArgs e) => RevisarFila(Personas.SelectedIndex);

    private void RevisarFila(int i)
    {
        if (i < 0 || i >= seleccion.Length) return;
        actual = i;
        if (paso == 4)
        {
            Personas.SelectedIndex = i;
            Personas.ScrollIntoView(Personas.SelectedItem);
        }
        Refrescar();
    }

    private void PrepararSalida()
    {
        var personas = new List<Persona>();
        for (int i = 0; i < seleccion.Length; i++)
        {
            var fila = Trabajo.Lista.Filas[i];
            certificado.Dibujar(fila, false, out string error, dx, dy);
            string datos = string.Join(" ", fila.Valores.Where(s => !string.IsNullOrWhiteSpace(s)).Take(3));
            personas.Add(new Persona
            {
                Elegida = seleccion[i],
                Nombre = $"{i + 1}. {(fila.Oculta ? "(oculta) " : "")}{datos}" +
                    (error.Length > 0 ? "  ⚠ " + error : "")
            });
        }
        Personas.ItemsSource = personas;
        Personas.SelectedIndex = actual;
    }

    private void Marcar(object sender, RoutedEventArgs e)
    {
        var control = (CheckBox)sender;
        int i = Personas.Items.IndexOf(control.DataContext);
        seleccion[i] = control.IsChecked == true;
        RevisarFila(i);
    }

    private void Visibles(object sender, RoutedEventArgs e) => Seleccionar(0);
    private void Ninguna(object sender, RoutedEventArgs e) => Seleccionar(seleccion.Length);
    private void Desde(object sender, RoutedEventArgs e) => Seleccionar(actual);

    private void Seleccionar(int desde)
    {
        for (int i = 0; i < seleccion.Length; i++)
            seleccion[i] = i >= desde && !Trabajo.Lista.Filas[i].Oculta;
        PrepararSalida();
        Refrescar();
    }

    private async void CargarImpresoras()
    {
        if (buscando || Impresoras.Items.Count != 0) return;
        buscando = true;
        try
        {
            var lista = await HiloSta.Ejecutar(ServicioImpresion.ListarImpresoras);
            Impresoras.ItemsSource = lista.Nombres;
            Impresoras.SelectedItem = lista.Predeterminada;
            if (Impresoras.SelectedIndex < 0) Impresoras.SelectedIndex = 0;
            if (lista.Nombres.Count == 0) MessageBox.Show(this, "No hay impresoras disponibles en esta PC.");
        }
        catch (Exception ex) { Error("No pude consultar las impresoras de esta PC.", ex); }
        finally { buscando = false; Refrescar(); }
    }

    private async void ElegirImpresora(object sender, SelectionChangedEventArgs e)
    {
        string nombre = Impresoras.SelectedItem as string;
        Origen.Items.Clear();
        Origen.Items.Add("Elección automática");
        Origen.SelectedIndex = 0;
        Refrescar();
        if (nombre == null) return;
        try
        {
            var opciones = await HiloSta.Ejecutar(() => ServicioImpresion.LeerBandejas(nombre));
            if (nombre == (Impresoras.SelectedItem as string))
                foreach (var opcion in opciones) Origen.Items.Add(opcion);
        }
        catch (Exception ex) { Registro.Error("Origen del papel", ex); }
    }

    private void ReiniciarAjuste(object sender, SelectionChangedEventArgs e)
    {
        dx = dy = 0;
        Ajuste.Text = "Sin desplazamiento";
        if (paso == 4)
        {
            PrepararSalida();
            Refrescar();
        }
    }

    private void Mover(object sender, RoutedEventArgs e)
    {
        switch ((string)((Button)sender).Tag)
        {
            case "0": dx--; break;
            case "1": dx++; break;
            case "2": dy--; break;
            case "3": dy++; break;
        }
        Ajuste.Text = $"{Math.Abs(dx)} mm hacia la {(dx < 0 ? "izquierda" : "derecha")}   ·   {Math.Abs(dy)} mm {(dy < 0 ? "arriba" : "abajo")}";
        PrepararSalida();
        Refrescar();
    }

    private void Prueba(object sender, RoutedEventArgs e) => Imprimir(true);

    private void Imprimir(bool prueba)
    {
        if (!(Impresoras.SelectedItem is string impresora)) return;
        var indices = prueba ? new[] { actual } : Enumerable.Range(0, seleccion.Length).Where(i => seleccion[i]).ToArray();
        if (indices.Length == 0) return;
        var perfil = new PerfilImpresion
        {
            Impresora = impresora, Papel = Trabajo.Papel, Horizontal = Trabajo.Horizontal,
            Bandeja = Origen.SelectedItem as OpcionBandeja, AjusteXMm = dx, AjusteYMm = dy
        };
        bool enviando = false;
        try
        {
            foreach (int i in indices)
            {
                certificado.Dibujar(Trabajo.Lista.Filas[i], false, out string error, dx, dy);
                if (error.Length == 0) continue;
                RevisarFila(i);
                MessageBox.Show(this, $"Certificado {i + 1} · {error}. Corrígelo o quita la marca antes de imprimir.");
                return;
            }
            if (ServicioImpresion.Comprobar(perfil).TieneProblemas)
            {
                MessageBox.Show(this, "La impresora no aceptó el tamaño, la orientación o el origen del papel. Revisa esas opciones.");
                return;
            }
            string descripcion = prueba ? $"Prueba del certificado {actual + 1}" : $"{indices.Length} certificados";
            string modo = Trabajo.ImprimirFondo ? "Diseño completo" : "Solo lo que añadí";
            if (MessageBox.Show(this, $"{descripcion} · {modo}\n{impresora} · {Trabajo.Papel}\n¿Enviar a imprimir?",
                Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            Visual Dibujar(int pagina) => certificado.Dibujar(Trabajo.Lista.Filas[indices[pagina]], false, out _);
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Impresión masiva", "Impresiones");
            Directory.CreateDirectory(dir);
            string ruta = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.xps");
            var tamano = new Size(Unidades.MmADip(Trabajo.AnchoMm), Unidades.MmADip(Trabajo.AltoMm));
            ArchivoXps.Guardar(ruta, new PaginadorHojas(tamano, indices.Length, Dibujar, dx, dy));
            Registro.Escribir("Preparado", ruta + " · Filas " + string.Join(",", indices.Select(i => Trabajo.Lista.Filas[i].NumeroFila)));
            enviando = true;
            ServicioImpresion.Imprimir(perfil, indices.Length, Dibujar, descripcion);
            Registro.Escribir("Enviado", ruta);
            MessageBox.Show(this, "Enviado a la impresora. Comprueba las hojas antes de continuar.\nCopia guardada en " + ruta);
        }
        catch (Exception ex) { Error(enviando ? "Comprueba qué hojas salieron antes de volver a imprimir." :
            "No pude preparar la impresión. No se enviaron hojas.", ex); }
    }

    private void Guardar(object sender, RoutedEventArgs e)
    {
        if (paso == 3 && !AplicarEstilo() || paso == 2 && !DefinirPapel()) return;
        var dialogo = new SaveFileDialog { FileName = "trabajo.json", Filter = "Trabajo|*.json" };
        if (dialogo.ShowDialog(this) != true) return;
        try
        {
            var lista = Trabajo.Lista;
            Archivos.Guardar(dialogo.FileName, new Borrador
            {
                Hoja = lista.Hoja, Titulos = lista.FilaEncabezados,
                Columnas = Columnas.Items.Cast<string>().ToArray(),
                Filas = lista.Filas.Select((f, i) => new RegistroFila
                {
                    Numero = f.NumeroFila, Oculta = f.Oculta, Elegida = seleccion[i], Valores = f.Valores.ToArray(), Revisar = f.Revisar
                }).ToList(),
                Campos = certificado.Campos, Fondo = Archivos.Codificar(Trabajo.Fondo),
                Nombre = definido ? NombreFondo.Text : null, Formato = Formato.SelectedIndex,
                Ancho = Trabajo.Papel.AnchoMm, Alto = Trabajo.Papel.AltoMm,
                Horizontal = Trabajo.Horizontal, Completo = Trabajo.ImprimirFondo
            });
        }
        catch (Exception ex) { Error("No pude guardar el trabajo.", ex); }
    }

    private void Abrir(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog { Filter = "Trabajo|*.json" };
        if (dialogo.ShowDialog(this) != true || !Reemplazar()) return;
        try
        {
            var b = Archivos.Leer(dialogo.FileName);
            cargando = true;
            Establecer(new LecturaExcel
            {
                Archivo = dialogo.FileName, Hoja = b.Hoja, FilaEncabezados = b.Titulos,
                CantidadColumnas = b.Columnas.Length, Encabezados = b.Columnas,
                Filas = b.Filas.Select(f => new FilaExcel(f.Numero, f.Oculta, f.Valores, f.Revisar)).ToList()
            }, b);
            Ver(Hojas, false);
        }
        catch (Exception ex) { Error("No pude abrir ese trabajo. Elige un archivo guardado con este programa.", ex); }
        finally { cargando = false; }
    }
}
