using System;
using System.Linq;
using ImpresionMasiva.Datos;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasOrganizacion
{
    private static LecturaExcel Ejemplo() => new()
    {
        CantidadColumnas = 6,
        Encabezados = new[] { "Nombre", "Ciudad", "Código", "Correo", "Apellido", "Cargo" },
        Filas = new[]
        {
            new FilaExcel(4, true, new[] { "Gómez", "La Paz", "003", "", "Isabel", "Médica" }),
            new FilaExcel(8, false, new[] { "Docente", "Oruro", "002", "", "Alba", "José Luis" }),
            new FilaExcel(9, false, new[] { "Ana", "Sucre", "004", "", "Alba", "Docente" })
        }
    };

    [Fact]
    public void SoloPrimeraYQuinta()
    {
        var original = Ejemplo();
        var resultado = EdicionLista.Conservar(original, new[] { 0, 4 });
        Assert.Equal(new[] { "Nombre", "Apellido" }, resultado.Encabezados);
        Assert.Equal(new[] { "Gómez", "Isabel" }, resultado.Filas[0].Valores);
        Assert.Equal(6, original.CantidadColumnas);
        Assert.True(resultado.Filas[0].Oculta);
        Assert.Throws<ArgumentException>(() => EdicionLista.Conservar(original, Array.Empty<int>()));
    }

    [Fact]
    public void OrdenaSinMezclarPersonasNiModificarElOrigen()
    {
        var original = Ejemplo();
        var propuesta = Organizacion.Proponer(original, new[] { 0, 2, 4, 5 },
            new[] { "Nombre", "Código", "Apellido", "Cargo" }, true, true);
        Assert.Equal(new[] { 9, 8, 4 }, propuesta.Filas.Select(f => f.NumeroFila));
        Assert.Equal(new[] { "José Luis", "002", "Alba", "Docente" }, propuesta.Filas[1].Valores);
        Assert.True(propuesta.Filas[2].Oculta);
        Assert.Equal("Docente", original.Filas[1].Valor(1));
    }

    [Theory]
    [InlineData("Ana", "José", "Docente")]
    [InlineData("Sin clasificar", "Ríos", "Docente")]
    [InlineData("", "Ríos", "Docente")]
    [InlineData("Lucía", "Paz", "Cargo desconocido")]
    public void SiHayDudaConservaElOrden(string a, string b, string c)
    {
        var original = Ejemplo();
        original.Filas = new[] { new FilaExcel(2, false, new[] { a, b, c }) };
        var resultado = Organizacion.Proponer(original, new[] { 0, 1, 2 },
            new[] { "Nombre", "Apellido", "Cargo" }, true, false);
        Assert.True(resultado.Filas[0].Revisar);
        Assert.Equal(original.Filas[0].Valores, resultado.Filas[0].Valores);
    }

    [Fact]
    public void ResumenDistingueColumnasVaciasYUsadas()
    {
        var original = Ejemplo();
        Assert.Equal(0, new ResumenColumna(original, 3, "Correo", false).ConDatos);
        Assert.False(new ResumenColumna(original, 4, "Apellido", true).Editable);
        Assert.True(Organizacion.Sugerida(" PROFESIÓN "));
        Assert.False(Organizacion.Sugerida("Nombre de empresa"));
    }
}
