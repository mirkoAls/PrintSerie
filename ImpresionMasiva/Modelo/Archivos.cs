using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;
using ImpresionMasiva.Datos;
using ImpresionMasiva.Impresion;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ImpresionMasiva.Modelo;

public sealed class Borrador
{
    public string Hoja { get; set; }
    public int Titulos { get; set; }
    public string[] Columnas { get; set; }
    public List<RegistroFila> Filas { get; set; }
    public List<Campo> Campos { get; set; }
    public string Fondo { get; set; }
    public string Nombre { get; set; }
    public int Formato { get; set; }
    public double Ancho { get; set; }
    public double Alto { get; set; }
    public bool Horizontal { get; set; }
    public bool Completo { get; set; }
}

public sealed class RegistroFila
{
    public int Numero { get; set; }
    public string[] Valores { get; set; }
    public bool Oculta { get; set; }
    public bool Elegida { get; set; }
    public bool Revisar { get; set; }
}

public static class Archivos
{
    public static string Codificar(BitmapSource imagen)
    {
        if (imagen == null) return null;
        using var ms = new MemoryStream();
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(imagen));
        png.Save(ms);
        return Convert.ToBase64String(ms.ToArray());
    }

    public static BitmapSource Decodificar(string texto)
    {
        using var ms = new MemoryStream(Convert.FromBase64String(texto));
        return LeerImagen(ms);
    }

    public static BitmapSource LeerImagen(Stream stream)
    {
        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.StreamSource = stream;
        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }

    public static async Task<BitmapSource> AbrirDiseno(string ruta)
    {
        string tipo = Path.GetExtension(ruta).ToLowerInvariant();
        if (tipo == ".pdf") return await LeerPdf(ruta);
        if (tipo != ".doc" && tipo != ".docx")
        {
            using var archivo = File.OpenRead(ruta);
            return LeerImagen(archivo);
        }

        string temporal = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pdf");
        try
        {
            ConvertirWord(ruta, temporal);
            return await LeerPdf(temporal);
        }
        finally { File.Delete(temporal); }
    }

    private static void ConvertirWord(string ruta, string destino)
    {
        var tipo = Type.GetTypeFromProgID("Word.Application");
        if (tipo == null) throw new InvalidOperationException("Esta PC no tiene Word. Guarda el diseño como PDF y ábrelo aquí.");
        dynamic word = Activator.CreateInstance(tipo);
        dynamic documentos = null, documento = null;
        try
        {
            word.AutomationSecurity = 3;
            word.DisplayAlerts = 0;
            documentos = word.Documents;
            documento = documentos.Open(FileName: ruta, ReadOnly: true, AddToRecentFiles: false,
                Visible: false, ConfirmConversions: false);
            documento.ExportAsFixedFormat(destino, 17);
        }
        finally
        {
            try { if ((object)documento != null) documento.Close(0); }
            finally
            {
                if ((object)documento != null) Marshal.FinalReleaseComObject((object)documento);
                if ((object)documentos != null) Marshal.FinalReleaseComObject((object)documentos);
                word.Quit(0);
                Marshal.FinalReleaseComObject((object)word);
            }
        }
    }

    private static async Task<BitmapSource> LeerPdf(string ruta)
    {
        var archivo = await StorageFile.GetFileFromPathAsync(ruta);
        using var origen = await archivo.OpenReadAsync();
        var pdf = await PdfDocument.LoadFromStreamAsync(origen);
        if (pdf.PageCount != 1)
            throw new InvalidOperationException("Guarda solo la página del certificado en un PDF de una página.");
        using var pagina = pdf.GetPage(0);
        using var salida = new InMemoryRandomAccessStream();
        double escala = Math.Min(300.0 / 96, 5000 / Math.Max(pagina.Size.Width, pagina.Size.Height));
        await pagina.RenderToStreamAsync(salida, new PdfPageRenderOptions
        {
            DestinationWidth = (uint)Math.Max(1, Math.Round(pagina.Size.Width * escala)),
            DestinationHeight = (uint)Math.Max(1, Math.Round(pagina.Size.Height * escala))
        });
        salida.Seek(0);
        using var stream = salida.AsStreamForRead();
        return LeerImagen(stream);
    }

    private static JavaScriptSerializer Json() => new() { MaxJsonLength = 128 * 1024 * 1024 };

    public static void Guardar(string ruta, Borrador datos)
    {
        string temporal = ruta + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temporal, Json().Serialize(datos));
            if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
            else File.Move(temporal, ruta);
        }
        finally { File.Delete(temporal); }
    }

    public static Borrador Leer(string ruta)
    {
        var b = Json().Deserialize<Borrador>(File.ReadAllText(ruta));
        if (b.Formato < 0 || b.Formato >= Papel.Formatos.Count || !(b.Ancho >= 1 && b.Alto >= b.Ancho && b.Alto <= 1000)
            || b.Filas.Count == 0 || b.Columnas.Length == 0 || b.Filas.Any(f => f.Valores == null)
            || b.Campos.Any(c => !(c.Estilo.TamanoPt >= 1 && c.Estilo.TamanoPt <= 300)
                || !(Math.Abs(c.Giro) <= 360)
                || !(c.Estilo.AnchoMaximoMm > 0 && c.Estilo.AnchoMaximoMm <= 1000)
                || !System.Text.RegularExpressions.Regex.IsMatch(c.Estilo.ColorHex ?? "", @"\A#[a-fA-F0-9]{6}\z")
                || c.Columnas.Any(i => i < 1 || i > b.Columnas.Length)))
            throw new InvalidDataException("El trabajo está incompleto.");
        foreach (var c in b.Campos.Where(c => c.Imagen != null)) c.ObtenerImagen();
        return b;
    }
}
