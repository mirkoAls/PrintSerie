using System;
using System.Linq;
using ImpresionMasiva.Datos;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasEdicionLista
{
    private static LecturaExcel Lista() => new()
    {
        CantidadColumnas = 3,
        Encabezados = new[] { "Código", "Persona", "Ciudad" },
        Filas = new[]
        {
            new FilaExcel(4, true, new[] { "007", "Torres, Ana María, Médica", "La Paz" }),
            new FilaExcel(7, false, new[] { "002", "Alba,, Docente", "Sucre" }),
            new FilaExcel(9, false, new[] { "003", "Alba, Luz", "Oruro" })
        }
    };

    [Fact]
    public void SepararMantieneLosHuecosYLasColumnasVecinas()
    {
        var lista = Lista();
        var s = EdicionLista.Separar(lista, 1, ",", false);
        Assert.Equal(5, s.CantidadColumnas);
        Assert.Equal(new[] { "007", "Torres", "Ana María", "Médica", "La Paz" }, s.Filas[0].Valores);
        Assert.Equal(new[] { "002", "Alba", "", "Docente", "Sucre" }, s.Filas[1].Valores);
        Assert.Equal(new[] { "003", "Alba", "Luz", "", "Oruro" }, s.Filas[2].Valores);
        Assert.Equal("Torres, Ana María, Médica", lista.Filas[0].Valor(2));
        Assert.True(s.Filas[0].Oculta);
    }

    [Fact]
    public void ConservarPermiteMantenerElDatoOriginal()
    {
        var s = EdicionLista.Separar(Lista(), 1, ", ", true);
        Assert.Equal("Torres, Ana María, Médica", s.Filas[0].Valor(2));
        Assert.Equal("Torres", s.Filas[0].Valor(3));
        Assert.Equal("La Paz", s.Filas[0].Valor(6));
    }

    [Theory]
    [InlineData("")]
    [InlineData(";")]
    public void RechazaSeparadorAusente(string separador) =>
        Assert.Throws<ArgumentException>(() => EdicionLista.Separar(Lista(), 1, separador, false));

    [Fact]
    public void ArrastrarTituloMueveLaColumnaCompleta()
    {
        var s = EdicionLista.Reordenar(Lista(), new[] { 2, 0, 1 });
        Assert.Equal(new[] { "Ciudad", "Código", "Persona" }, s.Encabezados);
        Assert.Equal(new[] { "La Paz", "Sucre", "Oruro" }, s.Filas.Select(f => f.Valor(1)));
        Assert.True(s.Filas[0].Oculta);
        Assert.Equal(7, s.Filas[1].NumeroFila);
    }

    [Fact]
    public void EditarDespuesDeReordenarConservaOriginalYMarcas()
    {
        var lista = EdicionLista.Reordenar(Lista(), new[] { 2, 0, 1 });
        var corregida = EdicionLista.EditarCelda(lista, 0, 1, "00008");
        Assert.Equal("007", lista.Filas[0].Valor(2));
        Assert.Equal("00008", corregida.Filas[0].Valor(2));
        Assert.Equal("La Paz", corregida.Filas[0].Valor(1));
        Assert.True(corregida.Filas[0].Oculta);
        Assert.Equal(4, corregida.Filas[0].NumeroFila);
        Assert.Same(lista.Filas[1], corregida.Filas[1]);
        Assert.Same(corregida, EdicionLista.EditarCelda(corregida, 0, 1, "00008"));
        Assert.Throws<ArgumentOutOfRangeException>(() => EdicionLista.EditarCelda(lista, 0, -1, "1"));
    }

    [Fact]
    public void IntercambioSoloDentroDeUnaFila()
    {
        var lista = EdicionLista.Separar(Lista(), 1, ",", false);
        var s = EdicionLista.Intercambiar(lista, 0, 1, 2);
        Assert.Equal("Ana María", s.Filas[0].Valor(2));
        Assert.Equal("Torres", s.Filas[0].Valor(3));
        Assert.Equal("Torres", lista.Filas[0].Valor(2));
        Assert.Same(lista.Filas[1], s.Filas[1]);
        Assert.Equal(4, s.Filas[0].NumeroFila);
        Assert.True(s.Filas[0].Oculta);
    }

    [Fact]
    public void OrdenarMantienePersonasYRecuperaElOrdenDeExcel()
    {
        var lista = EdicionLista.Separar(Lista(), 1, ",", false);
        var s = EdicionLista.Ordenar(lista, 1, false);
        Assert.Equal(new[] { 7, 9, 4 }, s.Filas.Select(f => f.NumeroFila));
        Assert.Same(lista.Filas[0], s.Filas[2]);
        Assert.Same(lista.Filas[0], EdicionLista.Ordenar(s, 1, true).Filas[0]);
        Assert.Equal(lista.Filas, EdicionLista.Ordenar(s, -1, false).Filas);
    }

    [Fact]
    public void CambiaTitulosSinModificarElOriginal()
    {
        var lista = Lista();
        var s = EdicionLista.Renombrar(lista, new[] { "ID", "Datos", "Sede" });
        Assert.Equal("Sede", s.Encabezado(3));
        Assert.Equal("Ciudad", lista.Encabezado(3));
        Assert.Same(lista.Filas, s.Filas);
    }
}
