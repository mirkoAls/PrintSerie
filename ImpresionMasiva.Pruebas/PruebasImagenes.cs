using System;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImpresionMasiva.Datos;
using ImpresionMasiva.Impresion;
using ImpresionMasiva.Modelo;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasImagenes
{
    private static BitmapSource Muestra() => BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null,
        new byte[] { 255,255,255,255, 10,15,30,128 }, 8);

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(-90)]
    [InlineData(175)]
    public void EscalarConservaProporcionYEsquinaOpuesta(double giro)
    {
        var marco = new Rect(25, 45, 60, 20);
        var centro = new Point(55, 55);
        var fijo = ImagenHoja.Rotar(marco.TopLeft, centro, giro);
        var nuevo = ImagenHoja.Escalar(marco, marco.BottomRight, new Vector(12, 7), giro);
        var centroNuevo = new Point(nuevo.Left + nuevo.Width / 2, nuevo.Top + nuevo.Height / 2);
        Assert.Equal(3, nuevo.Width / nuevo.Height, 7);
        Assert.True((fijo - ImagenHoja.Rotar(nuevo.TopLeft, centroNuevo, giro)).Length < 0.00001);
    }

    [Fact]
    public void QuitarBlancoConservaTintaYSePuedeRevertir() => Sta.Ejecutar(() =>
    {
        var campo = new Campo { Imagen = Archivos.Codificar(Muestra()), QuitarBlanco = true };
        var bytes = new byte[8];
        campo.ObtenerImagen().CopyPixels(bytes, 8, 0);
        Assert.Equal(0, bytes[3]);
        Assert.Equal(128, bytes[7]);
        campo.QuitarBlanco = false;
        campo.ObtenerImagen().CopyPixels(bytes, 8, 0);
        Assert.Equal(255, bytes[3]);
    });

    [Fact]
    public void ImpresionSinFondoIncluyeImagenGiradaYCompruebaBordes() => Sta.Ejecutar(() =>
    {
        var c = new Certificado();
        c.Trabajo.UsarFondo("guia", Muestra());
        var campo = new Campo { Imagen = Archivos.Codificar(Muestra()), Giro = 90, Nombre = "Logo" };
        campo.Estilo.XMm = 55;
        campo.Estilo.YMm = 40;
        campo.Estilo.AnchoMaximoMm = 40;
        c.Campos.Add(campo);
        var fila = new FilaExcel(1, false, new[] { "Ana" });
        var pagina = c.Dibujar(fila, false, out string error);
        Assert.Empty(error);
        var limites = VisualTreeHelper.GetContentBounds(pagina);
        Assert.Equal(20, Unidades.DipAMm(limites.Width), 5);
        Assert.Equal(40, Unidades.DipAMm(limites.Height), 5);
        string ruta = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xps");
        try
        {
            ArchivoXps.Guardar(ruta, new PaginadorHojas(new Size(1100, 800), 1, _ => pagina));
            using var paquete = Package.Open(ruta, FileMode.Open, FileAccess.Read);
            Assert.Contains(paquete.GetParts(), p => p.ContentType.StartsWith("image/"));
        }
        finally { File.Delete(ruta); }
        campo.Estilo.YMm = 13;
        c.Dibujar(fila, false, out string problema);
        Assert.Contains("Fuera", problema);
    });

    [Fact]
    public void GuardadoIncluyeLogoPosicionYBloqueo() => Sta.Ejecutar(() =>
    {
        string ruta = Path.GetTempFileName();
        try
        {
            var campo = new Campo { Imagen = Archivos.Codificar(Muestra()), Giro = 15, Bloqueada = true, QuitarBlanco = true };
            campo.Estilo.XMm = 62;
            Archivos.Guardar(ruta, new Borrador
            {
                Ancho = 210, Alto = 297, Columnas = new[] { "Nombre" },
                Campos = new() { campo }, Filas = new() { new RegistroFila { Numero = 1, Valores = new[] { "Ana" } } }
            });
            var copia = Archivos.Leer(ruta).Campos.Single();
            Assert.True(copia.Bloqueada && copia.QuitarBlanco);
            Assert.Equal(15, copia.Giro);
            Assert.Equal(62, copia.Estilo.XMm);
            Assert.Equal(campo.Imagen, copia.Imagen);
        }
        finally { File.Delete(ruta); }
    });
}
