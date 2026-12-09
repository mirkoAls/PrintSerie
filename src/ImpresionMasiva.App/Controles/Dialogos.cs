using System;
using System.Threading.Tasks;
using System.Windows;
using ImpresionMasiva.Nucleo.Impresion;

namespace ImpresionMasiva.App.Controles;

internal static class Dialogos
{
    /// <summary>
    /// Comprueba el perfil con el driver antes de imprimir. Si el driver no acepta todo, pregunta:
    /// en la fase 0 sirve imprimir igual para ver qué hace el driver.
    /// </summary>
    public static async Task<bool> ConfirmarPerfilAsync(PerfilControl control, PerfilImpresion perfil, Window ventana)
    {
        var estado = await control.ComprobarAsync(perfil);
        if (!estado.TieneProblemas)
        {
            return true;
        }

        string texto = string.Join(Environment.NewLine, estado.Describir(perfil))
                       + Environment.NewLine + Environment.NewLine
                       + "¿Imprimir igual? En la fase 0 sirve para ver qué hace el driver.";
        return MessageBox.Show(ventana, texto, "El driver no aceptó todo el perfil",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    public static void Error(Window ventana, string titulo, Exception ex) =>
        MessageBox.Show(ventana, ex.Message, titulo, MessageBoxButton.OK, MessageBoxImage.Error);
}
