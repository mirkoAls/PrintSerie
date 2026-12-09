using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;

namespace ImpresionMasiva.Nucleo.Impresion;

public static class ArchivoXps
{
    /// <summary>WPF incrusta en el XPS las fuentes que usan las páginas, si su licencia lo permite.</summary>
    public static void Guardar(string ruta, DocumentPaginator paginador)
    {
        using var paquete = Package.Open(ruta, FileMode.Create, FileAccess.ReadWrite);
        using var documento = new XpsDocument(paquete);
        XpsDocument.CreateXpsDocumentWriter(documento).Write(paginador);
    }

    /// <summary>Partes de fuente que quedaron dentro del XPS (las fuentes incrustadas).</summary>
    public static IReadOnlyList<string> PartesDeFuente(string ruta)
    {
        using var paquete = Package.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.Read);
        return paquete.GetParts()
            .Where(p => p.ContentType.IndexOf("opentype", StringComparison.OrdinalIgnoreCase) >= 0
                        || p.ContentType.IndexOf("font", StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(p => p.Uri.ToString())
            .ToList();
    }
}
