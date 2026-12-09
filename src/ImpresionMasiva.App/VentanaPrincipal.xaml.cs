using System.Windows;
using ImpresionMasiva.Nucleo.Util;

namespace ImpresionMasiva.App;

public partial class VentanaPrincipal : Window
{
    public VentanaPrincipal()
    {
        InitializeComponent();
        VistaTexto.Perfil = Perfil;
        VistaCalibracion.Perfil = Perfil;
        BarraEstado.Text = $"Registro de errores e impresiones: {Registro.Ruta}";
    }
}
