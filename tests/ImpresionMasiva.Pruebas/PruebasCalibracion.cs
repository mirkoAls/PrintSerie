using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Calibracion;
using ImpresionMasiva.Nucleo.Composicion;
using ImpresionMasiva.Nucleo.Impresion;
using ImpresionMasiva.Nucleo.Util;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasCalibracion
{
    private static readonly DisenoCalibracion A4 = new DisenoCalibracion(210, 297);

    private static EntradaCalibracion Entrada(double ajusteX = 0, double ajusteY = 0, params (double X, double Y)[] medidas)
    {
        var entrada = new EntradaCalibracion
        {
            DisenoCruz1 = A4.Cruz1,
            DisenoCruz2 = A4.Cruz2,
            AjusteAplicadoXMm = ajusteX,
            AjusteAplicadoYMm = ajusteY,
        };
        foreach (var m in medidas)
        {
            entrada.MedidasCruz1.Add(new PuntoMm(m.X, m.Y));
        }

        return entrada;
    }

    [Fact]
    public void CalculaElAjusteConElPromedioDeTresHojas()
    {
        var r = CalculadoraCalibracion.Calcular(Entrada(0, 0, (32.0, 31.0), (32.2, 31.2), (31.8, 30.8)));

        Assert.Equal(-2.0, r.AjusteXMm, 9);
        Assert.Equal(-1.0, r.AjusteYMm, 9);
        Assert.Equal(2.0, r.CorrimientoXMm, 9);
        Assert.Equal(0.4, r.VariacionXMm, 9);
        Assert.Equal(0.4, r.VariacionYMm, 9);
        Assert.Equal(0.2, r.DesvioXMm, 9);
        Assert.False(r.ProblemaEscala);
    }

    [Fact]
    public void ConElAjusteYaAplicadoNoCambia()
    {
        var r = CalculadoraCalibracion.Calcular(Entrada(-2, -1, (30.0, 30.0), (30.0, 30.0), (30.0, 30.0)));

        Assert.Equal(-2.0, r.AjusteXMm, 9);
        Assert.Equal(-1.0, r.AjusteYMm, 9);
    }

    [Fact]
    public void ConUnAjusteAplicadoCorrigeSobreEl()
    {
        // Se imprimió con −2 y la cruz cayó en 29,5: hace falta medio milímetro más.
        var r = CalculadoraCalibracion.Calcular(Entrada(-2, 0, (29.5, 30.0)));
        Assert.Equal(-1.5, r.AjusteXMm, 9);
    }

    [Fact]
    public void LineaQueMide98AvisaDeEscalaYNoTocaElAjuste()
    {
        var entrada = Entrada(0, 0, (32.0, 30.0));
        entrada.MedidaLineaMm = 98;

        var r = CalculadoraCalibracion.Calcular(entrada);

        Assert.True(r.ProblemaEscala);
        Assert.Equal(-2.0, r.ErrorLineaMm.Value, 9);
        Assert.Equal(-2.0, r.AjusteXMm, 9);
        Assert.Contains(r.Avisos, a => a.Contains("escalando"));
    }

    [Fact]
    public void Cruz2DistintaDeLaCruz1AvisaDeEscalaOArrastre()
    {
        var entrada = Entrada(0, 0, (32.0, 30.0));
        entrada.MedidaCruz2 = new PuntoMm(A4.Cruz2.X + 3.5, A4.Cruz2.Y);

        var r = CalculadoraCalibracion.Calcular(entrada);

        Assert.True(r.ProblemaEscala);
        Assert.Equal(-1.5, r.DiferenciaCruz2XMm.Value, 9);
    }

    [Fact]
    public void Cruz2CoherenteNoAvisa()
    {
        var entrada = Entrada(0, 0, (32.0, 30.0));
        entrada.MedidaCruz2 = new PuntoMm(A4.Cruz2.X + 2.3, A4.Cruz2.Y + 0.2);
        entrada.MedidaLineaMm = 100.2;

        var r = CalculadoraCalibracion.Calcular(entrada);

        Assert.False(r.ProblemaEscala);
        Assert.Empty(r.Avisos);
    }

    [Fact]
    public void SinMedidasNoCalcula()
    {
        Assert.Throws<ArgumentException>(() => CalculadoraCalibracion.Calcular(Entrada()));
    }

    [Fact]
    public void PresupuestoCombinaConRaizDeSumaDeCuadrados()
    {
        Assert.Equal(1.0, PresupuestoTolerancia.Combinar(new[] { 0.5, 0.5, 0.5, 0.5 }), 9);
        Assert.Equal(5.0, PresupuestoTolerancia.Combinar(new[] { 3.0, 4.0 }), 9);
    }

    [Fact]
    public void DisenoDeLaHojaDeCalibracion()
    {
        Assert.Equal(30, A4.Cruz1.X);
        Assert.Equal(30, A4.Cruz1.Y);
        Assert.Equal(180, A4.Cruz2.X);
        Assert.Equal(267, A4.Cruz2.Y);
        Assert.Equal(55, A4.InicioLinea.X);
    }

    [Fact]
    public void ElAjusteSeAplicaComoDesplazamientoDeTodaLaPagina()
    {
        Sta.Ejecutar(() =>
        {
            var paginador = new PaginadorHojas(new Size(800, 1100), 3, _ => new DrawingVisual(), ajusteXMm: -2, ajusteYMm: 1);
            var pagina = paginador.GetPage(1);

            var contenedor = Assert.IsType<ContainerVisual>(pagina.Visual);
            var desplazamiento = Assert.IsType<TranslateTransform>(contenedor.Transform);

            // Diseño a 30 mm con ajuste de −2 mm sale a 28 mm.
            Assert.Equal(28, Unidades.DipAMm(Unidades.MmADip(30) + desplazamiento.X), 9);
            Assert.Equal(31, Unidades.DipAMm(Unidades.MmADip(30) + desplazamiento.Y), 9);
            Assert.Equal(3, paginador.PageCount);
            Assert.Same(DocumentPageMissing(), paginador.GetPage(3));
        });
    }

    [Fact]
    public void SinAjusteLaPaginaNoSeEnvuelve()
    {
        Sta.Ejecutar(() =>
        {
            var visual = new DrawingVisual();
            var paginador = new PaginadorHojas(new Size(800, 1100), 1, _ => visual);
            Assert.Same(visual, paginador.GetPage(0).Visual);
        });
    }

    [Fact]
    public void LaHojaDeCalibracionSeDibujaDentroDelPapel()
    {
        Sta.Ejecutar(() =>
        {
            var visual = HojaCalibracion.Crear(A4, 1, 3, new[] { "Impresora: prueba" });
            var limites = visual.ContentBounds;
            Assert.False(limites.IsEmpty);
            Assert.True(limites.Left >= 0 && limites.Top >= 0);
            Assert.True(limites.Right <= Unidades.MmADip(210) && limites.Bottom <= Unidades.MmADip(297));
        });
    }

    [Fact]
    public void AreaImprimibleNoSumaElAjuste()
    {
        var area = new AreaImprimible(new RectMm(4, 4, 202, 289));

        // Un elemento a 3 mm del borde queda fuera de un área que empieza a 4 mm, sea cual sea el ajuste.
        Assert.False(area.Contiene(new RectMm(3, 50, 40, 5)));
        Assert.True(area.Contiene(new RectMm(4, 50, 40, 5)));
        Assert.False(area.Contiene(new RectMm(170, 50, 40, 5)));
        Assert.Equal("izquierdo 4,0 · superior 4,0 · derecho 4,0 · inferior 4,0 mm",
            area.DescribirMargenes(210, 297).Replace('.', ','));
    }

    [Fact]
    public void AreaImprimibleDesdeDip()
    {
        var area = AreaImprimible.DesdeDip(Unidades.MmADip(4.2), Unidades.MmADip(5), Unidades.MmADip(200), Unidades.MmADip(280));
        Assert.Equal(4.2, area.Zona.Izquierda, 9);
        Assert.Equal(285, area.Zona.Abajo, 9);
    }

    [Theory]
    [InlineData("1,5", "es-PE", 1.5)]
    [InlineData("1.5", "es-PE", 1.5)]
    [InlineData("-2,25", "de-DE", -2.25)]
    [InlineData(" 30 ", "en-US", 30)]
    public void LeeNumerosConComaOPuntoEnCualquierCultura(string texto, string cultura, double esperado)
    {
        var anterior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultura);
            Assert.True(Numero.TryLeer(texto, out double valor));
            Assert.Equal(esperado, valor, 9);
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.000,5")]
    [InlineData("")]
    public void RechazaTextoQueNoEsUnaMedida(string texto)
    {
        Assert.False(Numero.TryLeer(texto, out _));
        Assert.Throws<FormatException>(() => Numero.Leer(texto, "Ajuste X"));
    }

    private static System.Windows.Documents.DocumentPage DocumentPageMissing() => System.Windows.Documents.DocumentPage.Missing;
}
