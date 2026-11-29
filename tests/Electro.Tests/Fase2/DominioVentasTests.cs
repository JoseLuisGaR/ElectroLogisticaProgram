// Ruta: tests/Electro.Tests/Fase2/DominioVentasTests.cs · Responsable: B
using System;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Xunit;

namespace Electro.Tests.Fase2;

public class DominioVentasTests
{
    private static Pedido NuevoPedido() =>
        new Pedido(1, "PED-000001", 1, 1, new DateTime(2026, 11, 3, 10, 0, 0), EstadoPedido.Pendiente,
            4, TipoEntrega.Express, 5, "25750");

    [Fact]
    public void Pedido_TotalesSumanLosRenglones_YCrecenMasAllaDeCuatro()
    {
        Pedido pedido = NuevoPedido();
        for (int i = 1; i <= 6; i++)
        {
            pedido.AgregarLinea(new LineaPedido(i, $"SKU-{i:0000}", 2, 100.50m, 10, 0.5));
        }

        Assert.Equal(6, pedido.CantidadLineas);
        Assert.Equal(6 * 2 * 100.50m, pedido.Total());
        Assert.Equal(120, pedido.PesoTotalKg(), 9);
        Assert.Equal(6, pedido.VolumenTotalM3(), 9);
        Assert.Equal("SKU-0006", pedido.LineaEn(5).Sku);
    }

    [Fact]
    public void Pedido_ARResumen_CopiaLosDatosCalculados()
    {
        Pedido pedido = NuevoPedido();
        pedido.AgregarLinea(new LineaPedido(1, "refr-001", 1, 15999m, 70, 0.9));

        ResumenPedido resumen = pedido.ARResumen();

        Assert.Equal(pedido.Id, resumen.IdPedido);
        Assert.Equal(15999m, resumen.Total);
        Assert.Equal(4, resumen.Urgencia);
        Assert.Equal(TipoEntrega.Express, resumen.TipoEntrega);
        Assert.Equal("25750", resumen.CodigoPostal);
    }

    [Fact]
    public void Pedido_UrgenciaFueraDeRango_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() =>
            new Pedido(1, "PED-1", 1, 1, DateTime.Now, EstadoPedido.Pendiente, 6, TipoEntrega.Estandar, 1, "25700"));
    }

    [Fact]
    public void Solicitud_SkuRepetido_SumaCantidades()
    {
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("lav-0001", 1);
        solicitud.AgregarRenglon("LAV-0001", 2);
        solicitud.AgregarRenglon("ref-0002", 1);

        Assert.Equal(2, solicitud.CantidadRenglones);
        Assert.Equal("LAV-0001", solicitud.RenglonEn(0).Sku);
        Assert.Equal(3, solicitud.RenglonEn(0).Cantidad);
    }

    [Fact]
    public void Solicitud_SinRenglones_NoValida()
    {
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);

        DatosInvalidosException ex = Assert.Throws<DatosInvalidosException>(() => solicitud.Validar());
        Assert.Equal("renglones", ex.Campo);
    }

    [Fact]
    public void Solicitud_UrgenciaInvalida_NoValida()
    {
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 0, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("LAV-0001", 1);

        Assert.Throws<DatosInvalidosException>(() => solicitud.Validar());
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("SKU-DEMASIADO-LARGO-123")]
    [InlineData("   ")]
    public void Electrodomestico_SkuInvalido_Lanza(string sku)
    {
        Assert.Throws<DatosInvalidosException>(() =>
            new Electrodomestico(0, sku, "Refrigerador", "Marca", "Refrigeración", 100m, 50, 0.8));
    }

    [Fact]
    public void Electrodomestico_PrecioNoPositivo_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() =>
            new Electrodomestico(0, "REF-0001", "Refrigerador", "Marca", "Refrigeración", 0m, 50, 0.8));
    }

    [Fact]
    public void Cliente_CorreoOTelefonoInvalidos_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() => new Cliente(1, "Ana", "866123456", "ana@correo.mx", 1, "25700"));
        Assert.Throws<DatosInvalidosException>(() => new Cliente(1, "Ana", "8661234567", "ana-correo.mx", 1, "25700"));
    }

    [Fact]
    public void Paquete_NormalizaGuiaYValidaMedidas()
    {
        Paquete paquete = new Paquete(1, "el261103000001", 1, 30, 0.4, 5, EstadoEnvio.Preparacion, 3);

        Assert.Equal("EL261103000001", paquete.NumeroGuia);
        Assert.Throws<DatosInvalidosException>(() => new Paquete(1, "G", 1, 0, 0.4, 5, EstadoEnvio.Preparacion, 3));
    }
}
