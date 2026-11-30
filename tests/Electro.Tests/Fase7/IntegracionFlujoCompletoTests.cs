// Ruta: tests/Electro.Tests/Fase7/IntegracionFlujoCompletoTests.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Grafos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>Flujo de punta a punta sobre SQLite: venta → despacho → ruta → entrega → devolución → deshacer.</summary>
public class IntegracionFlujoCompletoTests
{
    [Fact]
    public void CicloDeVidaCompletoDeUnPedido()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        // 1. Venta urgente: entra a la cola justo detrás del pedido 1 (mismo puntaje, más antiguo) y su guía al ABB.
        SolicitudVenta solicitud = new SolicitudVenta(3, 1, 5, TipoEntrega.Express);
        solicitud.AgregarRenglon("CLI-TEC-004", 2);
        var venta = sistema.Ventas.RegistrarVenta(solicitud);
        long id = venta.Pedido.Id;
        string guia = venta.Paquete.NumeroGuia;
        ResumenPedido[] orden = sistema.Despacho.PendientesPorPrioridad();
        Assert.Equal(1, orden[0].IdPedido);
        Assert.Equal(id, orden[1].IdPedido);
        Assert.NotNull(sistema.Catalogo.BuscarGuia(guia));

        // 2. Despacho del lote (FFD por almacén) y ruta del vehículo del almacén norte.
        sistema.Asignacion.AsignarSiguienteLote(10);
        Assert.False(sistema.Memoria.Cola.Contiene(id));
        RutaPlanificada ruta = sistema.Rutas.PlanificarRutaVehiculo(1);
        bool incluido = false;
        foreach (ParadaPlanificada parada in ruta.Paradas)
        {
            incluido |= parada.IdEnvio == venta.Paquete.IdEnvio;
        }
        Assert.True(incluido);

        // 3. Salida, entrega y devolución; luego se deshace la devolución.
        sistema.Despacho.MarcarEnRuta(id);
        sistema.Despacho.MarcarEntregado(id);
        long stockAntesDevolucion = bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 16");
        sistema.Ventas.DevolverPedido(id, "Prueba de integración");
        Assert.Equal(stockAntesDevolucion + 2, bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 16"));
        sistema.Deshacer.Deshacer();
        Assert.Equal(stockAntesDevolucion, bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 16"));

        // 4. El historial registra toda la secuencia de estados.
        List<EstadoPedido> estados = new List<EstadoPedido>();
        foreach (HistorialEstadoPedido h in sistema.Ventas.Historial(id))
        {
            estados.Add(h.Nuevo);
        }
        Assert.Equal(new[]
        {
            EstadoPedido.Pendiente, EstadoPedido.Asignado, EstadoPedido.EnRuta, EstadoPedido.Entregado,
            EstadoPedido.Devuelto, EstadoPedido.Entregado
        }, estados.ToArray());
        Assert.Equal(EstadoEnvio.Entregado, sistema.Catalogo.BuscarGuia(guia)!.Estado);

        // 5. Tras reabrir, todo sigue coherente.
        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.Equal(EstadoPedido.Entregado, reabierto.Ventas.ObtenerPedido(id).Estado);
        Assert.True(reabierto.Respaldo.VerificarIntegridad().Correcta);
    }

    [Fact]
    public void ReceptionYVentasMasivas_ConservanLaIntegridad()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        string[] skus = { "PEQ-BRI-004", "PEQ-CUL-001", "PEQ-CUL-002", "CLI-TEC-004" };
        SolicitudVenta[] solicitudes = Electro.Core.Rendimiento.GeneradorDatos.GenerarSolicitudes(60, 7, new long[] { 1, 2, 3, 4, 5 }, skus, 1);
        int procesadas = 0;
        foreach (SolicitudVenta s in solicitudes)
        {
            if (!sistema.Recepcion.Recibir(s))
            {
                procesadas += sistema.Recepcion.ProcesarTodo().Procesadas;
                sistema.Recepcion.Recibir(s);
            }
        }
        procesadas += sistema.Recepcion.ProcesarTodo().Procesadas;

        Assert.Equal(12 + procesadas, bd.Contar("SELECT COUNT(*) FROM pedidos"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM inventario WHERE stock < 0"));
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM v_pedidos_pendientes"), sistema.Memoria.Cola.Cantidad);
        Assert.True(sistema.Respaldo.VerificarIntegridad().Correcta);
    }
}
