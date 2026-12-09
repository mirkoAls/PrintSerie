using System.Windows;
using ImpresionMasiva.Util;

namespace ImpresionMasiva;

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
