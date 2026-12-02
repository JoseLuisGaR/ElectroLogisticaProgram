// Ruta: tests/Electro.Tests/Fase3/DeshacerPersistenteTests.cs · Responsable: B
using System;
using Electro.Core.Asignacion;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase3;

/// <summary>Integración de la Fase 3: servicios + SQLite + memoria, incluido cerrar y reabrir.</summary>
public class DeshacerPersistenteTests
{
    private static SolicitudVenta Venta(long cliente, long almacen, string sku, int cantidad, int urgencia = 4)
    {
        SolicitudVenta s = new SolicitudVenta(cliente, almacen, urgencia, TipoEntrega.Express);
        s.AgregarRenglon(sku, cantidad);
        return s;
    }

    private static long Stock(BaseDatosTemporal bd, long almacen, long producto) =>
        bd.Contar($"SELECT stock FROM inventario WHERE id_almacen = {almacen} AND id_electrodomestico = {producto}");

    [Fact]
    public void Abrir_ReconstruyeColaPilaYFlotaDesdeSqlite()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        ResumenPedido[] orden = sistema.Despacho.PendientesPorPrioridad();
        Assert.Equal(new long[] { 1, 3, 5, 2, 6, 4 }, Array.ConvertAll(orden, p => p.IdPedido));
        Assert.Equal(13, sistema.Memoria.Pila.Cantidad);
        Assert.Equal(14, sistema.Deshacer.UltimaOperacion()!.IdOperacion);
        Assert.Equal(1.02, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
        Assert.Equal(96.5, sistema.Memoria.Flota.Buscar(3)!.PesoUsadoKg, 6);
        Assert.Equal(0.60, sistema.Memoria.Flota.Buscar(1)!.VolumenUsadoM3, 6);
        Assert.Equal(0, sistema.Memoria.Flota.Buscar(5)!.VolumenUsadoM3);   // sus envíos ya se entregaron
    }

    [Fact]
    public void Esc03_DeshacerVentaDespuesDeCerrarYReabrir()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        long stock = Stock(bd, 1, 1);
        long idPedido;
        {
            SistemaElectro primera = bd.AbrirSistema();
            idPedido = primera.Ventas.RegistrarVenta(Venta(3, 1, "REF-NOR-001", 1)).Pedido.Id;
            Assert.True(primera.Memoria.Cola.Contiene(idPedido));
        }

        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.True(reabierto.Memoria.Cola.Contiene(idPedido));
        ResultadoReversion r = reabierto.Deshacer.Deshacer();

