using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Media;
using ImpresionMasiva.Composicion;
using ImpresionMasiva.Util;

namespace ImpresionMasiva.Impresion;

/// <summary>Lo que el driver hizo con el perfil pedido: si aceptó el papel, la orientación y la bandeja, y qué zona imprime.</summary>
public sealed class EstadoTicket
{
    public bool PapelAceptado { get; set; }
    public double? AnchoPapelDevueltoMm { get; set; }
    public double? AltoPapelDevueltoMm { get; set; }
    public bool OrientacionAceptada { get; set; }

    /// <summary>Nulo si no se eligió bandeja.</summary>
    public bool? BandejaAplicada { get; set; }

    public AreaImprimible Area { get; set; }
    public string Validacion { get; set; }

    public bool TieneProblemas => !PapelAceptado || !OrientacionAceptada || BandejaAplicada == false;

    public IEnumerable<string> Describir(PerfilImpresion perfil)
    {
        yield return PapelAceptado
            ? $"Papel: el driver acepta {perfil.Papel}."
            : $"Papel: el driver NO acepta {perfil.Papel}; devolvió {Medida(AnchoPapelDevueltoMm)} × {Medida(AltoPapelDevueltoMm)} mm.";
        yield return OrientacionAceptada ? "Orientación: aceptada." : "Orientación: el driver la cambió.";
        if (BandejaAplicada.HasValue)
        {
            yield return BandejaAplicada.Value
                ? $"Bandeja: el driver acepta «{perfil.Bandeja}»."
                : $"Bandeja: el driver NO conservó «{perfil.Bandeja}».";
        }

        yield return Area == null
            ? "Área imprimible: el driver no la informa."
            : $"Área imprimible, márgenes: {Area.DescribirMargenes(perfil.AnchoPaginaMm, perfil.AltoPaginaMm)}.";
        yield return $"Validación del driver: {Validacion}.";
    }

    private static string Medida(double? mm) => mm.HasValue ? mm.Value.ToString("0.0") : "?";
}

public sealed class ListaImpresoras
{
    public ListaImpresoras(IReadOnlyList<string> nombres, string predeterminada)
    {
        Nombres = nombres;
        Predeterminada = predeterminada;
    }

    public IReadOnlyList<string> Nombres { get; }
    public string Predeterminada { get; }
}

public sealed class InfoImpresora
{
    public string Nombre { get; set; }
    public string Driver { get; set; }
    public string Puerto { get; set; }
    public string Ubicacion { get; set; }
    public bool Compartida { get; set; }
    public bool EsConexionDeRed { get; set; }
    public IReadOnlyList<OpcionBandeja> Bandejas { get; set; } = Array.Empty<OpcionBandeja>();
    public EstadoTicket EstadoA4 { get; set; }
    public EstadoTicket EstadoPersonalizado { get; set; }
}

/// <summary>
/// Acceso a las impresoras. Cada método abre y cierra su propia conexión, porque los objetos de
/// System.Printing no se pueden usar desde un hilo distinto del que los creó.
/// </summary>
public static class ServicioImpresion
{
    public static readonly Papel PapelPruebaPersonalizado = Papel.Personalizado(200, 250);

    private static readonly EnumeratedPrintQueueTypes[] TiposDeCola =
    {
        EnumeratedPrintQueueTypes.Local,
        EnumeratedPrintQueueTypes.Connections,
    };

    public static ListaImpresoras ListarImpresoras()
    {
        var nombres = new List<string>();
        using (var servidor = new LocalPrintServer())
        {
            foreach (var cola in servidor.GetPrintQueues(TiposDeCola))
            {
                nombres.Add(cola.FullName);
                cola.Dispose();
            }
        }

        string predeterminada = null;
        try
        {
            using var cola = LocalPrintServer.GetDefaultPrintQueue();
            predeterminada = cola.FullName;
        }
        catch (Exception ex) when (ex is PrintSystemException || ex is InvalidOperationException)
        {
            // Sin impresora predeterminada.
        }

        nombres.Sort(StringComparer.CurrentCultureIgnoreCase);
        return new ListaImpresoras(nombres, predeterminada);
    }

