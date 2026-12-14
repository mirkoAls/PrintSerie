using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImpresionMasiva.Modelo;
using ImpresionMasiva.Datos;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasRecorrido
{
    [Fact]
    public void PapelConservaLosIndicesAnteriores()
    {
        var formatos = Impresion.Papel.Formatos;
        Assert.Same(Impresion.Papel.A4, formatos[0]);
        Assert.Same(Impresion.Papel.Carta, formatos[1]);
        Assert.True(formatos[2].EsPersonalizado);
        Assert.All(formatos, p => Assert.True(p.AnchoMm <= p.AltoMm));
        Assert.Equal(17, formatos.Count(p => !p.EsPersonalizado));
    }

    [Fact]
    public void ImpresionConEstiloSinAdornosDeEdicion() => Sta.Ejecutar(() =>
    {
        var c = new Certificado();
        var campo = new Campo { Literal = "Certificado" };
        campo.Estilo.XMm = 105;
        campo.Estilo.YMm = 100;
        campo.Estilo.Cursiva = campo.Estilo.Negrita = campo.Estilo.Subrayado = true;
        campo.Estilo.ColorHex = "#163E72";
        c.Campos.Add(campo);
        var fila = new FilaExcel(2, false, new[] { "Ana" });
        RectMm caja = default;
        c.Dibujar(fila, true, out _, registrarCaja: (_, r) => caja = r);
        var pagina = c.Dibujar(fila, false, out string error);
        Assert.Empty(error);
        Assert.True(caja.Ancho > 0);
        Assert.Equal(105, caja.Izquierda + caja.Ancho / 2, 4);
        Assert.Equal(0, VisualTreeHelper.GetChildrenCount(pagina));
        var dibujo = VisualTreeHelper.GetDrawing(pagina);
        System.Collections.Generic.IEnumerable<Drawing> Partes(Drawing item)
        {
            if (item is DrawingGroup grupo)
            {
                foreach (var hijo in grupo.Children.SelectMany(Partes)) yield return hijo;
            }
            else yield return item;
        }
        var texto = Assert.Single(Partes(dibujo).OfType<GlyphRunDrawing>());
        Assert.NotEmpty(Partes(dibujo).OfType<GeometryDrawing>());
        Assert.Equal("#FF163E72", texto.ForegroundBrush.ToString());
        Assert.True(texto.GlyphRun.GlyphTypeface.Weight == FontWeights.Bold);
        Assert.Equal(FontStyles.Italic, texto.GlyphRun.GlyphTypeface.Style);
        Assert.True(VisualTreeHelper.GetContentBounds(pagina).Top > Unidades.MmADip(80));
    });

    [Theory]
    [InlineData(15, 0)]
    [InlineData(16, 15)]
    public void TitulosEnLimite(int cantidad, int esperado)
    {
        var datos = new LecturaExcel
        {
            Filas = Enumerable.Range(1, cantidad).Select(i =>
                new FilaExcel(i, false, new[] { i == 15 ? "Nombre" : i.ToString() })).ToList()
        };
        Assert.Equal(esperado, DeteccionEncabezados.Detectar(datos));
    }

    [Fact]
    public void DatosObligatoriosYDesplazamiento() => Sta.Ejecutar(() =>
    {
        var c = new Certificado();
        var campo = new Campo { Nombre = "Persona", Columnas = { 1, 2 } };
        campo.Estilo.XMm = 100;
        campo.Estilo.YMm = 40;
        c.Campos.Add(campo);
        var persona = new FilaExcel(2, false, new[] { "Luz", "Ríos" });
        c.Dibujar(persona, false, out string correcto);
        Assert.Empty(correcto);
        c.Dibujar(persona, false, out string fuera, -100);
        Assert.Contains("Fuera", fuera);
        c.Dibujar(new FilaExcel(3, false, new[] { "Luz" }), false, out string falta);
        Assert.Contains("Falta", falta);
    });

    [Fact]
    public void ElFondoDeGuiaNoSeImprimeYSoloApareceAlElegirCompleto() => Sta.Ejecutar(() =>
    {
        var certificado = new Certificado();
        var fondo = BitmapSource.Create(20, 10, 96, 96, PixelFormats.Bgra32, null, new byte[800], 80);
        certificado.Trabajo.UsarFondo("ejemplo.png", fondo);
        Assert.True(certificado.Trabajo.Horizontal);
        var fila = new FilaExcel(2, false, new[] { "Ana" });
        Visual Pagina(bool guia) => certificado.Dibujar(fila, guia, out _);
        Assert.False(VisualTreeHelper.GetContentBounds(Pagina(true)).IsEmpty);
        Assert.True(VisualTreeHelper.GetContentBounds(Pagina(false)).IsEmpty);
        certificado.Trabajo.UsarImpresionDeFondo(true);
        Assert.False(VisualTreeHelper.GetContentBounds(Pagina(false)).IsEmpty);
        certificado.Trabajo.UsarFondo(null, null);
        Assert.False(certificado.Trabajo.ImprimirFondo);
    });

    [Fact]
    public void GuardarReemplazarYRecuperar() => Sta.Ejecutar(() =>
    {
        string ruta = Path.GetTempFileName();
        try
        {
            File.Delete(ruta);
            var imagen = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, new byte[16], 8);
            var b = new Borrador
            {
                Ancho = 210, Alto = 297, Fondo = Archivos.Codificar(imagen), Columnas = new[] { "Nombre" },
                Campos = new() { new Campo { Nombre = "Nombre", Columnas = { 1 } } },
                Filas = new() { new RegistroFila { Numero = 7, Oculta = true, Valores = new[] { "José" } } }
            };
            b.Campos[0].Estilo.Negrita = true;
            b.Campos[0].Estilo.Cursiva = true;
            b.Campos[0].Estilo.Subrayado = true;
            b.Campos[0].Estilo.ColorHex = "#163E72";
            Archivos.Guardar(ruta, b);
            b.Filas[0].Elegida = true;
            Archivos.Guardar(ruta, b);
            var copia = Archivos.Leer(ruta);
            Assert.True(copia.Filas[0].Elegida);
            Assert.True(copia.Filas[0].Oculta);
            Assert.Equal("José", copia.Filas[0].Valores[0]);
            Assert.Equal(1, copia.Campos[0].Columnas.Single());
            var t = copia.Campos[0].Estilo;
            Assert.True(t.Negrita && t.Cursiva && t.Subrayado);
            Assert.Equal("#163E72", t.ColorHex);
            Assert.Equal(2, Archivos.Decodificar(copia.Fondo).PixelWidth);
        }
        finally { File.Delete(ruta); }
    });

    [Fact]
    public async System.Threading.Tasks.Task PdfDeUnaPagina()
    {
        string ruta = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pdf");
        try
        {
            string pdf = "%PDF-1.4\n";
            string tabla = "xref\n0 4\n0000000000 65535 f \n";
            foreach (string objeto in new[] {
                "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj",
                "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj",
                "3 0 obj << /Type /Page /Parent 2 0 R /Resources << >> /MediaBox [0 0 144 72] >> endobj" })
            {
                tabla += $"{pdf.Length:D10} 00000 n \n";
                pdf += objeto + "\n";
            }
            File.WriteAllText(ruta, pdf + tabla + $"trailer << /Size 4 /Root 1 0 R >>\nstartxref\n{pdf.Length}\n%%EOF", Encoding.ASCII);
            var imagen = await Archivos.AbrirDiseno(ruta);
            Assert.Equal(600, imagen.PixelWidth);
            Assert.Equal(300, imagen.PixelHeight);
        }
        finally { File.Delete(ruta); }
    }
}
