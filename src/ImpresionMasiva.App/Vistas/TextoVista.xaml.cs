using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ImpresionMasiva.App.Controles;
using ImpresionMasiva.App.Fase0;
using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Composicion;
using ImpresionMasiva.Nucleo.Impresion;
using ImpresionMasiva.Nucleo.Util;
using Microsoft.Win32;

namespace ImpresionMasiva.App.Vistas;

public partial class TextoVista : UserControl
{
    private PerfilControl perfil;

    public TextoVista()
    {
        InitializeComponent();
        Fuente.ItemsSource = Fonts.SystemFontFamilies.Select(f => f.Source).OrderBy(n => n).ToList();
        Fuente.Text = "Arial";
        Loaded += (_, __) => Actualizar();
    }

    public PerfilControl Perfil
    {
        get => perfil;
        set
        {
            if (perfil != null)
            {
                perfil.Cambiado -= AlCambiarPerfil;
            }

            perfil = value;
            if (perfil != null)
            {
                perfil.Cambiado += AlCambiarPerfil;
            }
        }
    }

    private void AlCambiarPerfil(object sender, EventArgs e) => Actualizar();

    private void AlCambiar(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            Actualizar();
        }
    }

    private void Actualizar()
    {
        if (!LeerParametros(out var p, out string error))
        {
            Medicion.Text = error;
            return;
        }

        var m = HojaPruebaTexto.Medir(p);
        var lineas = new List<string>();
        if (!MedidorTexto.FuenteInstalada(p.Fuente))
        {
            lineas.Add($"La fuente «{p.Fuente}» no está instalada: WPF usaría otra en su lugar. Elegir una instalada.");
        }

        lineas.Add($"Ancho calculado a {p.TamanoPt:0.#} pt: {m.Completo.AnchoMm:0.000} mm.");
        lineas.Add(m.ConAncho.Entra
            ? $"Con ancho máximo de {p.AnchoMaximoMm:0.#} mm: {(m.ConAncho.Reducido ? $"se reduce a {m.ConAncho.TamanoPt:0.#} pt" : "entra sin reducir")}, ancho {m.ConAncho.AnchoMm:0.000} mm."
            : $"Con ancho máximo de {p.AnchoMaximoMm:0.#} mm: no entra ni a {m.ConAncho.TamanoPt:0.#} pt. La fila quedaría pendiente.");
        Medicion.Text = string.Join(Environment.NewLine, lineas);

        var (ancho, alto) = Perfil?.MedidasPagina() ?? (Papel.A4.AnchoMm, Papel.A4.AltoMm);
        Visor.Mostrar(HojaPruebaTexto.Crear(p, ancho, alto, NombreImpresora()), ancho, alto, Perfil?.UltimoEstado?.Area);
    }

    private async void AlImprimir(object sender, RoutedEventArgs e)
    {
        var ventana = Window.GetWindow(this);
        if (!LeerParametros(out var p, out string error))
        {
            Medicion.Text = error;
            return;
        }

        if (Perfil == null)
        {
            return;
        }

        PerfilImpresion perfilImpresion;
        try
        {
            perfilImpresion = Perfil.ObtenerPerfil();
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is InvalidOperationException)
        {
            Dialogos.Error(ventana, "Revisar el perfil de impresión", ex);
            return;
        }

        BotonImprimir.IsEnabled = false;
        try
        {
            if (!await Dialogos.ConfirmarPerfilAsync(Perfil, perfilImpresion, ventana))
            {
                return;
            }

            double anchoCalculado = HojaPruebaTexto.Medir(p).Completo.AnchoMm;
            ServicioImpresion.Imprimir(perfilImpresion, 1,
                _ => HojaPruebaTexto.Crear(p, perfilImpresion.AnchoPaginaMm, perfilImpresion.AltoPaginaMm, perfilImpresion.Impresora),
                $"Prueba T2 · {p.Fuente} {p.TamanoPt:0.#} pt · ancho calculado {anchoCalculado:0.000} mm");
            Medicion.Text += $"{Environment.NewLine}{Environment.NewLine}Hoja enviada a {perfilImpresion.Impresora}.";
        }
        catch (Exception ex)
        {
            Registro.Error("Imprimir prueba T2", ex);
            Dialogos.Error(ventana, "No se pudo imprimir", ex);
        }
        finally
        {
            BotonImprimir.IsEnabled = true;
        }
    }

    private void AlGuardarXps(object sender, RoutedEventArgs e)
    {
        if (!LeerParametros(out var p, out string error))
        {
            ResultadoXps.Text = error;
            return;
        }

        var dialogo = new SaveFileDialog
        {
            Filter = "Documento XPS (*.xps)|*.xps",
            FileName = $"prueba-T2-{Environment.MachineName}.xps",
        };
        if (dialogo.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        var (ancho, alto) = Perfil?.MedidasPagina() ?? (Papel.A4.AnchoMm, Papel.A4.AltoMm);
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var tamano = new Size(Unidades.MmADip(ancho), Unidades.MmADip(alto));
            ArchivoXps.Guardar(dialogo.FileName, new PaginadorHojas(tamano, 1, _ => HojaPruebaTexto.Crear(p, ancho, alto, "Archivo XPS")));
            var partes = ArchivoXps.PartesDeFuente(dialogo.FileName);

            var usadas = new[] { "Arial", p.Fuente }.Concat(p.FuentesXps).Distinct(StringComparer.OrdinalIgnoreCase);
            var lineas = new List<string>
            {
                $"XPS guardado en {dialogo.FileName}.",
                $"Fuentes incrustadas en el archivo: {partes.Count}.",
            };
            lineas.AddRange(usadas.Select(f => $"· {f}: {MedidorTexto.DerechosDeIncrustacion(f)}"));
            lineas.Add("Falta abrirlo en una estación que no tenga esas fuentes y comprobar que se ve igual.");
            ResultadoXps.Text = string.Join(Environment.NewLine, lineas);
            Registro.Escribir("T2", $"XPS {dialogo.FileName} · {partes.Count} fuentes incrustadas");
        }
        catch (Exception ex)
        {
            Registro.Error("Guardar XPS de prueba", ex);
            ResultadoXps.Text = "No se pudo guardar el XPS: " + ex.Message;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private bool LeerParametros(out ParametrosPruebaTexto parametros, out string error)
    {
        parametros = null;
        error = null;
        if (!Numero.TryLeer(Tamano.Text, out double tamano) || tamano <= 0 || tamano > 500)
        {
            error = "El tamaño debe ser un número entre 0 y 500 pt.";
            return false;
        }

        if (!Numero.TryLeer(TamanoMinimo.Text, out double minimo) || minimo <= 0 || minimo > tamano)
        {
            error = "El tamaño mínimo debe ser mayor que 0 y no puede superar el tamaño.";
            return false;
        }

        if (!Numero.TryLeer(AnchoMaximo.Text, out double anchoMaximo) || anchoMaximo <= 0)
        {
            error = "El ancho máximo debe ser un número mayor que 0.";
            return false;
        }

        string fuente = (Fuente.Text ?? string.Empty).Trim();
        if (fuente.Length == 0)
        {
            error = "Elegir una fuente.";
            return false;
        }

        parametros = new ParametrosPruebaTexto
        {
            Texto = Texto.Text,
            Fuente = fuente,
            TamanoPt = tamano,
            TamanoMinimoPt = minimo,
            AnchoMaximoMm = anchoMaximo,
            FuentesXps = FuentesXps.Text.Split(',').Select(f => f.Trim()).Where(f => f.Length > 0).ToList(),
        };
        return true;
    }

    private string NombreImpresora()
    {
        try
        {
            return Perfil?.ObtenerPerfil().Impresora ?? "Sin impresora";
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is InvalidOperationException)
        {
            return "Sin impresora";
        }
    }
}
