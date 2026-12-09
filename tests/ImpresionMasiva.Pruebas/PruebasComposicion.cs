using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Composicion;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasComposicion
{
    private const string Largo = "María José De la Cruz";
    private const string Corto = "Ana Paz";

    [Fact]
    public void Arial14TieneUnAnchoRazonable()
    {
        double ancho = MedidorTexto.AnchoMm(Largo, "Arial", 14);
        Assert.InRange(ancho, 40, 70);
    }

    [Fact]
    public void ElAnchoNoDependeDeLaPantalla()
    {
        // En modo Ideal el ancho es proporcional al tamaño, salvo un redondeo interno de milésimas de mm.
        // En modo Display el redondeo a píxeles daría décimas de mm.
        double a14 = MedidorTexto.AnchoMm(Largo, "Arial", 14);
        double a28 = MedidorTexto.AnchoMm(Largo, "Arial", 28);
        Assert.InRange(System.Math.Abs(a14 * 2 - a28), 0, 0.02);
    }

    [Fact]
    public void AnclajeIzquierdaEmpiezaEnX()
    {
        var t = ComposicionTexto.Colocar(new ElementoTexto { XMm = 30, YMm = 95, TamanoPt = 14 }, Largo);
        Assert.Equal(30, t.IzquierdaMm, 6);
    }

    [Fact]
    public void AnclajeCentroCentraTextosDeDistintoLargo()
    {
        var elemento = new ElementoTexto { XMm = 105, YMm = 95, TamanoPt = 14, Anclaje = Anclaje.Centro };
        var corto = ComposicionTexto.Colocar(elemento, Corto);
        var largo = ComposicionTexto.Colocar(elemento, Largo);
        Assert.Equal(105, corto.IzquierdaMm + corto.AnchoMm / 2, 6);
        Assert.Equal(105, largo.IzquierdaMm + largo.AnchoMm / 2, 6);
        Assert.True(largo.AnchoMm > corto.AnchoMm);
    }

    [Fact]
    public void AnclajeDerechaTerminaEnX()
    {
        var t = ComposicionTexto.Colocar(new ElementoTexto { XMm = 180, YMm = 95, TamanoPt = 14, Anclaje = Anclaje.Derecha }, Largo);
        Assert.Equal(180, t.IzquierdaMm + t.AnchoMm, 6);
    }

    [Fact]
    public void ReduceLaLetraHastaQueEntra()
    {
        var elemento = new ElementoTexto { XMm = 30, YMm = 95, TamanoPt = 14, TamanoMinimoPt = 8, AnchoMaximoMm = 40 };
        var t = ComposicionTexto.Colocar(elemento, Largo);

        Assert.True(t.Entra);
        Assert.True(t.Reducido);
        Assert.InRange(t.TamanoPt, 8, 13.5);
        Assert.True(t.AnchoMm <= 40);
        Assert.True(MedidorTexto.AnchoMm(Largo, "Arial", t.TamanoPt + ComposicionTexto.PasoReduccionPt) > 40,
            "Con medio punto más no debería entrar: se reduce lo justo.");
    }

    [Fact]
    public void NoBajaDelTamanoMinimoYLaFilaQuedaPendiente()
    {
        var elemento = new ElementoTexto { XMm = 30, YMm = 95, TamanoPt = 14, TamanoMinimoPt = 8, AnchoMaximoMm = 5 };
        var t = ComposicionTexto.Colocar(elemento, Largo);

        Assert.False(t.Entra);
        Assert.Equal(8, t.TamanoPt);
    }

    [Fact]
    public void SinAnchoMaximoNoReduce()
    {
        var t = ComposicionTexto.Colocar(new ElementoTexto { XMm = 30, YMm = 95, TamanoPt = 14, TamanoMinimoPt = 8 }, Largo);
        Assert.True(t.Entra);
        Assert.False(t.Reducido);
        Assert.Equal(14, t.TamanoPt);
    }

    [Fact]
    public void AlReducirSigueApoyadoEnLaMismaLineaBase()
    {
        var completo = ComposicionTexto.Colocar(new ElementoTexto { XMm = 105, YMm = 95, TamanoPt = 14, Anclaje = Anclaje.Centro }, Corto);
        var reducido = ComposicionTexto.Colocar(new ElementoTexto
        {
            XMm = 105, YMm = 95, TamanoPt = 14, TamanoMinimoPt = 6, AnchoMaximoMm = 40, Anclaje = Anclaje.Centro,
        }, Largo);

        Assert.True(reducido.Reducido);
        Assert.Equal(95, completo.LineaBaseMm);
        Assert.Equal(95, reducido.LineaBaseMm);
        Assert.True(reducido.Caja.Arriba > completo.Caja.Arriba, "La letra más chica empieza más abajo: está apoyada en la misma línea.");
    }

    [Fact]
    public void LaCajaEncierraLaLineaBase()
    {
        var t = ComposicionTexto.Colocar(new ElementoTexto { XMm = 30, YMm = 95, TamanoPt = 14 }, Largo);
        Assert.True(t.Caja.Arriba < 95 && t.Caja.Abajo > 95);
        Assert.Equal(t.AnchoMm, t.Caja.Ancho, 6);
    }

    [Fact]
    public void TextoVacioEntraYNoOcupaAncho()
    {
        var t = ComposicionTexto.Colocar(new ElementoTexto { XMm = 30, YMm = 95, AnchoMaximoMm = 10 }, string.Empty);
        Assert.True(t.Entra);
        Assert.Equal(0, t.AnchoMm, 6);
    }

    [Fact]
    public void DetectaUnaFuenteQueNoEstaInstalada()
    {
        Assert.True(MedidorTexto.FuenteInstalada("Arial"));
        Assert.False(MedidorTexto.FuenteInstalada("Fuente Que No Existe 7391"));
        Assert.Equal("no está instalada", MedidorTexto.DerechosDeIncrustacion("Fuente Que No Existe 7391"));
    }

    [Fact]
    public void ConvierteUnidades()
    {
        Assert.Equal(96, Unidades.MmADip(25.4), 9);
        Assert.Equal(25.4, Unidades.DipAMm(96), 9);
        Assert.Equal(96, Unidades.PuntosADip(72), 9);
    }
}
