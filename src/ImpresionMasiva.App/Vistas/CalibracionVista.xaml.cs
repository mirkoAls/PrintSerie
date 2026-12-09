using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ImpresionMasiva.App.Controles;
using ImpresionMasiva.Nucleo;
using ImpresionMasiva.Nucleo.Calibracion;
using ImpresionMasiva.Nucleo.Impresion;
using ImpresionMasiva.Nucleo.Util;

namespace ImpresionMasiva.App.Vistas;

public sealed class MedidaHoja
{
    public int Hoja { get; set; }
    public string X { get; set; }
    public string Y { get; set; }
}

public partial class CalibracionVista : UserControl
{
    private const int MaximoHojas = 50;

    private readonly ObservableCollection<MedidaHoja> filas = new ObservableCollection<MedidaHoja>();
    private PerfilControl perfil;
    private (double Ancho, double Alto)? paginaImpresa;
    private ResultadoCalibracion ultimoResultado;

    public CalibracionVista()
    {
        InitializeComponent();
        Medidas.ItemsSource = filas;
        PrepararFilas(3);
        Loaded += (_, __) => ActualizarVista();
    }

    public PerfilControl Perfil
    {
        get => perfil;
        set
        {
            if (perfil != null)
            {
                perfil.Cambiado -= AlCambiarPerfil;
            }

            perfil = value;
            if (perfil != null)
            {
                perfil.Cambiado += AlCambiarPerfil;
            }
        }
    }

    private void AlCambiarPerfil(object sender, EventArgs e) => ActualizarVista();

    private void AlCambiarCantidad(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        if (int.TryParse(Cantidad.Text.Trim(), out int cantidad) && cantidad >= 1 && cantidad <= MaximoHojas)
        {
            PrepararFilas(cantidad);
            ActualizarVista();
        }
    }

    private void ActualizarVista()
    {
        var (ancho, alto) = Perfil?.MedidasPagina() ?? (Papel.A4.AnchoMm, Papel.A4.AltoMm);
        int total = int.TryParse(Cantidad.Text.Trim(), out int cantidad) && cantidad >= 1 ? cantidad : 1;
        var visual = HojaCalibracion.Crear(new DisenoCalibracion(ancho, alto), 1, total, DatosPerfil());
        Visor.Mostrar(visual, ancho, alto, Perfil?.UltimoEstado?.Area);
    }

    private IEnumerable<string> DatosPerfil()
    {
        try
        {
            return Perfil?.ObtenerPerfil().Describir().ToList() ?? new List<string>();
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is InvalidOperationException)
        {
            return new[] { "Impresora: sin elegir" };
        }
    }

    private async void AlImprimir(object sender, RoutedEventArgs e)
    {
        var ventana = Window.GetWindow(this);
        if (!int.TryParse(Cantidad.Text.Trim(), out int cantidad) || cantidad < 1 || cantidad > MaximoHojas)
        {
            EstadoImpresion.Text = $"La cantidad de hojas debe ser un número entre 1 y {MaximoHojas}.";
            return;
        }

        PerfilImpresion perfilImpresion;
        try
        {
            perfilImpresion = Perfil.ObtenerPerfil();
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is InvalidOperationException)
        {
            Dialogos.Error(ventana, "Revisar el perfil de impresión", ex);
            return;
        }

        BotonImprimir.IsEnabled = false;
        try
        {
            if (!await Dialogos.ConfirmarPerfilAsync(Perfil, perfilImpresion, ventana))
            {
                return;
            }

            var diseno = new DisenoCalibracion(perfilImpresion.AnchoPaginaMm, perfilImpresion.AltoPaginaMm);
            var datos = perfilImpresion.Describir().ToList();
            ServicioImpresion.Imprimir(perfilImpresion, cantidad, i => HojaCalibracion.Crear(diseno, i + 1, cantidad, datos),
                $"Hoja de calibración · {cantidad} hojas");

            paginaImpresa = (perfilImpresion.AnchoPaginaMm, perfilImpresion.AltoPaginaMm);
            AjusteAplicadoX.Text = perfilImpresion.AjusteXMm.ToString("0.00");
            AjusteAplicadoY.Text = perfilImpresion.AjusteYMm.ToString("0.00");
            PrepararFilas(cantidad);
            EstadoImpresion.Text = $"Enviadas {cantidad} hojas a {perfilImpresion.Impresora}, con ajuste X {perfilImpresion.AjusteXMm:0.00} · Y {perfilImpresion.AjusteYMm:0.00} mm.";
        }
        catch (Exception ex)
        {
            Registro.Error("Imprimir hoja de calibración", ex);
            Dialogos.Error(ventana, "No se pudo imprimir", ex);
        }
        finally
        {
            BotonImprimir.IsEnabled = true;
        }
    }

