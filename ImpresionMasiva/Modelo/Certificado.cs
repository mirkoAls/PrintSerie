using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImpresionMasiva.Composicion;
using ImpresionMasiva.Datos;
using static ImpresionMasiva.Unidades;

namespace ImpresionMasiva.Modelo;

public sealed class Campo
{
    public List<int> Columnas { get; set; } = new();
    public string Nombre { get; set; }
    public string Literal { get; set; }
    public bool Obligatorio { get; set; } = true;
    public ElementoTexto Estilo { get; set; } = new()
    {
        Anclaje = Anclaje.Centro, TamanoPt = 22, TamanoMinimoPt = 8, AnchoMaximoMm = 140
    };
    public string Imagen { get; set; }
    public double Giro { get; set; }
    public bool Bloqueada { get; set; }
    public bool QuitarBlanco { get; set; }
    private BitmapSource cache, sinBlanco;
    internal Campo Copiar()
    {
        var copia = (Campo)MemberwiseClone();
        copia.Columnas = new List<int>(Columnas);
        copia.Estilo = Estilo.Copiar();
        return copia;
    }
    public BitmapSource ObtenerImagen()
    {
        cache ??= Archivos.Decodificar(Imagen);
        if (!QuitarBlanco) return cache;
        return sinBlanco ??= ImagenHoja.Transparentar(cache);
    }
    public override string ToString() => Nombre;
}

public sealed class Certificado
{
    public Trabajo Trabajo { get; } = new();
    public List<Campo> Campos { get; } = new();

    public Visual Dibujar(FilaExcel fila, bool guia, out string problema, double dx = 0, double dy = 0,
        Action<Campo, RectMm> registrarCaja = null)
    {
        problema = "";
        double ancho = Trabajo.AnchoMm, alto = Trabajo.AltoMm;
        var pagina = new DrawingVisual();
        using var dc = pagina.RenderOpen();
        var dibujo = new DibujoMm(dc);
        if (Trabajo.Fondo != null && (guia || Trabajo.ImprimirFondo))
            dc.DrawImage(Trabajo.Fondo, new Rect(0, 0, MmADip(ancho), MmADip(alto)));
        if (guia && Trabajo.Fondo == null)
        {
            for (int i = 0; i < ancho; i += 5)
            {
                dibujo.Linea(i, 0, i, i % 10 == 0 ? 3 : 1);
                if (i % 20 == 0) dibujo.Texto(i.ToString(), i, 6, 8);
            }
            for (int i = 5; i < alto; i += 5)
            {
                dibujo.Linea(0, i, i % 10 == 0 ? 3 : 1, i);
                if (i % 20 == 0) dibujo.Texto(i.ToString(), 3, i, 8);
            }
        }
        if (fila == null) return pagina;
        foreach (var campo in Campos)
        {
            var estilo = campo.Estilo;
            RectMm caja;
            if (campo.Imagen != null)
            {
                var imagen = campo.ObtenerImagen();
                double w = estilo.AnchoMaximoMm.Value;
                double h = w * imagen.PixelHeight / imagen.PixelWidth;
                caja = new RectMm(estilo.XMm - w / 2, estilo.YMm - h / 2, w, h);
                registrarCaja?.Invoke(campo, caja);
                dc.PushTransform(new RotateTransform(campo.Giro, MmADip(estilo.XMm), MmADip(estilo.YMm)));
                dc.DrawImage(imagen, new Rect(MmADip(caja.Izquierda), MmADip(caja.Arriba), MmADip(w), MmADip(h)));
                dc.Pop();
                caja = ImagenHoja.Limites(caja, campo.Giro);
            }
            else
            {
                var bloque = ComposicionBloque.Componer(campo.Columnas.Select(c =>
                    ParteBloque.DeColumna(c, obligatoria: campo.Obligatorio)), fila.Valor);
                if (!bloque.Completo) problema = "Falta un dato en " + campo.Nombre;
                var texto = ComposicionTexto.Colocar(estilo, campo.Literal ?? bloque.Texto);
                if (string.IsNullOrWhiteSpace(texto.Texto))
                {
                    registrarCaja?.Invoke(campo, new RectMm(estilo.XMm - 2, estilo.YMm - 4, 4, 4));
                    continue;
                }
                if (!texto.Entra) problema = "No cabe " + campo.Nombre;
                caja = texto.Caja;
                dibujo.Texto(texto);
                registrarCaja?.Invoke(campo, caja);
            }
            if (caja.Izquierda + dx < -0.0001 || caja.Arriba + dy < -0.0001 ||
                caja.Derecha + dx > ancho + 0.0001 || caja.Abajo + dy > alto + 0.0001)
                problema = "Fuera de la hoja · " + campo.Nombre;
        }
        return pagina;
    }
}
