using System;
using System.Text;
using ImpresionMasiva.Nucleo.Impresion;
using ImpresionMasiva.Nucleo.Util;
using Microsoft.Win32;

namespace ImpresionMasiva.App.Fase0;

/// <summary>T0: datos de la estación y de cada impresora, en un texto que se guarda y se completa a mano.</summary>
public static class InventarioEstacion
{
    private const int CompilacionMinima = 18362; // Windows 10 1903
    private const int ReleaseNet48 = 528040;

    /// <summary>Consulta las impresoras: hay que llamarlo en un hilo STA.</summary>
    public static string Generar(double escalaPantallaPorcentaje)
    {
        var t = new StringBuilder();
        t.AppendLine("Inventario de estación · fase 0 (T0)");
        t.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
        t.AppendLine($"Equipo: {Environment.MachineName}");
        t.AppendLine();

        var (windows, windowsCumple) = LeerWindows();
        t.AppendLine($"Windows: {windows}");
        t.AppendLine($"  Requisito mínimo (Windows 10 1903 o posterior): {(windowsCumple ? "cumple" : "NO cumple")}");
        var (net, netCumple) = LeerNetFramework();
        t.AppendLine($".NET Framework: {net} · {(netCumple ? "cumple (4.8 o posterior)" : "NO cumple: falta .NET Framework 4.8")}");
        t.AppendLine($"Escala de pantalla: {escalaPantallaPorcentaje:0} %");
        t.AppendLine();

        var lista = ServicioImpresion.ListarImpresoras();
        t.AppendLine($"Impresoras ({lista.Nombres.Count})");
        foreach (var nombre in lista.Nombres)
        {
            t.AppendLine();
            t.AppendLine($"■ {nombre}{(nombre == lista.Predeterminada ? "  (predeterminada)" : string.Empty)}");
            try
            {
                AgregarImpresora(t, ServicioImpresion.Inventariar(nombre));
            }
            catch (Exception ex)
            {
                Registro.Error($"Inventario de {nombre}", ex);
                t.AppendLine($"  No se pudo consultar: {ex.Message}");
            }
        }

        t.AppendLine();
        t.AppendLine("Para completar a mano");
        t.AppendLine("  Bandejas que se usan con papel preimpreso (nombre en el driver): ");
        t.AppendLine("  Formato de Excel que mandan los organizadores (.xlsx, .xls u otro): ");
        t.AppendLine("  ¿Los certificados llevan fecha?: ");
        t.AppendLine("  ¿Cuántas estaciones se usan en un evento?: ");
        return t.ToString();
    }

    private static void AgregarImpresora(StringBuilder t, InfoImpresora info)
    {
        t.AppendLine($"  Driver: {info.Driver}");
        t.AppendLine($"  Puerto: {info.Puerto}");
        if (!string.IsNullOrWhiteSpace(info.Ubicacion))
        {
            t.AppendLine($"  Ubicación: {info.Ubicacion}");
        }

        t.AppendLine($"  Compartida desde esta estación: {SiNo(info.Compartida)} · Conexión a una impresora de red: {SiNo(info.EsConexionDeRed)}");

        if (info.Bandejas.Count == 0)
        {
            t.AppendLine("  Bandejas: el driver no publica bandejas por nombre.");
        }
        else
        {
            t.AppendLine($"  Bandejas ({info.Bandejas[0].Funcion}):");
            foreach (var bandeja in info.Bandejas)
            {
                t.AppendLine($"    - {bandeja}");
            }
        }

        var a4 = info.EstadoA4;
        t.AppendLine($"  A4 vertical: {(a4.PapelAceptado ? "aceptado" : "NO aceptado")} · área imprimible, márgenes: "
                     + (a4.Area?.DescribirMargenes(Papel.A4.AnchoMm, Papel.A4.AltoMm) ?? "el driver no la informa"));

        var papel = ServicioImpresion.PapelPruebaPersonalizado;
        var personalizado = info.EstadoPersonalizado;
        t.AppendLine(personalizado.PapelAceptado
            ? $"  Tamaño personalizado {papel.AnchoMm:0} × {papel.AltoMm:0} mm: aceptado"
            : $"  Tamaño personalizado {papel.AnchoMm:0} × {papel.AltoMm:0} mm: NO aceptado (el driver devolvió "
              + $"{personalizado.AnchoPapelDevueltoMm:0.0} × {personalizado.AltoPapelDevueltoMm:0.0} mm)");
    }

    private static (string Descripcion, bool Cumple) LeerWindows()
    {
        using var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var clave = raiz.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        string producto = clave?.GetValue("ProductName") as string ?? "Windows";
        string version = clave?.GetValue("DisplayVersion") as string ?? clave?.GetValue("ReleaseId") as string ?? "?";
        int.TryParse(clave?.GetValue("CurrentBuild") as string, out int compilacion);
        object revision = clave?.GetValue("UBR");

        // Windows 11 sigue diciendo "Windows 10" en ProductName.
        if (compilacion >= 22000 && producto.StartsWith("Windows 10", StringComparison.Ordinal))
        {
            producto = "Windows 11" + producto.Substring("Windows 10".Length);
        }

        string texto = $"{producto} {version} (compilación {compilacion}{(revision != null ? "." + revision : string.Empty)})";
        return (texto, compilacion >= CompilacionMinima);
    }

    private static (string Descripcion, bool Cumple) LeerNetFramework()
    {
        using var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var clave = raiz.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
        int release = clave?.GetValue("Release") is int valor ? valor : 0;
        string version = release >= 533320 ? "4.8.1"
            : release >= ReleaseNet48 ? "4.8"
            : release >= 461808 ? "4.7.2"
            : "anterior a 4.7.2";
        return ($"{version} (release {release})", release >= ReleaseNet48);
    }

    private static string SiNo(bool valor) => valor ? "sí" : "no";
}
