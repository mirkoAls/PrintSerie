using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using ImpresionMasiva.Nucleo.Util;

namespace ImpresionMasiva.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Sin esto, WPF muestra los números con formato inglés aunque Windows esté en español.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));
        base.OnStartup(e);
        Registro.Escribir("INICIO", $"Versión {typeof(App).Assembly.GetName().Version}");
    }

    private void AlErrorNoControlado(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Registro.Error("Error no controlado", e.Exception);
        MessageBox.Show(
            $"Ocurrió un error inesperado:\n\n{e.Exception.Message}\n\nQuedó anotado en {Registro.Ruta}.",
            "Impresión masiva", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
