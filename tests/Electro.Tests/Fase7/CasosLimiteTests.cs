// Ruta: tests/Electro.Tests/Fase7/CasosLimiteTests.cs · Responsable: B
using System;
using Electro.Core.Asignacion;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>Casos límite de la guía: grafo no conexo, pila y cola vacías, ABB vacío y de un nodo, falta de stock y entradas inválidas.</summary>
public class CasosLimiteTests
{
    [Fact]
    public void GrafoNoConexo_DestinoAisladoEsInalcanzableYSeReporta()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        ResultadoCamino camino = sistema.Rutas.Camino(1, 14);

        Assert.False(camino.Alcanzable);
        Assert.Empty(camino.Nodos);
        Assert.Contains("No existe un camino", camino.Motivo, StringComparison.Ordinal);
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Rutas.Camino(1, 999));
    }

    [Fact]
    public void PilaVacia_EnEstructuraYEnServicio()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.Throws<EstructuraVaciaException>(() => new PilaArreglo<int>().Desapilar());
        Assert.False(sistema.Deshacer.PuedeDeshacer);
        Assert.Throws<EstructuraVaciaException>(() => sistema.Deshacer.Deshacer());
    }

    [Fact]
    public void ColaVacia_EnEstructuraYEnServicio()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.Throws<EstructuraVaciaException>(() => new ColaCircular<int>(3).Desencolar());
        Assert.Null(sistema.Despacho.VerSiguiente());
        Assert.Empty(sistema.Despacho.PendientesPorPrioridad());
        ResultadoAsignacion r = sistema.Asignacion.AsignarSiguienteLote(10);
        Assert.Equal(0, r.CantidadAsignados);
    }

    [Fact]
    public void AbbVacioYDeUnNodo_EnElCatalogo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        SistemaElectro sistema = bd.AbrirSistema();
        Assert.Equal(0, sistema.Catalogo.CantidadSku);
        Assert.Equal(0, sistema.Catalogo.AlturaIndiceSku);
        Assert.Null(sistema.Catalogo.BuscarPorSku("REF-NOR-001"));
        Assert.Empty(sistema.Catalogo.RecorrerInorden());

        ArbolBinarioBusqueda<string, int> uno = new ArbolBinarioBusqueda<string, int>(new ComparadorTextoOrdinal());
        uno.ConstruirBalanceado(new[] { new ParClaveValor<string, int>("A", 1) }, 1);
        Assert.Equal(1, uno.Altura());
        Assert.True(uno.Eliminar("A"));
        Assert.Equal(0, uno.Altura());
    }

    [Fact]
    public void FaltaDeStock_NoRegistraNadaYConservaLaMemoria()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        long stock = bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 8");
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("LAV-FRE-004", (int)stock + 1);

        StockInsuficienteException ex = Assert.Throws<StockInsuficienteException>(() => sistema.Ventas.RegistrarVenta(solicitud));

        Assert.Equal((int)stock, ex.Disponible);
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
        Assert.Equal(6, sistema.Memoria.Cola.Cantidad);
        Assert.Equal(11, sistema.Memoria.IndiceGuias.Cantidad);
    }

    [Theory]
    [InlineData(0, 1, 3, "LAV-BRI-001", 1)]       // sin cliente
    [InlineData(1, 0, 3, "LAV-BRI-001", 1)]       // sin almacén
    [InlineData(1, 1, 9, "LAV-BRI-001", 1)]       // urgencia fuera de rango
    public void EntradasInvalidas_EnLaVenta(long cliente, long almacen, int urgencia, string sku, int cantidad)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        SolicitudVenta solicitud = new SolicitudVenta(cliente, almacen, urgencia, TipoEntrega.Estandar);
        solicitud.AgregarRenglon(sku, cantidad);

        Assert.Throws<DatosInvalidosException>(() => sistema.Ventas.RegistrarVenta(solicitud));
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
    }

    [Fact]
    public void EntradasInvalidas_Varias()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        SolicitudVenta vacia = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);

        Assert.Throws<DatosInvalidosException>(() => sistema.Ventas.RegistrarVenta(vacia));
        Assert.Throws<DatosInvalidosException>(() => vacia.AgregarRenglon("AB", 1));
        Assert.Throws<DatosInvalidosException>(() => vacia.AgregarRenglon("LAV-BRI-001", 0));
        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.CambiarCostoTramo(1, -5));
        Assert.Throws<DatosInvalidosException>(() => sistema.Catalogo.CambiarPrecio("LAV-BRI-001", -1m));
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Ventas.ObtenerPedido(999));
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Despacho.ReasignarEnvio(999, 1));
        Assert.Throws<DatosInvalidosException>(() => new Vehiculo(1, "", "x", 1, 1, 1));
        Assert.Throws<DatosInvalidosException>(() => new ColaCircular<int>(-1));
        Assert.Throws<DatosInvalidosException>(() => new NodoDistribucion(1, "X", "X", TipoNodo.Domicilio, "ABCDE"));
    }

    [Fact]
    public void BufferCircularLleno_RechazaSinPerderLasAnteriores()
    {
        ColaCircular<int> buffer = new ColaCircular<int>(2);
        buffer.Encolar(1);
        buffer.Encolar(2);

        Assert.False(buffer.Encolar(3));
        Assert.Equal(1, buffer.Desencolar());
        Assert.Equal(2, buffer.Desencolar());
    }

    [Fact]
    public void DeshacerNoReversible_LaOperacionPermaneceEnLaPila()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("PEQ-BRI-004", 1);
        long idPedido = sistema.Ventas.RegistrarVenta(solicitud).Pedido.Id;
        sistema.Asignacion.AsignarSiguienteLote(20);
        sistema.Despacho.MarcarEnRuta(idPedido);
        int antes = sistema.Memoria.Pila.Cantidad;

        Assert.Throws<OperacionNoReversibleException>(() => sistema.Deshacer.Deshacer());

        Assert.Equal(antes, sistema.Memoria.Pila.Cantidad);
    }
}
