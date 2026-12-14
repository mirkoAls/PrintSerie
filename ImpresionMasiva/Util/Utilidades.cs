using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ImpresionMasiva.Util;

public static class HiloSta
{
    /// <summary>
    /// Ejecuta en un hilo STA aparte, para no congelar la ventana. System.Printing y los
    /// componentes de WPF necesitan STA.
    /// </summary>
    public static Task<T> Ejecutar<T>(Func<T> funcion)
    {
        var tarea = new TaskCompletionSource<T>();
        var hilo = new Thread(() =>
        {
            try
            {
                tarea.SetResult(funcion());
            }
            catch (Exception ex)
            {
                tarea.SetException(ex);
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.IsBackground = true;
        hilo.Start();
        return tarea.Task;
    }
}

/// <summary>Archivo de texto con los errores y lo que se mandó a imprimir.</summary>
public static class Registro
{
    private static readonly object Cerrojo = new object();

    // Sin instalador: el programa se copia como carpeta bin, y el registro viaja con ella.
    public static string Ruta { get; set; } = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "Registro", "registro.log");

    public static void Escribir(string tipo, string mensaje)
    {
        string linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{Environment.MachineName}\t{tipo}\t{mensaje}{Environment.NewLine}";
        lock (Cerrojo)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
                File.AppendAllText(Ruta, linea, Encoding.UTF8);
            }
            catch (IOException)
            {
                // Si no se puede escribir el registro, el programa sigue: no es motivo para cortar una impresión.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    public static void Error(string contexto, Exception ex) => Escribir("ERROR", $"{contexto}: {ex}");
}

public static class Numero
{
    /// <summary>
    /// Acepta la coma o el punto como separador decimal, sea cual sea la configuración regional
    /// (en es-PE el decimal es el punto; en es-ES, la coma). Las medidas en mm no usan separador de miles.
    /// </summary>
    public static bool TryLeer(string texto, out double valor)
    {
        texto = (texto ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out valor);
    }

    public static double Leer(string texto, string campo)
    {
        if (!TryLeer(texto, out double valor))
        {
            throw new FormatException($"«{campo}» no es un número válido: «{texto}».");
        }

        return valor;
    }
}