    public static IReadOnlyList<OpcionBandeja> LeerBandejas(string impresora)
    {
        using var servidor = new LocalPrintServer();
        using var cola = AbrirCola(servidor, impresora);
        using var xml = cola.GetPrintCapabilitiesAsXml();
        return CapacidadesImpresora.LeerBandejas(xml);
    }

    public static EstadoTicket Comprobar(PerfilImpresion perfil)
    {
        using var servidor = new LocalPrintServer();
        using var cola = AbrirCola(servidor, perfil.Impresora);
        CrearTicket(cola, perfil, out var estado);
        return estado;
    }

    public static InfoImpresora Inventariar(string impresora)
    {
        using var servidor = new LocalPrintServer();
        using var cola = AbrirCola(servidor, impresora);
        var info = new InfoImpresora
        {
            Nombre = cola.FullName,
            Driver = cola.QueueDriver?.Name,
            Puerto = cola.QueuePort?.Name,
            Ubicacion = cola.Location,
            Compartida = cola.IsShared,
            EsConexionDeRed = impresora.StartsWith(@"\\", StringComparison.Ordinal),
        };

        using (var xml = cola.GetPrintCapabilitiesAsXml())
        {
            info.Bandejas = CapacidadesImpresora.LeerBandejas(xml);
        }

        CrearTicket(cola, new PerfilImpresion { Impresora = impresora, Papel = Papel.A4 }, out var a4);
        info.EstadoA4 = a4;
        CrearTicket(cola, new PerfilImpresion { Impresora = impresora, Papel = PapelPruebaPersonalizado }, out var personalizado);
        info.EstadoPersonalizado = personalizado;
        return info;
    }

    /// <summary>
    /// Manda las páginas a la impresora en un solo trabajo, con una sola copia, aplicando el ajuste
    /// del perfil. Hay que llamarlo desde el hilo que crea las páginas.
    /// </summary>
    public static EstadoTicket Imprimir(PerfilImpresion perfil, int paginas, Func<int, Visual> crearPagina, string descripcion)
    {
        using var servidor = new LocalPrintServer();
        using var cola = AbrirCola(servidor, perfil.Impresora);
        var ticket = CrearTicket(cola, perfil, out var estado);
        if (estado.TieneProblemas || ticket.Duplexing == Duplexing.TwoSidedLongEdge ||
            ticket.Duplexing == Duplexing.TwoSidedShortEdge || ticket.CopyCount > 1 ||
            ticket.PagesPerSheet > 1 || (ticket.PageScalingFactor ?? 100) != 100)
            throw new InvalidOperationException("La impresora cambió la configuración de la hoja.");
        cola.CurrentJobSettings.Description = descripcion;
        var escritor = PrintQueue.CreateXpsDocumentWriter(cola);
        var tamano = new Size(Unidades.MmADip(perfil.AnchoPaginaMm), Unidades.MmADip(perfil.AltoPaginaMm));
        escritor.Write(new PaginadorHojas(tamano, paginas, crearPagina, perfil.AjusteXMm, perfil.AjusteYMm), ticket);
        Registro.Escribir("IMPRESIÓN", $"{descripcion} · {paginas} hojas · {string.Join(" · ", perfil.Describir().Take(4))}");
        return estado;
    }