    private void AlCalcular(object sender, RoutedEventArgs e)
    {
        Medidas.CommitEdit(DataGridEditingUnit.Row, true);
        ultimoResultado = null;
        BotonUsarAjuste.IsEnabled = false;
        try
        {
            var (ancho, alto) = paginaImpresa ?? Perfil?.MedidasPagina() ?? (Papel.A4.AnchoMm, Papel.A4.AltoMm);
            var diseno = new DisenoCalibracion(ancho, alto);
            var entrada = new EntradaCalibracion
            {
                DisenoCruz1 = diseno.Cruz1,
                DisenoCruz2 = diseno.Cruz2,
                AjusteAplicadoXMm = Numero.Leer(AjusteAplicadoX.Text, "Ajuste aplicado X"),
                AjusteAplicadoYMm = Numero.Leer(AjusteAplicadoY.Text, "Ajuste aplicado Y"),
                ToleranciaNecesariaMm = Numero.Leer(Tolerancia.Text, "Tolerancia necesaria"),
            };

            foreach (var fila in filas)
            {
                bool hayX = !string.IsNullOrWhiteSpace(fila.X);
                bool hayY = !string.IsNullOrWhiteSpace(fila.Y);
                if (!hayX && !hayY)
                {
                    continue;
                }

                if (hayX != hayY)
                {
                    throw new FormatException($"Hoja {fila.Hoja}: falta la medida {(hayX ? "Y" : "X")}.");
                }

                entrada.MedidasCruz1.Add(new PuntoMm(Numero.Leer(fila.X, $"Hoja {fila.Hoja} · X"), Numero.Leer(fila.Y, $"Hoja {fila.Hoja} · Y")));
            }

            bool hayCruz2X = !string.IsNullOrWhiteSpace(Cruz2X.Text);
            bool hayCruz2Y = !string.IsNullOrWhiteSpace(Cruz2Y.Text);
            if (hayCruz2X != hayCruz2Y)
            {
                throw new FormatException("Cruz 2: completar X e Y, o dejar las dos vacías.");
            }

            if (hayCruz2X)
            {
                entrada.MedidaCruz2 = new PuntoMm(Numero.Leer(Cruz2X.Text, "Cruz 2 · X"), Numero.Leer(Cruz2Y.Text, "Cruz 2 · Y"));
            }

            if (!string.IsNullOrWhiteSpace(Linea.Text))
            {
                entrada.MedidaLineaMm = Numero.Leer(Linea.Text, "Línea");
            }

            var r = CalculadoraCalibracion.Calcular(entrada);
            ultimoResultado = r;
            ResultadoCalculo.Text = Describir(r, entrada);
            BotonUsarAjuste.IsEnabled = true;
            Registro.Escribir("T4", $"Calibración · {r.CantidadMedidas} hojas · ajuste X {r.AjusteXMm:0.00} Y {r.AjusteYMm:0.00} · variación X {r.VariacionXMm:0.00} Y {r.VariacionYMm:0.00} · problema de escala: {r.ProblemaEscala}");
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
        {
            ResultadoCalculo.Text = ex.Message;
        }
    }

    private void AlUsarAjuste(object sender, RoutedEventArgs e)
    {
        if (ultimoResultado == null || Perfil == null)
        {
            return;
        }

        Perfil.EstablecerAjuste(ultimoResultado.AjusteXMm, ultimoResultado.AjusteYMm);
        EstadoImpresion.Text = "Ajuste copiado al perfil. Imprimir otra vez y comprobar que la cruz 1 cae en su posición.";
    }

    private void AlCalcularPresupuesto(object sender, RoutedEventArgs e)
    {
        try
        {
            var campos = new[]
            {
                (Caja: FuenteUbicacion, Nombre: "Ubicación de la línea preimpresa"),
                (Caja: FuentePapel, Nombre: "Variación del papel preimpreso"),
                (Caja: FuenteImpresora, Nombre: "Variación de la impresora"),
                (Caja: FuenteAjuste, Nombre: "Error del ajuste de calibración"),
            };
            var valores = campos
                .Where(c => !string.IsNullOrWhiteSpace(c.Caja.Text))
                .Select(c => Math.Abs(Numero.Leer(c.Caja.Text, c.Nombre)))
                .ToList();
            if (valores.Count == 0)
            {
                ResultadoPresupuesto.Text = "Completar al menos una fuente.";
                return;
            }

            double lograda = PresupuestoTolerancia.Combinar(valores);
            double necesaria = Numero.Leer(Tolerancia.Text, "Tolerancia necesaria");
            string comparacion = lograda <= necesaria
                ? $"Entra en la tolerancia necesaria de ±{necesaria:0.0#} mm."
                : $"Supera la tolerancia necesaria de ±{necesaria:0.0#} mm: no se baja la exigencia; probar otra bandeja u otro papel.";
            ResultadoPresupuesto.Text = $"Tolerancia lograda: ±{lograda:0.00} mm, con {valores.Count} de 4 fuentes. {comparacion}";
        }
        catch (FormatException ex)
        {
            ResultadoPresupuesto.Text = ex.Message;
        }
    }

    private void PrepararFilas(int cantidad)
    {
        while (filas.Count > cantidad)
        {
            filas.RemoveAt(filas.Count - 1);
        }

        while (filas.Count < cantidad)
        {
            filas.Add(new MedidaHoja { Hoja = filas.Count + 1 });
        }
    }

    private static string Describir(ResultadoCalibracion r, EntradaCalibracion entrada)
    {
        var lineas = new List<string>
        {
            $"Medidas de {r.CantidadMedidas} hojas.",
            $"Promedio de la cruz 1: X {r.PromedioXMm:0.00} · Y {r.PromedioYMm:0.00} mm (diseño: X {entrada.DisenoCruz1.X:0.##} · Y {entrada.DisenoCruz1.Y:0.##} mm).",
            $"Variación entre hojas (máx. − mín.): X {r.VariacionXMm:0.00} · Y {r.VariacionYMm:0.00} mm; desvío X {r.DesvioXMm:0.00} · Y {r.DesvioYMm:0.00} mm.",
            $"Corrimiento del driver sin ajuste: X {r.CorrimientoXMm:+0.00;-0.00;0.00} · Y {r.CorrimientoYMm:+0.00;-0.00;0.00} mm.",
            $"Ajuste para el perfil: X {r.AjusteXMm:+0.00;-0.00;0.00} · Y {r.AjusteYMm:+0.00;-0.00;0.00} mm.",
        };

        if (r.DiferenciaCruz2XMm.HasValue)
        {
            lineas.Add($"Cruz 2 frente a cruz 1: X {r.DiferenciaCruz2XMm:+0.00;-0.00;0.00} · Y {r.DiferenciaCruz2YMm:+0.00;-0.00;0.00} mm.");
        }

        if (r.ErrorLineaMm.HasValue)
        {
            lineas.Add($"Línea de 100 mm: error {r.ErrorLineaMm:+0.00;-0.00;0.00} mm.");
        }

        lineas.AddRange(r.Avisos.Select(a => "⚠ " + a));
        return string.Join(Environment.NewLine, lineas);
    }
}
