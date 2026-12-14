using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ImpresionMasiva.Composicion;
using ImpresionMasiva.Modelo;
using static ImpresionMasiva.Unidades;

namespace ImpresionMasiva;

public partial class VentanaPrincipal
{
    private readonly Dictionary<Campo, Rect> cajas = new();
    private double zoom = 1, escala = 1;
    private Campo arrastre;
    private Point inicio, origen;
    private double anchoOriginal;
    private int extremo;
    private double? guiaX, guiaY;

    private void IniciarEditor()
    {
        Unidad.ItemsSource = new[] { "mm", "cm" };
        Unidad.SelectedIndex = 0;
        Unidad.SelectionChanged += (_, _) =>
        {
            unidadMm = Unidad.SelectedIndex == 1 ? 10 : 1;
            MostrarMedidas(Trabajo.AnchoMm, Trabajo.AltoMm);
            ErrorPapel.Text = "";
        };
        Ancho.TextChanged += MedidaEditada;
        Alto.TextChanged += MedidaEditada;
        foreach (var control in new[] { X, Y, Maximo, Puntos, Tinta }) control.TextChanged += CambioEnVivo;
        Fuente.SelectionChanged += CambioEnVivo;
        Alineacion.SelectionChanged += CambioEnVivo;
        Negrita.Click += CambioEnVivo;
        Cursiva.Click += CambioEnVivo;
        Subrayado.Click += CambioEnVivo;
        Obligatorio.Click += CambioEnVivo;
        string[] colores = { "#000000", "#FFFFFF", "#455465", "#163E72", "#006BC2", "#006B51", "#A52337", "#79419F", "#A67926" };
        foreach (var hex in colores)
        {
            var boton = new Button
            {
                ToolTip = hex, Padding = new Thickness(0), MinWidth = 0, Margin = new Thickness(1),
                Content = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    Width = 16, Height = 16, CornerRadius = new CornerRadius(8) }
            };
            boton.Click += (_, _) => Tinta.Text = hex;
            Paleta.Children.Add(boton);
        }
        Eliminar.IsEnabled = false;
    }

    private void RegistrarCaja(Campo campo, RectMm caja) =>
        cajas[campo] = new Rect(caja.Izquierda, caja.Arriba, caja.Ancho, caja.Alto);

    private double Pixel => 1 / (escala * DipPorMm);
    private static Point Posicion(Point p) => new(DipAMm(p.X), DipAMm(p.Y));
    private static double Limitar(double n, double min, double max) => Math.Max(min, Math.Min(n, max));

    private void DimensionarVista()
    {
        var barras = zoom <= 1 ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        Lienzo.HorizontalScrollBarVisibility = barras;
        Lienzo.VerticalScrollBarVisibility = barras;
        if (Lienzo.ActualWidth <= 2 || Lienzo.ActualHeight <= 2) return;
        double w = MmADip(Trabajo.AnchoMm), h = MmADip(Trabajo.AltoMm);
        escala = Math.Min((Lienzo.ActualWidth - 2) / w, (Lienzo.ActualHeight - 2) / h) * zoom;
        Ampliacion.Width = w * escala;
        Ampliacion.Height = h * escala;
        Escala.Content = $"{zoom * 100:0} %";
    }

    private void Redimensionar(object sender, SizeChangedEventArgs e)
    {
        if (paso > 1 && Trabajo.TieneLista) Previsualizar();
    }

    private void CambiarZoom(double valor, Point? cursor = null)
    {
        var centro = cursor ?? new Point(Lienzo.ViewportWidth / 2, Lienzo.ViewportHeight / 2);
        var punto = Lienzo.TranslatePoint(centro, Vista);
        zoom = Limitar(valor, 1, 5);
        Previsualizar();
        Lienzo.UpdateLayout();
        Lienzo.ScrollToHorizontalOffset(punto.X * escala - centro.X);
        Lienzo.ScrollToVerticalOffset(punto.Y * escala - centro.Y);
    }

    private void Ampliar(object sender, RoutedEventArgs e) => CambiarZoom(zoom + 0.25);
    private void Reducir(object sender, RoutedEventArgs e) => CambiarZoom(zoom - 0.25);
    private void Encajar(object sender, RoutedEventArgs e) => CambiarZoom(1);
    private void Redibujar(object sender, RoutedEventArgs e) => Previsualizar();

    private void Rueda(object sender, MouseWheelEventArgs e)
    {
        if (paso != 3 || !Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
        CambiarZoom(zoom + Math.Sign(e.Delta) * 0.25, e.GetPosition(Lienzo));
        e.Handled = true;
    }

    private Rect MarcoCampo(Campo c)
    {
        var caja = cajas[c];
        if (c.Imagen != null) return caja;
        var t = c.Estilo;
        double ancho = t.AnchoMaximoMm.Value;
        double izquierda = t.XMm - ancho * Fraccion(t.Anclaje);
        return new Rect(izquierda, caja.Top, ancho, caja.Height);
    }

    private static double Fraccion(Anclaje a) => a == Anclaje.Centro ? 0.5 : a == Anclaje.Derecha ? 1 : 0;

    // Esta capa solo existe en el editor. Las páginas de impresión y XPS se componen sin ella.
    private Visual ConSeleccion(Visual pagina)
    {
        var grupo = new ContainerVisual();
        grupo.Children.Add(pagina);
        var capa = new DrawingVisual();
        grupo.Children.Add(capa);
        using var dc = capa.RenderOpen();
        dc.PushTransform(new ScaleTransform(DipPorMm, DipPorMm));
        var azul = new Pen(Brushes.DodgerBlue, Pixel * 1.5);
        var guia = new Pen(Brushes.DeepPink, Pixel) { DashStyle = DashStyles.Dash };
        if (Guias.IsChecked == true && Campos.SelectedItem is Campo)
        {
            double x = guiaX ?? Trabajo.AnchoMm / 2;
            double y = guiaY ?? Trabajo.AltoMm / 2;
            dc.PushOpacity(guiaX.HasValue ? 1 : 0.38);
            dc.DrawLine(guia, new Point(x, 0), new Point(x, Trabajo.AltoMm));
            dc.Pop();
            dc.PushOpacity(guiaY.HasValue ? 1 : 0.38);
            dc.DrawLine(guia, new Point(0, y), new Point(Trabajo.AnchoMm, y));
            dc.Pop();
        }
        if (Campos.SelectedItem is Campo campo && cajas.ContainsKey(campo))
        {
            var marco = MarcoCampo(campo);
            if (campo.Imagen != null) MarcoImagen(dc, campo, marco, azul);
            else
            {
                marco.Inflate(0, 3 * Pixel);
                dc.DrawRectangle(null, azul, marco);
                foreach (double x in new[] { marco.Left, marco.Right })
                    dc.DrawEllipse(Brushes.White, azul, new Point(x, marco.Top + marco.Height / 2), Pixel * 5, Pixel * 5);
            }
        }
        dc.Pop();
        return grupo;
    }

    private int Tirador(Point p)
    {
        if (!(Campos.SelectedItem is Campo c) || !cajas.ContainsKey(c)) return 0;
        var r = MarcoCampo(c);
        if (c.Imagen != null)
        {
            if (c.Bloqueada) return 0;
            var local = ImagenHoja.Rotar(p, Centro(r), -c.Giro);
            if ((local - MangoGiro(r, c.Giro)).Length <= Pixel * 9) return Girador;
            for (int i = 2; i <= 5; i++)
                if ((local - Esquina(r, i)).Length <= Math.Min(Pixel * 8, Math.Min(r.Width, r.Height) * 0.42))
                    return i;
            return 0;
        }
        if (Math.Abs(p.Y - r.Top - r.Height / 2) > Pixel * 9) return 0;
        if (Math.Abs(p.X - r.Left) < Pixel * 9) return -1;
        return Math.Abs(p.X - r.Right) < Pixel * 9 ? 1 : 0;
    }

    private Campo CampoEn(Point p)
    {
        for (int i = certificado.Campos.Count - 1; i >= 0; i--)
        {
            var campo = certificado.Campos[i];
            if (!cajas.TryGetValue(campo, out var caja)) continue;
            var local = campo.Imagen == null ? p : ImagenHoja.Rotar(p, Centro(caja), -campo.Giro);
            caja.Inflate(Pixel * 3, Pixel * 3);
            if (caja.Contains(local)) return campo;
        }
        return Campos.SelectedItem is Campo c && c.Imagen == null && cajas.ContainsKey(c) && MarcoCampo(c).Contains(p) ? c : null;
    }

    private void Pulsar(object sender, MouseButtonEventArgs e)
    {
        if (paso != 3) return;
        Vista.Focus();
        inicio = Posicion(e.GetPosition(Vista));
        extremo = Tirador(inicio);
        if (extremo == 0) Campos.SelectedItem = CampoEn(inicio);
        if (!(Campos.SelectedItem is Campo c) || c.Bloqueada) return;
        marcoInicial = MarcoCampo(c);
        giroInicial = c.Giro;
        origen = new Point(c.Estilo.XMm, c.Estilo.YMm);
        anchoOriginal = c.Estilo.AnchoMaximoMm.Value;
        if (Vista.CaptureMouse())
        {
            arrastre = c;
            antesDeMover = CapturarHoja();
        }
        e.Handled = true;
    }

    private double? Alinear(double valor, bool horizontal)
    {
        if (Guias.IsChecked != true || Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) return null;
        double? mejor = null;
        double distancia = 4 * Pixel;
        void Probar(double candidato)
        {
            double d = Math.Abs(valor - candidato);
            if (d > distancia) return;
            distancia = d;
            mejor = candidato;
        }
        Probar((horizontal ? Trabajo.AnchoMm : Trabajo.AltoMm) / 2);
        foreach (var c in certificado.Campos)
            if (c != arrastre) Probar(horizontal ? c.Estilo.XMm : c.Estilo.YMm);
        return mejor;
    }

    private void Desplazar(object sender, MouseEventArgs e)
    {
        if (paso != 3) return;
        Point p = Posicion(e.GetPosition(Vista));
        if (arrastre == null)
        {
            Vista.Cursor = Tirador(p) switch
            {
                Girador => Cursors.Hand,
                2 or 4 => Cursors.SizeNWSE,
                3 or 5 => Cursors.SizeNESW,
                0 => CampoEn(p) is Campo c && !c.Bloqueada ? Cursors.SizeAll : Cursors.Arrow,
                _ => Cursors.SizeWE
            };
            return;
        }
        if (e.LeftButton != MouseButtonState.Pressed) { Vista.ReleaseMouseCapture(); return; }
        ArrastrarHasta(p);
    }

    private void ArrastrarHasta(Point p)
    {
        var delta = p - inicio;
        var t = arrastre.Estilo;
        if (extremo == 0)
        {
            double x = origen.X + delta.X, y = origen.Y + delta.Y;
            guiaX = Alinear(x, true);
            guiaY = Alinear(y, false);
            t.XMm = Limitar(guiaX ?? x, 0, Trabajo.AnchoMm);
            t.YMm = Limitar(guiaY ?? y, 0, Trabajo.AltoMm);
        }
        else if (arrastre.Imagen != null) TransformarImagen(p);
        else
        {
            double f = Fraccion(t.Anclaje);
            double ancho = Limitar(anchoOriginal + extremo * delta.X, 1, 1000);
            double x = origen.X + (ancho - anchoOriginal) * (extremo == 1 ? f : f - 1);
            if (x < 0 || x > Trabajo.AnchoMm) return;
            t.AnchoMaximoMm = ancho;
            t.XMm = x;
        }
        if (arrastre.Imagen != null) AjustarEnHoja(arrastre);
        ActualizarPosicion(t);
    }

    private void ActualizarPosicion(ElementoTexto t)
    {
        SinEventos(() =>
        {
            X.Text = t.XMm.ToString("0.###");
            Y.Text = t.YMm.ToString("0.###");
            Maximo.Text = t.AnchoMaximoMm.Value.ToString("0.###");
        });
        Previsualizar();
    }

    private void Soltar(object sender, MouseButtonEventArgs e)
    {
        if (arrastre != null) Vista.ReleaseMouseCapture();
    }

    private void CancelarArrastre(object sender, MouseEventArgs e)
    {
        if (arrastre != null && antesDeMover != null &&
            (arrastre.Estilo.XMm != origen.X || arrastre.Estilo.YMm != origen.Y ||
             arrastre.Estilo.AnchoMaximoMm != anchoOriginal || arrastre.Giro != giroInicial))
            RecordarHoja(antesDeMover);
        antesDeMover = null;
        arrastre = null;
        guiaX = guiaY = null;
        if (paso == 3) Previsualizar();
    }

    private void TeclasHoja(object sender, KeyEventArgs e)
    {
        if (paso != 3 || arrastre != null || !(Campos.SelectedItem is Campo c)) return;
        if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control && c.Imagen != null)
        {
            Duplicar(c);
            e.Handled = true;
            return;
        }
        if (c.Bloqueada && e.Key != Key.Escape) return;
        if (!e.IsRepeat && e.Key is Key.Left or Key.Right or Key.Up or Key.Down) RecordarHoja();
        var t = c.Estilo;
        double pasoMm = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 1 : 0.1;
        switch (e.Key)
        {
            case Key.Delete: Quitar(sender, e); break;
            case Key.Left: t.XMm = Math.Max(0, t.XMm - pasoMm); break;
            case Key.Right: t.XMm = Math.Min(Trabajo.AnchoMm, t.XMm + pasoMm); break;
            case Key.Up: t.YMm = Math.Max(0, t.YMm - pasoMm); break;
            case Key.Down: t.YMm = Math.Min(Trabajo.AltoMm, t.YMm + pasoMm); break;
            case Key.Escape: Campos.SelectedItem = null; break;
            default: return;
        }
        e.Handled = true;
        if (e.Key != Key.Delete && e.Key != Key.Escape)
        {
            if (c.Imagen != null) AjustarEnHoja(c);
            ActualizarPosicion(t);
        }
    }
}
