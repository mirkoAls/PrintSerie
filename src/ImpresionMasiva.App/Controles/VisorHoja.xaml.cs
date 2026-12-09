using System.Windows.Controls;
using System.Windows.Media;
using ImpresionMasiva.Nucleo.Composicion;

namespace ImpresionMasiva.App.Controles;

public partial class VisorHoja : UserControl
{
    public VisorHoja()
    {
        InitializeComponent();
    }

    public void Mostrar(Visual pagina, double anchoMm, double altoMm, AreaImprimible area)
    {
        Hoja.Mostrar(pagina, anchoMm, altoMm, area);
        Leyenda.Text = area == null
            ? "Para ver el área imprimible, comprobar el perfil con el driver."
            : "En gris: fuera del área imprimible del perfil.";
    }
}
