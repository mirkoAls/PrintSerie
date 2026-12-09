using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ImpresionMasiva.Nucleo.Impresion;
using ImpresionMasiva.Nucleo.Util;

namespace ImpresionMasiva.App.Controles;

public partial class PerfilControl : UserControl
{
    private const string SinBandeja = "(la que elija el driver)";
    private bool iniciando = true;

    public PerfilControl()
    {
        InitializeComponent();
        Papeles.Items.Add($"A4 · {Papel.A4.AnchoMm:0.#} × {Papel.A4.AltoMm:0.#} mm");
        Papeles.Items.Add($"Carta · {Papel.Carta.AnchoMm:0.#} × {Papel.Carta.AltoMm:0.#} mm");
        Papeles.Items.Add("Personalizado");
        Papeles.SelectedIndex = 0;
        Bandejas.ItemsSource = new object[] { SinBandeja };
        Bandejas.SelectedIndex = 0;
        iniciando = false;
        Loaded += async (_, __) =>
        {
            if (Impresoras.ItemsSource == null)
            {
                await CargarImpresorasAsync();
            }
        };
    }

    /// <summary>Cambió algo que afecta a la vista previa: papel, orientación, ajuste o el resultado de comprobar.</summary>
    public event EventHandler Cambiado;

    /// <summary>Resultado de la última comprobación con el driver; se borra al cambiar el perfil.</summary>
    public EstadoTicket UltimoEstado { get; private set; }

    public PerfilImpresion ObtenerPerfil()
    {
        if (!(Impresoras.SelectedItem is string impresora))
        {
            throw new InvalidOperationException("Elegir una impresora en el perfil de impresión.");
        }

        return new PerfilImpresion
        {
            Impresora = impresora,
            Bandeja = Bandejas.SelectedItem as OpcionBandeja,
            Papel = ObtenerPapel(),
            Horizontal = Horizontal.IsChecked == true,
            AjusteXMm = Numero.Leer(AjusteX.Text, "Ajuste X"),
            AjusteYMm = Numero.Leer(AjusteY.Text, "Ajuste Y"),
        };
    }

    /// <summary>Medidas de la página para la vista previa, aunque falte elegir la impresora.</summary>
    public (double Ancho, double Alto) MedidasPagina()
    {
        Papel papel;
        try
        {
            papel = ObtenerPapel();
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentOutOfRangeException)
        {
            papel = Papel.A4;
        }

        return Horizontal.IsChecked == true ? (papel.AltoMm, papel.AnchoMm) : (papel.AnchoMm, papel.AltoMm);
    }

    public void EstablecerAjuste(double xMm, double yMm)
    {
        AjusteX.Text = xMm.ToString("0.00");
        AjusteY.Text = yMm.ToString("0.00");
    }

    public async Task<EstadoTicket> ComprobarAsync(PerfilImpresion perfil)
    {
        Resultado.Text = "Consultando el driver…";
        var estado = await HiloSta.Ejecutar(() => ServicioImpresion.Comprobar(perfil));
        UltimoEstado = estado;
        Resultado.Text = string.Join(Environment.NewLine, estado.Describir(perfil));
        Cambiado?.Invoke(this, EventArgs.Empty);
        return estado;
    }

    private Papel ObtenerPapel() => Papeles.SelectedIndex switch
    {
        1 => Papel.Carta,
        2 => Papel.Personalizado(Numero.Leer(AnchoPapel.Text, "Ancho del papel"), Numero.Leer(AltoPapel.Text, "Alto del papel")),
        _ => Papel.A4,
    };

    private async Task CargarImpresorasAsync()
    {
        Impresoras.IsEnabled = false;
        Resultado.Text = "Leyendo las impresoras…";
        try
        {
            var lista = await HiloSta.Ejecutar(ServicioImpresion.ListarImpresoras);
            string anterior = Impresoras.SelectedItem as string;
            Impresoras.ItemsSource = lista.Nombres;
            Impresoras.SelectedItem = anterior != null && lista.Nombres.Contains(anterior)
                ? anterior
                : lista.Predeterminada ?? lista.Nombres.FirstOrDefault();
            if (lista.Nombres.Count == 0)
            {
                Resultado.Text = "No hay impresoras instaladas.";
            }
        }
        catch (Exception ex)
        {
            Registro.Error("Leer impresoras", ex);
            Resultado.Text = "No se pudieron leer las impresoras: " + ex.Message;
        }
        finally
        {
            Impresoras.IsEnabled = true;
        }
    }

    private async void AlRecargarImpresoras(object sender, RoutedEventArgs e) => await CargarImpresorasAsync();

    private async void AlCambiarImpresora(object sender, SelectionChangedEventArgs e)
    {
        string impresora = Impresoras.SelectedItem as string;
        Bandejas.ItemsSource = new object[] { SinBandeja };
        Bandejas.SelectedIndex = 0;
        AvisarCambio();
        if (impresora == null)
        {
            return;
        }

        Resultado.Text = "Leyendo las bandejas del driver…";
        try
        {
            var bandejas = await HiloSta.Ejecutar(() => ServicioImpresion.LeerBandejas(impresora));
            if (!Equals(Impresoras.SelectedItem, impresora))
            {
                return;
            }

            var opciones = new List<object> { SinBandeja };
            opciones.AddRange(bandejas);
            Bandejas.ItemsSource = opciones;
            Bandejas.SelectedIndex = 0;
            Resultado.Text = bandejas.Count == 0
                ? "El driver no publica bandejas por nombre."
                : $"El driver publica {bandejas.Count} bandejas.";
        }
        catch (Exception ex)
        {
            Registro.Error($"Leer bandejas de {impresora}", ex);
            if (Equals(Impresoras.SelectedItem, impresora))
            {
                Resultado.Text = "No se pudieron leer las bandejas: " + ex.Message;
            }
        }
    }

    private void AlCambiarPapel(object sender, SelectionChangedEventArgs e)
    {
        if (iniciando)
        {
            return;
        }

        MedidasPersonalizadas.IsEnabled = Papeles.SelectedIndex == 2;
        AvisarCambio();
    }

    private void AlCambiarPerfil(object sender, RoutedEventArgs e) => AvisarCambio();

    private async void AlComprobar(object sender, RoutedEventArgs e)
    {
        try
        {
            await ComprobarAsync(ObtenerPerfil());
        }
        catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is InvalidOperationException)
        {
            Resultado.Text = ex.Message;
        }
        catch (Exception ex)
        {
            Registro.Error("Comprobar perfil", ex);
            Resultado.Text = "El driver no respondió: " + ex.Message;
        }
    }

    private void AvisarCambio()
    {
        if (iniciando)
        {
            return;
        }

        if (UltimoEstado != null)
        {
            UltimoEstado = null;
            Resultado.Text = "El perfil cambió: volver a comprobarlo con el driver.";
        }

        Cambiado?.Invoke(this, EventArgs.Empty);
    }
}
