using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace ImpresionMasiva.Nucleo.Impresion;

/// <summary>Una bandeja tal como la publica el driver, identificada por su nombre en el Print Schema.</summary>
public sealed class OpcionBandeja
{
    /// <summary>JobInputBin, DocumentInputBin o PageInputBin.</summary>
    public string Funcion { get; set; }

    public string FuncionEspacio { get; set; }
    public string Opcion { get; set; }
    public string OpcionEspacio { get; set; }
    public string NombreVisible { get; set; }

    public override string ToString() =>
        string.IsNullOrWhiteSpace(NombreVisible) || NombreVisible == Opcion ? Opcion : $"{NombreVisible} ({Opcion})";
}

/// <summary>
/// Lee las bandejas del XML de capacidades del driver y arma el PrintTicket que elige una de ellas.
/// PrintTicket.InputBin solo ofrece valores genéricos (AutoSelect, Manual, Cassette…), por eso se usa el XML.
/// </summary>
public static class CapacidadesImpresora
{
    public const string Psf = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";
    public const string Psk = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    private static readonly string[] FuncionesBandeja = { "JobInputBin", "DocumentInputBin", "PageInputBin" };

    public static IReadOnlyList<OpcionBandeja> LeerBandejas(Stream capacidadesXml)
    {
        XNamespace psf = Psf;
        var documento = XDocument.Load(capacidadesXml);
        var porFuncion = new List<List<OpcionBandeja>>();

        foreach (var funcion in documento.Root.Elements(psf + "Feature"))
        {
            var nombreFuncion = Resolver(funcion, (string)funcion.Attribute("name"));
            if (nombreFuncion == null || nombreFuncion.NamespaceName != Psk || !FuncionesBandeja.Contains(nombreFuncion.LocalName))
            {
                continue;
            }

            var opciones = new List<OpcionBandeja>();
            foreach (var opcion in funcion.Elements(psf + "Option"))
            {
                var nombreOpcion = Resolver(opcion, (string)opcion.Attribute("name"));
                if (nombreOpcion == null)
                {
                    continue;
                }

                opciones.Add(new OpcionBandeja
                {
                    Funcion = nombreFuncion.LocalName,
                    FuncionEspacio = nombreFuncion.NamespaceName,
                    Opcion = nombreOpcion.LocalName,
                    OpcionEspacio = nombreOpcion.NamespaceName,
                    NombreVisible = NombreVisible(opcion),
                });
            }

            porFuncion.Add(opciones);
        }

        // Si el driver publica varias funciones de bandeja, se usa la que tiene más opciones;
        // a igualdad, la primera en el orden Job, Document, Page.
        return porFuncion
            .OrderByDescending(o => o.Count)
            .ThenBy(o => o.Count == 0 ? 0 : Array.IndexOf(FuncionesBandeja, o[0].Funcion))
            .FirstOrDefault() ?? new List<OpcionBandeja>();
    }

    public static MemoryStream CrearTicketBandeja(OpcionBandeja bandeja)
    {
        XNamespace psf = Psf;
        var raiz = new XElement(psf + "PrintTicket",
            new XAttribute(XNamespace.Xmlns + "psf", Psf),
            new XAttribute(XNamespace.Xmlns + "psk", Psk),
            new XAttribute("version", "1"));

        string prefijoFuncion = Prefijo(raiz, bandeja.FuncionEspacio, "f0");
        string prefijoOpcion = Prefijo(raiz, bandeja.OpcionEspacio, "o0");
        raiz.Add(new XElement(psf + "Feature",
            new XAttribute("name", $"{prefijoFuncion}:{bandeja.Funcion}"),
            new XElement(psf + "Option", new XAttribute("name", $"{prefijoOpcion}:{bandeja.Opcion}"))));

        var flujo = new MemoryStream();
        using (var escritor = new StreamWriter(flujo, new UTF8Encoding(false), 1024, leaveOpen: true))
        {
            new XDocument(new XDeclaration("1.0", "UTF-8", null), raiz).Save(escritor);
        }

        flujo.Position = 0;
        return flujo;
    }

    /// <summary>Comprueba si el ticket que devolvió el driver conserva la bandeja pedida.</summary>
    public static bool TicketTieneBandeja(Stream ticketXml, OpcionBandeja bandeja)
    {
        XNamespace psf = Psf;
        var documento = XDocument.Load(ticketXml);
        XName buscada = XName.Get(bandeja.Opcion, bandeja.OpcionEspacio);
        return documento.Root.Elements(psf + "Feature")
            .Where(f => Resolver(f, (string)f.Attribute("name")) == XName.Get(bandeja.Funcion, bandeja.FuncionEspacio))
            .SelectMany(f => f.Elements(psf + "Option"))
            .Any(o => Resolver(o, (string)o.Attribute("name")) == buscada);
    }

    private static string NombreVisible(XElement opcion)
    {
        XNamespace psf = Psf;
        XName displayName = XName.Get("DisplayName", Psk);
        return opcion.Elements(psf + "Property")
            .Where(p => Resolver(p, (string)p.Attribute("name")) == displayName)
            .Select(p => ((string)p.Element(psf + "Value"))?.Trim())
            .FirstOrDefault();
    }

    private static string Prefijo(XElement raiz, string espacio, string prefijoNuevo)
    {
        string existente = raiz.GetPrefixOfNamespace(espacio);
        if (existente != null)
        {
            return existente;
        }

        raiz.Add(new XAttribute(XNamespace.Xmlns + prefijoNuevo, espacio));
        return prefijoNuevo;
    }

    /// <summary>Los nombres del Print Schema son QName ("ns0000:Tray2"): el prefijo se resuelve en el propio XML.</summary>
    private static XName Resolver(XElement contexto, string qname)
    {
        if (string.IsNullOrWhiteSpace(qname))
        {
            return null;
        }

        int dosPuntos = qname.IndexOf(':');
        if (dosPuntos < 0)
        {
            return XName.Get(qname, contexto.GetDefaultNamespace().NamespaceName);
        }

        var espacio = contexto.GetNamespaceOfPrefix(qname.Substring(0, dosPuntos));
        return espacio == null ? null : espacio + qname.Substring(dosPuntos + 1);
    }
}