    public static PrintTicket CrearTicket(PrintQueue cola, PerfilImpresion perfil, out EstadoTicket estado)
    {
        var orientacion = perfil.Horizontal ? PageOrientation.Landscape : PageOrientation.Portrait;
        var tamanoPedido = TamanoPapel(perfil.Papel);
        var pedido = new PrintTicket
        {
            PageMediaSize = tamanoPedido,
            PageOrientation = orientacion,
            CopyCount = 1,
            Duplexing = Duplexing.OneSided,
            PagesPerSheet = 1,
            PageScalingFactor = 100,
        };

        var resultado = cola.MergeAndValidatePrintTicket(cola.UserPrintTicket ?? cola.DefaultPrintTicket, pedido);
        var ticket = resultado.ValidatedPrintTicket;
        var conflictos = new List<ConflictStatus> { resultado.ConflictStatus };
        estado = new EstadoTicket();

        if (perfil.Bandeja != null)
        {
            using (var xml = CapacidadesImpresora.CrearTicketBandeja(perfil.Bandeja))
            {
                var conBandeja = cola.MergeAndValidatePrintTicket(ticket, new PrintTicket(xml));
                ticket = conBandeja.ValidatedPrintTicket;
                conflictos.Add(conBandeja.ConflictStatus);
            }

            using var final = ticket.GetXmlStream();
            estado.BandejaAplicada = CapacidadesImpresora.TicketTieneBandeja(final, perfil.Bandeja);
        }

        var devuelto = ticket.PageMediaSize;
        estado.AnchoPapelDevueltoMm = devuelto?.Width is double ancho ? Unidades.DipAMm(ancho) : null;
        estado.AltoPapelDevueltoMm = devuelto?.Height is double alto ? Unidades.DipAMm(alto) : null;
        bool mismoNombre = tamanoPedido.PageMediaSizeName.HasValue && devuelto?.PageMediaSizeName == tamanoPedido.PageMediaSizeName;
        bool mismaMedida = Parecido(estado.AnchoPapelDevueltoMm, perfil.Papel.AnchoMm) && Parecido(estado.AltoPapelDevueltoMm, perfil.Papel.AltoMm);
        estado.PapelAceptado = mismaMedida || (mismoNombre && estado.AnchoPapelDevueltoMm == null);
        estado.OrientacionAceptada = ticket.PageOrientation == orientacion;
        estado.Validacion = conflictos.Any(c => c != ConflictStatus.NoConflict)
            ? "el driver cambió valores del pedido para resolver conflictos"
            : "sin conflictos";

        var area = cola.GetPrintCapabilities(ticket).PageImageableArea;
        if (area != null)
        {
            estado.Area = AreaImprimible.DesdeDip(area.OriginWidth, area.OriginHeight, area.ExtentWidth, area.ExtentHeight);
        }

        return ticket;
    }

    private static PrintQueue AbrirCola(LocalPrintServer servidor, string nombre)
    {
        PrintQueue encontrada = null;
        foreach (var cola in servidor.GetPrintQueues(TiposDeCola))
        {
            if (encontrada == null && string.Equals(cola.FullName, nombre, StringComparison.OrdinalIgnoreCase))
            {
                encontrada = cola;
            }
            else
            {
                cola.Dispose();
            }
        }

        return encontrada ?? throw new InvalidOperationException($"No se encontró la impresora «{nombre}».");
    }

    private static PageMediaSize TamanoPapel(Papel papel)
    {
        double ancho = Unidades.MmADip(papel.AnchoMm);
        double alto = Unidades.MmADip(papel.AltoMm);
        switch (papel.Nombre)
        {
            case "A4":
                return new PageMediaSize(PageMediaSizeName.ISOA4, ancho, alto);
            case "A3": return new PageMediaSize(PageMediaSizeName.ISOA3, ancho, alto);
            case "A5": return new PageMediaSize(PageMediaSizeName.ISOA5, ancho, alto);
            case "A6": return new PageMediaSize(PageMediaSizeName.ISOA6, ancho, alto);
            case "A2": return new PageMediaSize(PageMediaSizeName.ISOA2, ancho, alto);
            case "A1": return new PageMediaSize(PageMediaSizeName.ISOA1, ancho, alto);
            case "Legal": return new PageMediaSize(PageMediaSizeName.NorthAmericaLegal, ancho, alto);
            case "Tabloide": return new PageMediaSize(PageMediaSizeName.NorthAmericaTabloid, ancho, alto);
            case "Carta":
                return new PageMediaSize(PageMediaSizeName.NorthAmericaLetter, ancho, alto);
            default:
                return new PageMediaSize(ancho, alto);
        }
    }

    private static bool Parecido(double? devueltoMm, double pedidoMm) =>
        devueltoMm.HasValue && Math.Abs(devueltoMm.Value - pedidoMm) <= 1.0;
}
