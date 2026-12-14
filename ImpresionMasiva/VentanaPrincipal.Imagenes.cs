using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ImpresionMasiva.Modelo;

namespace ImpresionMasiva;

public partial class VentanaPrincipal
{
    private double giroInicial;
    private Rect marcoInicial;
    private const int Girador = 6;

    private static bool EsImagen(string ruta) => Imagenes.Split(';').Any(p =>
        p.Substring(1).Equals(Path.GetExtension(ruta), StringComparison.OrdinalIgnoreCase));

    private void SobreHoja(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = paso == 3 && (e.AllowedEffects & DragDropEffects.Copy) != 0 &&
            (e.Data.GetDataPresent("ColumnaExcel", false) ||
             e.Data.GetData(DataFormats.FileDrop) is string[] archivos && archivos.Any(EsImagen))
            ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void InsertarImagenes(string[] archivos, Point p)
    {
        var fallos = new List<string>();
        int n = 0;
        foreach (string ruta in archivos)
        {
            try
            {
                if (!EsImagen(ruta)) { fallos.Add(Path.GetFileName(ruta)); continue; }
                using var stream = File.OpenRead(ruta);
                var bitmap = Archivos.LeerImagen(stream);
                var campo = new Campo { Nombre = Path.GetFileName(ruta), Imagen = Archivos.Codificar(bitmap) };
                campo.Estilo.AnchoMaximoMm = Math.Min(35, Math.Min(Trabajo.AnchoMm * 0.8,
                    Trabajo.AltoMm * 0.8 * bitmap.PixelWidth / bitmap.PixelHeight));
                double sentidoX = p.X > Trabajo.AnchoMm / 2 ? -1 : 1;
                double sentidoY = p.Y > Trabajo.AltoMm / 2 ? -1 : 1;
                Agregar(campo, p.X + sentidoX * (n % 4) * 39, p.Y + sentidoY * (n / 4 * 35 + n % 4 * 4), n == 0);
                n++;
            }
            catch (Exception ex)
            {
                Util.Registro.Error("Insertar imagen", ex);
                fallos.Add(Path.GetFileName(ruta));
            }
        }
        if (fallos.Count > 0) MessageBox.Show(this, "No pude abrir estos archivos. Usa PNG, JPG, BMP o TIFF.\n" +
            string.Join("\n", fallos), Title);
    }

    private void AjustarEnHoja(Campo campo)
    {
        var t = campo.Estilo;
        var imagen = campo.ObtenerImagen();
        double w = t.AnchoMaximoMm.Value;
        var caja = ImagenHoja.Limites(new RectMm(0, 0, w, w * imagen.PixelHeight / imagen.PixelWidth), campo.Giro);
        if (caja.Ancho <= Trabajo.AnchoMm)
            t.XMm = Limitar(t.XMm, caja.Ancho / 2, Trabajo.AnchoMm - caja.Ancho / 2);
        if (caja.Alto <= Trabajo.AltoMm)
            t.YMm = Limitar(t.YMm, caja.Alto / 2, Trabajo.AltoMm - caja.Alto / 2);
    }

    private void Duplicar(Campo c)
    {
        var copia = new Campo { Nombre = c.Nombre + " (copia)", Imagen = c.Imagen, Giro = c.Giro, QuitarBlanco = c.QuitarBlanco };
        copia.Estilo.AnchoMaximoMm = c.Estilo.AnchoMaximoMm;
        Agregar(copia, c.Estilo.XMm + (c.Estilo.XMm > Trabajo.AnchoMm / 2 ? -6 : 6),
            c.Estilo.YMm + (c.Estilo.YMm > Trabajo.AltoMm / 2 ? -6 : 6));
    }

    private void MenuImagen(object sender, MouseButtonEventArgs e)
    {
        if (paso != 3 || arrastre != null) return;
        var c = CampoEn(Posicion(e.GetPosition(Vista)));
        if (c?.Imagen == null) return;
        e.Handled = true;
        Campos.SelectedItem = c;
        var menu = new ContextMenu { PlacementTarget = Vista };
        void Opcion(string nombre, Action accion, bool activa = true, bool recordar = true)
        {
            var item = new MenuItem { Header = nombre, IsEnabled = activa };
            item.Click += (_, _) =>
            {
                if (recordar) RecordarHoja();
                accion();
                Editar(null, null);
                Vista.Focus();
            };
            menu.Items.Add(item);
        }
        Opcion(c.Bloqueada ? "Desbloquear posición" : "Bloquear posición", () => c.Bloqueada = !c.Bloqueada);
        Opcion(c.QuitarBlanco ? "Restaurar fondo blanco" : "Quitar fondo blanco", () => c.QuitarBlanco = !c.QuitarBlanco);
        Opcion("Restablecer giro", () => { c.Giro = 0; AjustarEnHoja(c); }, !c.Bloqueada && c.Giro != 0);
        menu.Items.Add(new Separator());
        Opcion("Traer al frente", () => CambiarCapa(c, true), certificado.Campos.Last() != c);
        Opcion("Enviar al fondo", () => CambiarCapa(c, false), certificado.Campos.First() != c);
        Opcion("Duplicar    Ctrl+D", () => Duplicar(c), recordar: false);
        Opcion("Eliminar    Supr", () => Quitar(null, null), !c.Bloqueada, recordar: false);
        menu.IsOpen = true;
    }

    private void CambiarCapa(Campo c, bool delante)
    {
        certificado.Campos.Remove(c);
        certificado.Campos.Insert(delante ? certificado.Campos.Count : 0, c);
        Campos.Items.Refresh();
        Campos.SelectedItem = c;
        Refrescar();
    }

    private static Point Centro(Rect r) => new(r.Left + r.Width / 2, r.Top + r.Height / 2);
    private static Point Esquina(Rect r, int i) => i switch
    {
        2 => r.TopLeft, 3 => r.TopRight, 4 => r.BottomRight, _ => r.BottomLeft
    };

    private Point MangoGiro(Rect r, double giro)
    {
        var centro = Centro(r);
        var arriba = new Point(centro.X, r.Top - Pixel * 24);
        var p = ImagenHoja.Rotar(arriba, centro, giro);
        if (p.X >= 0 && p.Y >= 0 && p.X <= Trabajo.AnchoMm && p.Y <= Trabajo.AltoMm) return arriba;
        return new Point(centro.X, r.Bottom + Pixel * 24);
    }

    private void MarcoImagen(DrawingContext dc, Campo c, Rect r, Pen borde)
    {
        var centro = Centro(r);
        dc.PushTransform(new RotateTransform(c.Giro, centro.X, centro.Y));
        dc.DrawRectangle(null, borde, r);
        if (!c.Bloqueada)
        {
            var giro = MangoGiro(r, c.Giro);
            dc.DrawLine(borde, new Point(centro.X, giro.Y < r.Top ? r.Top : r.Bottom), giro);
            dc.DrawEllipse(Brushes.DodgerBlue, new Pen(Brushes.White, Pixel), giro, 6 * Pixel, 6 * Pixel);
            for (int i = 2; i <= 5; i++)
                dc.DrawEllipse(Brushes.White, borde, Esquina(r, i), 5 * Pixel, 5 * Pixel);
        }
        dc.Pop();
    }

    private void TransformarImagen(Point p)
    {
        var t = arrastre.Estilo;
        if (extremo == Girador)
        {
            if ((p - origen).Length < Pixel * 2) return;
            double grados = giroInicial + Vector.AngleBetween(inicio - origen, p - origen);
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) grados = Math.Round(grados / 15) * 15;
            arrastre.Giro = Math.Round(grados % 360, 2);
        }
        else
        {
            var r = ImagenHoja.Escalar(marcoInicial, Esquina(marcoInicial, extremo), p - inicio, giroInicial);
            var limites = ImagenHoja.Limites(new RectMm(r.Left, r.Top, r.Width, r.Height), giroInicial);
            if (limites.Ancho > Trabajo.AnchoMm || limites.Alto > Trabajo.AltoMm) return;
            t.XMm = Centro(r).X;
            t.YMm = Centro(r).Y;
            t.AnchoMaximoMm = r.Width;
        }
    }
}
