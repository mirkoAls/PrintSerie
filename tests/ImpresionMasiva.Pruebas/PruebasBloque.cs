using System.Collections.Generic;
using ImpresionMasiva.Nucleo.Composicion;
using ImpresionMasiva.Nucleo.Datos;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasBloque
{
    private static string Valor(Dictionary<int, string> fila, int columna) =>
        fila.TryGetValue(columna, out var v) ? v : string.Empty;

    [Fact]
    public void ImprimeEnElOrdenDeLaPlantillaNoDelExcel()
    {
        var fila = new Dictionary<int, string> { [1] = "María José", [2] = "De la Cruz", [3] = "Dra." };
        var partes = new[] { ParteBloque.DeColumna(3), ParteBloque.DeColumna(1), ParteBloque.DeColumna(2) };

        var r = ComposicionBloque.Componer(partes, c => Valor(fila, c));

        Assert.Equal("Dra. María José De la Cruz", r.Texto);
        Assert.True(r.Completo);
    }

    [Fact]
    public void ElCargoOpcionalVacioNoDejaLaComa()
    {
        var partes = new[] { ParteBloque.DeColumna(3, ", "), ParteBloque.DeColumna(1), ParteBloque.DeColumna(2) };
        var conCargo = new Dictionary<int, string> { [1] = "María José", [2] = "De la Cruz", [3] = "Dra." };
        var sinCargo = new Dictionary<int, string> { [1] = "María José", [2] = "De la Cruz", [3] = "" };

        Assert.Equal("Dra., María José De la Cruz", ComposicionBloque.Componer(partes, c => Valor(conCargo, c)).Texto);
        var r = ComposicionBloque.Componer(partes, c => Valor(sinCargo, c));
        Assert.Equal("María José De la Cruz", r.Texto);
        Assert.True(r.Completo);
    }

    [Fact]
    public void UnCampoObligatorioVacioDejaLaFilaPendiente()
    {
        var partes = new[] { ParteBloque.DeColumna(3, ", ", obligatoria: true), ParteBloque.DeColumna(1) };
        var fila = new Dictionary<int, string> { [1] = "Ana", [3] = "   " };

        var r = ComposicionBloque.Componer(partes, c => Valor(fila, c));

        Assert.False(r.Completo);
        Assert.Equal(new[] { "Columna 3" }, r.ObligatoriasVacias);
    }

    [Fact]
    public void LimpiaEspaciosYSaltosDeLinea()
    {
        var fila = new Dictionary<int, string> { [1] = "  María   José ", [2] = "De la\nCruz" };
        var partes = new[] { ParteBloque.DeColumna(1), ParteBloque.DeColumna(2) };

        Assert.Equal("María José De la Cruz", ComposicionBloque.Componer(partes, c => Valor(fila, c)).Texto);
    }

    [Fact]
    public void MayusculasPorCampo()
    {
        var fila = new Dictionary<int, string> { [1] = "María José", [2] = "de la Cruz" };
        var partes = new[] { ParteBloque.DeColumna(1), new ParteBloque { Columna = 2, Mayusculas = true } };

        Assert.Equal("María José DE LA CRUZ", ComposicionBloque.Componer(partes, c => Valor(fila, c)).Texto);
    }

    [Fact]
    public void TextoFijoEntreCampos()
    {
        var fila = new Dictionary<int, string> { [1] = "Ana" };
        var partes = new[] { new ParteBloque { TextoFijo = "Otorgado a" }, ParteBloque.DeColumna(1) };

        Assert.Equal("Otorgado a Ana", ComposicionBloque.Componer(partes, c => Valor(fila, c)).Texto);
    }

    [Theory]
    [InlineData("  Ana   Paz  ", true, "Ana Paz")]
    [InlineData("Ana\r\nPaz", true, "Ana Paz")]
    [InlineData("Ana  Paz", true, "Ana Paz")]
    [InlineData(" Ana \n  Paz ", false, "Ana\nPaz")]
    [InlineData(null, true, "")]
    public void Limpieza(string entrada, bool unaLinea, string esperado)
    {
        Assert.Equal(esperado, LimpiezaTexto.Limpiar(entrada, unaLinea));
    }
}
