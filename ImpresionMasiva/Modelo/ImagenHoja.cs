using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImpresionMasiva.Modelo;

public static class ImagenHoja
{
    public static RectMm Limites(RectMm caja, double giro)
    {
        double rad = giro * Math.PI / 180;
        double cos = Math.Abs(Math.Cos(rad)), sen = Math.Abs(Math.Sin(rad));
        double w = caja.Ancho * cos + caja.Alto * sen;
        double h = caja.Ancho * sen + caja.Alto * cos;
        return new RectMm(caja.Izquierda + (caja.Ancho - w) / 2, caja.Arriba + (caja.Alto - h) / 2, w, h);
    }

    public static Point Rotar(Point punto, Point centro, double grados)
    {
        var matriz = Matrix.Identity;
        matriz.RotateAt(grados, centro.X, centro.Y);
        return matriz.Transform(punto);
    }

    // Proyectar sobre la diagonal mantiene fija la esquina opuesta incluso con giro.
    public static Rect Escalar(Rect marco, Point esquina, Vector movimiento, double giro)
    {
        Point centro = new(marco.Left + marco.Width / 2, marco.Top + marco.Height / 2);
        var fija = Rotar(centro + (centro - esquina), centro, giro);
        var diagonal = Rotar(esquina, centro, giro) - fija;
        double factor = 1 + Vector.Multiply(movimiento, diagonal) / diagonal.LengthSquared;
        double ancho = Math.Min(1000, Math.Max(Math.Min(1, marco.Width), marco.Width * factor));
        factor = ancho / marco.Width;
        centro = fija + diagonal * (factor / 2);
        double alto = marco.Height * factor;
        return new Rect(centro.X - ancho / 2, centro.Y - alto / 2, ancho, alto);
    }

    public static BitmapSource Transparentar(BitmapSource origen)
    {
        var fuente = new FormatConvertedBitmap(origen, PixelFormats.Bgra32, null, 0);
        int paso = checked(fuente.PixelWidth * 4);
        var bytes = new byte[checked(paso * fuente.PixelHeight)];
        fuente.CopyPixels(bytes, paso, 0);
        for (int i = 0; i < bytes.Length; i += 4)
        {
            int minimo = Math.Min(bytes[i], Math.Min(bytes[i + 1], bytes[i + 2]));
            if (minimo > 200)
                bytes[i + 3] = (byte)(bytes[i + 3] * Math.Max(0, 245 - minimo) / 45);
        }
        var salida = BitmapSource.Create(fuente.PixelWidth, fuente.PixelHeight, 96, 96,
            PixelFormats.Bgra32, null, bytes, paso);
        salida.Freeze();
        return salida;
    }
}
