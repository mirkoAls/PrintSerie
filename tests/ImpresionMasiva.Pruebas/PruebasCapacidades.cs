using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using ImpresionMasiva.Nucleo.Impresion;
using Xunit;

namespace ImpresionMasiva.Pruebas;

public class PruebasCapacidades
{
    private const string Driver = "http://schemas.ejemplo.com/2006/driver";

    private const string Capacidades = @"<?xml version='1.0' encoding='UTF-8'?>
<psf:PrintCapabilities xmlns:psf='http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework'
    xmlns:psk='http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords'
    xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xmlns:xsd='http://www.w3.org/2001/XMLSchema'
    xmlns:ns0000='http://schemas.ejemplo.com/2006/driver' version='1'>
  <psf:Feature name='psk:PageMediaSize'>
    <psf:Option name='psk:ISOA4' />
  </psf:Feature>
  <psf:Feature name='psk:PageInputBin'>
    <psf:Option name='psk:AutoSelect' />
  </psf:Feature>
  <psf:Feature name='psk:JobInputBin'>
    <psf:Property name='psf:SelectionType'><psf:Value xsi:type='xsd:QName'>psk:PickOne</psf:Value></psf:Property>
    <psf:Option name='psk:AutoSelect'>
      <psf:Property name='psk:DisplayName'><psf:Value xsi:type='xsd:string'>Selección automática</psf:Value></psf:Property>
    </psf:Option>
    <psf:Option name='psk:Manual'>
      <psf:Property name='psk:DisplayName'><psf:Value xsi:type='xsd:string'>Bandeja manual</psf:Value></psf:Property>
    </psf:Option>
    <psf:Option name='ns0000:Tray2'>
      <psf:Property name='psk:DisplayName'><psf:Value xsi:type='xsd:string'>Bandeja 2</psf:Value></psf:Property>
    </psf:Option>
    <psf:Option>
      <psf:Property name='psk:DisplayName'><psf:Value xsi:type='xsd:string'>Sin nombre</psf:Value></psf:Property>
    </psf:Option>
  </psf:Feature>
</psf:PrintCapabilities>";

    private static Stream Flujo(string xml) => new MemoryStream(Encoding.UTF8.GetBytes(xml));

    [Fact]
    public void LeeLasBandejasPorSuNombreEnElDriver()
    {
        var bandejas = CapacidadesImpresora.LeerBandejas(Flujo(Capacidades));

        Assert.Equal(3, bandejas.Count);
        Assert.All(bandejas, b => Assert.Equal("JobInputBin", b.Funcion));
        var bandeja2 = bandejas.Single(b => b.Opcion == "Tray2");
        Assert.Equal(Driver, bandeja2.OpcionEspacio);
        Assert.Equal("Bandeja 2", bandeja2.NombreVisible);
        Assert.Equal("Bandeja 2 (Tray2)", bandeja2.ToString());
        Assert.Equal(CapacidadesImpresora.Psk, bandejas.Single(b => b.Opcion == "Manual").OpcionEspacio);
    }

    [Fact]
    public void SinBandejasDevuelveUnaListaVacia()
    {
        string xml = "<psf:PrintCapabilities xmlns:psf='" + CapacidadesImpresora.Psf + "' version='1' />";
        Assert.Empty(CapacidadesImpresora.LeerBandejas(Flujo(xml)));
    }

    [Fact]
    public void ArmaElTicketQueEligeLaBandeja()
    {
        var bandeja2 = CapacidadesImpresora.LeerBandejas(Flujo(Capacidades)).Single(b => b.Opcion == "Tray2");

        using var ticket = CapacidadesImpresora.CrearTicketBandeja(bandeja2);
        var documento = XDocument.Load(ticket);
        XNamespace psf = CapacidadesImpresora.Psf;
        var funcion = documento.Root.Element(psf + "Feature");
        var opcion = funcion.Element(psf + "Option");

        Assert.Equal("psk:JobInputBin", (string)funcion.Attribute("name"));
        string nombre = (string)opcion.Attribute("name");
        string prefijo = nombre.Split(':')[0];
        Assert.Equal(Driver, opcion.GetNamespaceOfPrefix(prefijo).NamespaceName);
        Assert.EndsWith(":Tray2", nombre);
    }

    [Fact]
    public void ReconoceSiElTicketDevueltoConservaLaBandeja()
    {
        var bandejas = CapacidadesImpresora.LeerBandejas(Flujo(Capacidades));
        var bandeja2 = bandejas.Single(b => b.Opcion == "Tray2");
        var manual = bandejas.Single(b => b.Opcion == "Manual");

        using (var ticket = CapacidadesImpresora.CrearTicketBandeja(bandeja2))
        {
            Assert.True(CapacidadesImpresora.TicketTieneBandeja(ticket, bandeja2));
        }

        using (var ticket = CapacidadesImpresora.CrearTicketBandeja(bandeja2))
        {
            Assert.False(CapacidadesImpresora.TicketTieneBandeja(ticket, manual));
        }
    }

    [Fact]
    public void TicketConPrefijoDistintoEsLaMismaBandeja()
    {
        var bandeja2 = CapacidadesImpresora.LeerBandejas(Flujo(Capacidades)).Single(b => b.Opcion == "Tray2");
        string devuelto = "<psf:PrintTicket xmlns:psf='" + CapacidadesImpresora.Psf + "' xmlns:psk='" + CapacidadesImpresora.Psk
                          + "' xmlns:otro='" + Driver + "' version='1'><psf:Feature name='psk:JobInputBin'><psf:Option name='otro:Tray2' /></psf:Feature></psf:PrintTicket>";

        Assert.True(CapacidadesImpresora.TicketTieneBandeja(Flujo(devuelto), bandeja2));
    }

    [Fact]
    public void PapelYPerfil()
    {
        var perfil = new PerfilImpresion { Papel = Papel.A4, Horizontal = true };
        Assert.Equal(297, perfil.AnchoPaginaMm);
        Assert.Equal(210, perfil.AltoPaginaMm);
        Assert.True(Papel.Personalizado(200, 250).EsPersonalizado);
        Assert.False(Papel.Carta.EsPersonalizado);
        Assert.Throws<System.ArgumentOutOfRangeException>(() => Papel.Personalizado(0, 250));
    }
}
