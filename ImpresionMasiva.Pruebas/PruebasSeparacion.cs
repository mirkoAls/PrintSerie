using System;
using System.Collections.Generic;
using System.Linq;
using ImpresionMasiva.Datos;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasSeparacion
{
    private static LecturaExcel Lista(params string[] textos) => new()
    {
        CantidadColumnas = 2, Encabezados = new[] { "Datos", "ID" },
        Filas = textos.Select((texto, i) => new FilaExcel(i + 4, i == 1, new[] { texto, "007" })).ToArray()
    };

    [Theory]
    [InlineData(",")]
    [InlineData(";")]
    [InlineData("|")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void DetectaSinCortarNombres(string s)
    {
        var a = Separacion.Analizar(Lista($"Ana María{s}Pérez-López{s}Médica"), 0, null);
        Assert.Equal(s, a.Separador);
        Assert.Equal(0, a.Dudas);
        Assert.Equal(new[] { "Ana María", "Pérez-López", "Médica" }, a.Filas[0].Partes);
    }

    [Theory]
    [InlineData("Ana María Pérez-López")]
    [InlineData("12/05/2026")]
    [InlineData("Ana,Pérez;Docente")]
    public void AutomaticoNoAdivinaSiNoEstaClaro(string texto) =>
        Assert.Throws<ArgumentException>(() => Separacion.Analizar(Lista(texto), 0, null));

    [Fact]
    public void RespetaComillasComasInternasYComillasDobles()
    {
        var a = Separacion.Analizar(Lista("Ana, \"Pérez, Ruiz\", \"Docente \"\"A\"\"\""), 0, null);
        Assert.Equal(new[] { "Ana", "Pérez, Ruiz", "Docente \"A\"" }, a.Filas[0].Partes);
        Assert.Equal(0, a.Dudas);
    }

    [Fact]
    public void DetectaHuecosSinDesplazarOtrosDatos()
    {
        var lista = Lista("Ana,Sol,Docente", "José,,Médico", "Elena,Díaz,", "Luis,Paz", "", "Dora;Ríos;Docente",
            "Carla,\"Soto,Docente", "Pablo,Vera,Enfermero", "Rosa,Gil,Docente;Asistente");
        var a = Separacion.Analizar(lista, 0, null);
        Assert.Equal(7, a.Dudas);
        Assert.Equal(3, a.Cantidad);
        Assert.Equal("Separadores distintos", a.Filas[8].Aviso);
        var resultado = EdicionLista.AplicarSeparacion(lista, 0, a, true);
        Assert.Equal(new[] { "José,,Médico", "José", "", "Médico", "007" }, resultado.Filas[1].Valores);
        Assert.True(resultado.Filas[1].Oculta);
        Assert.True(resultado.Filas[1].Revisar);
        Assert.Equal(lista.Filas[6].Valor(1), resultado.Filas[6].Valor(2));
    }

    [Fact]
    public void CorregirYRestaurarPorNumeroDeExcel()
    {
        var l = Lista("Ana,Ruiz", "Beto;García", "Luz,Ríos");
        var cambios = new Dictionary<int,string> { [5] = "Beto,García" };
        var a = Separacion.Analizar(l, 0, null, cambios);
        Assert.Equal(0, a.Dudas);
        Assert.Equal("Corregida", a.Filas[1].Estado);
        Assert.Equal("Beto;García", l.Filas[1].Valor(1));
        Assert.Equal("García", EdicionLista.AplicarSeparacion(l, 0, a, false).Filas[1].Valor(2));
        cambios.Clear();
        Assert.Equal(1, Separacion.Analizar(l, 0, null, cambios).Dudas);
    }

    [Theory]
    [InlineData("  Luz    Pérez  ", " ")]
    [InlineData("Luz :: Pérez", "::")]
    [InlineData("Luz\r\nPérez", "\n")]
    public void AdmiteOtrosSeparadores(string texto, string signo)
    {
        Assert.Equal(new[] { "Luz", "Pérez" }, Separacion.Analizar(Lista(texto), 0, signo).Filas[0].Partes);
    }
}
