using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace ImpresionMasiva.Pruebas;

/// <summary>Los Visual de WPF necesitan un hilo STA; xUnit ejecuta las pruebas en MTA.</summary>
internal static class Sta
{
    public static void Ejecutar(Action accion)
    {
        Exception error = null;
        var hilo = new Thread(() =>
        {
            try
            {
                accion();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join();
        if (error != null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
