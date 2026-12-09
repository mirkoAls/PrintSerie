using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Composicion;
using ImpresionMasiva.Nucleo.Impresion;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasXps
{
    [Fact]
    public void ElXpsLlevaLaFuenteIncrustada()
    {
        string ruta = Path.Combine(Path.GetTempPath(), $"prueba-{Guid.NewGuid():N}.xps");
        try
        {
            Sta.Ejecutar(() =>
            {
                var tamano = new Size(Unidades.MmADip(210), Unidades.MmADip(297));
                ArchivoXps.Guardar(ruta, new PaginadorHojas(tamano, 2, i =>
                {
                    var visual = new DrawingVisual();
                    using (var contexto = visual.RenderOpen())
                    {
                        new DibujoMm(contexto).Texto($"María José De la Cruz · hoja {i + 1}", 30, 95, 14);
                    }

                    return visual;
                }));
            });

            Assert.True(File.Exists(ruta));
            Assert.NotEmpty(ArchivoXps.PartesDeFuente(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