        Assert.Equal(stock, Stock(bd, 1, 1));
        Assert.Equal("CANCELADO", bd.Escalar($"SELECT estado FROM pedidos WHERE id_pedido = {idPedido}"));
        Assert.False(reabierto.Memoria.Cola.Contiene(idPedido));
        Assert.Equal(14, reabierto.Deshacer.UltimaOperacion()!.IdOperacion);
        Assert.Contains("deshizo la venta", r.Descripcion, StringComparison.Ordinal);
    }

    [Fact]
    public void Esc04_PilaVacia_DeshacerLanzaYNoHayOperacion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.False(sistema.Deshacer.PuedeDeshacer);
        Assert.Null(sistema.Deshacer.UltimaOperacion());
        Assert.Throws<EstructuraVaciaException>(() => sistema.Deshacer.Deshacer());
    }

    [Fact]
    public void VentaFallida_NoTocaLaMemoria()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        int cola = sistema.Memoria.Cola.Cantidad;
        int pila = sistema.Memoria.Pila.Cantidad;

        Assert.Throws<StockInsuficienteException>(() => sistema.Ventas.RegistrarVenta(Venta(1, 3, "REF-HOG-003", 1)));

        Assert.Equal(cola, sistema.Memoria.Cola.Cantidad);
        Assert.Equal(pila, sistema.Memoria.Pila.Cantidad);
    }

    [Fact]
    public void CancelarYDeshacer_ReinsertaEnLaColaConSuPrioridad()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        sistema.Ventas.CancelarPedido(1, "Prueba");
        Assert.False(sistema.Memoria.Cola.Contiene(1));
        Assert.Equal(3, sistema.Despacho.VerSiguiente()!.IdPedido);

        sistema.Deshacer.Deshacer();

        Assert.True(sistema.Memoria.Cola.Contiene(1));
        Assert.Equal(1, sistema.Despacho.VerSiguiente()!.IdPedido);
    }

    [Fact]
    public void ReasignarYDeshacer_MueveLaCargaEnMemoria()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        Vehiculo v3 = sistema.Memoria.Flota.Buscar(3)!;
        Vehiculo v4 = sistema.Memoria.Flota.Buscar(4)!;
        double antes3 = v3.VolumenUsadoM3;

        sistema.Despacho.ReasignarEnvio(7, 4);
        Assert.Equal(antes3 - 0.57, v3.VolumenUsadoM3, 6);
        Assert.Equal(0.57, v4.VolumenUsadoM3, 6);

        sistema.Deshacer.Deshacer();
        Assert.Equal(antes3, v3.VolumenUsadoM3, 6);
        Assert.Equal(0, v4.VolumenUsadoM3, 6);
    }

    [Fact]
    public void DeshacerEnCadena_HastaUnaVentaYaEnRuta()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        // Tope → fondo: devolución 12, ventas 6, 5, 4, 3, 2, 1, reasignación del envío 8, ventas 8 y 7: todas revertibles.
        for (int i = 0; i < 10; i++)
        {
            sistema.Deshacer.Deshacer();
        }
        // La siguiente es la venta del pedido 9, que ya va EN_RUTA.
        Assert.Throws<OperacionNoReversibleException>(() => sistema.Deshacer.Deshacer());

        Assert.Equal(3, sistema.Deshacer.UltimaOperacion()!.IdOperacion);
        Assert.Equal(0, sistema.Memoria.Cola.Cantidad);
        Assert.Equal(0, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
        Assert.Equal(0, sistema.Memoria.Flota.Buscar(4)!.VolumenUsadoM3, 6);

        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.Equal(sistema.Memoria.Pila.Cantidad, reabierto.Memoria.Pila.Cantidad);
        Assert.Equal(0, reabierto.Memoria.Cola.Cantidad);
    }

    [Fact]
    public void AsignarLote_PorAlmacenPersisteYActualizaMemoria()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        ResultadoAsignacion r = sistema.Asignacion.AsignarSiguienteLote(3);   // pedidos 1, 3 (almacén 1) y 5 (almacén 2)

        Assert.Equal(3, r.CantidadAsignados);
        foreach (AsignacionPaquete a in r.Asignaciones)
        {
            long almacen = bd.Contar($"SELECT id_almacen_origen FROM pedidos WHERE id_pedido = {a.Paquete.IdPedido}");
            Assert.Equal(almacen, a.Vehiculo.IdAlmacenBase);
        }
        Assert.Equal(3, sistema.Memoria.Cola.Cantidad);
        Assert.Equal(3, bd.Contar("SELECT COUNT(*) FROM pedidos WHERE id_pedido IN (1, 3, 5) AND estado = 'ASIGNADO'"));

        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.Equal(3, reabierto.Memoria.Cola.Cantidad);
        Assert.Equal(sistema.Memoria.Flota.Buscar(1)!.VolumenUsadoM3, reabierto.Memoria.Flota.Buscar(1)!.VolumenUsadoM3, 6);
    }

    [Fact]
    public void Entrega_LiberaLaCargaDelVehiculo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        sistema.Despacho.MarcarEnRuta(7);
        Assert.Equal(1.02, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);   // en tránsito sigue a bordo
        sistema.Despacho.MarcarEntregado(7);

        Assert.Equal(0.45, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
    }

    [Fact]
    public void Entrega_Repetida_NoDescargaDosVecesYSobreviveAlReabrir()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Despacho.MarcarEnRuta(7);
        sistema.Despacho.MarcarEntregado(7);

        var repetido = sistema.Despacho.MarcarEntregado(7);

        Assert.True(repetido.SinCambios);
        Assert.Equal(0.45, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.Equal(0.45, reabierto.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
    }

    [Fact]
    public void Entregar_DesdeAsignado_LanzaYConservaLaCarga()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.Throws<DatosInvalidosException>(() => sistema.Despacho.MarcarEntregado(7));

        Assert.Equal(1.02, sistema.Memoria.Flota.Buscar(3)!.VolumenUsadoM3, 6);
        Assert.Equal(EstadoPedido.Asignado, sistema.Ventas.ObtenerPedido(7).Estado);
    }

    [Fact]
    public void Recepcion_BufferCircularLleno_RechazaYProcesaElResto()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        ServicioRecepcion recepcion = new ServicioRecepcion(ServicioRecepcion.CrearBuffer(TipoBuffer.Circular, 2), sistema.Ventas);

        Assert.True(recepcion.Recibir(Venta(1, 1, "PEQ-BRI-004", 1)));
        Assert.True(recepcion.Recibir(Venta(2, 3, "REF-HOG-003", 1)));    // sin stock en la sucursal
        Assert.False(recepcion.Recibir(Venta(3, 1, "PEQ-BRI-004", 1)));   // buffer lleno

        ResultadoProcesamiento r = recepcion.ProcesarTodo();

        Assert.Equal(1, r.Procesadas);
        Assert.Equal(1, r.Fallidas);
        Assert.Equal(1, r.Errores.Cantidad);
        Assert.Equal(0, recepcion.EnEspera);
        Assert.Equal(7, sistema.Memoria.Cola.Cantidad);
    }

    [Fact]
    public void Recargar_ReconstruyeDesdeSqlite()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Ventas.RegistrarVenta(Venta(1, 1, "PEQ-BRI-004", 1));

        sistema.Recargar();

        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM v_pedidos_pendientes"), sistema.Memoria.Cola.Cantidad);
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones WHERE estado = 'APLICADA'"), sistema.Memoria.Pila.Cantidad);
    }
}
