// Ruta: tests/Electro.Tests/Fase7/CargaMemoriaTests.cs · Responsable: C
using System.Collections.Generic;
using Electro.Core.Contratos;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>Regla 3: tras cualquier secuencia de operaciones, la memoria reconstruida coincide con SQLite.</summary>
public class CargaMemoriaTests
{
    [Fact]
    public void TrasOperacionesMixtas_LaMemoriaReconstruidaCoincideConLaBase()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        SolicitudVenta venta = new SolicitudVenta(2, 2, 5, TipoEntrega.Express);
        venta.AgregarRenglon("CLI-NOR-003", 1);
        sistema.Ventas.RegistrarVenta(venta);
        sistema.Ventas.CancelarPedido(2, "Prueba");
        sistema.Asignacion.AsignarSiguienteLote(3);
        sistema.Catalogo.DarDeBaja("PEQ-CUL-002");
        sistema.Catalogo.CambiarPrecio("REF-FRE-002", 10_999m);
        sistema.Rutas.PlanificarRutaVehiculo(1);
        sistema.Rutas.CerrarTramo(17);
        sistema.Deshacer.Deshacer();   // deshace la cancelación del pedido 2

        SistemaElectro reabierto = bd.AbrirSistema();

        // Cola = pedidos PENDIENTE.
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM v_pedidos_pendientes"), reabierto.Memoria.Cola.Cantidad);
        foreach (ResumenPedido pedido in reabierto.Memoria.Cola)
        {
            Assert.Equal("PENDIENTE", bd.Escalar($"SELECT estado FROM pedidos WHERE id_pedido = {pedido.IdPedido}"));
        }
        // Pila = operaciones APLICADA en el mismo orden LIFO.
        List<long> pila = new List<long>();
        foreach (OperacionRegistrada op in reabierto.Memoria.Pila)
        {
            pila.Add(op.IdOperacion);
        }
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones WHERE estado = 'APLICADA'"), pila.Count);
        Assert.Equal(bd.Contar("SELECT MAX(id_operacion) FROM bitacora_operaciones WHERE estado = 'APLICADA'"), pila[0]);
        // ABB de SKU = productos activos; ABB de guías = envíos no cancelados.
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM electrodomesticos WHERE activo = 1"), reabierto.Memoria.IndiceSku.Cantidad);
        Assert.Null(reabierto.Catalogo.BuscarPorSku("PEQ-CUL-002"));
        Assert.Equal(10_999m, reabierto.Catalogo.BuscarPorSku("REF-FRE-002")!.Precio);
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM envios WHERE estado <> 'CANCELADO'"), reabierto.Memoria.IndiceGuias.Cantidad);
        Assert.True(reabierto.Memoria.IndiceSku.EsValido());
        Assert.True(reabierto.Memoria.IndiceGuias.EsValido());
        // Grafo = tramos con su estado actual.
        foreach (AristaVial tramo in reabierto.Memoria.Grafo.Aristas())
        {
            Assert.Equal(tramo.Habilitada ? 1 : 0, bd.Contar($"SELECT habilitado FROM tramos WHERE id_tramo = {tramo.IdTramo}"));
        }
        // Flota = suma de asignaciones vigentes de envíos activos.
        foreach (Vehiculo vehiculo in reabierto.Memoria.Flota)
        {
            Assert.Equal(sistema.Memoria.Flota.Buscar(vehiculo.Id)!.VolumenUsadoM3, vehiculo.VolumenUsadoM3, 6);
        }
        // Rutas activas.
        Assert.Equal(bd.Contar("SELECT COUNT(*) FROM rutas WHERE estado IN ('PLANIFICADA', 'EN_CURSO')"), reabierto.Memoria.Ruteador.CantidadRutas);
    }

    [Fact]
    public void BaseSinDatos_EstructurasVaciasYConsistentes()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);

        SistemaElectro sistema = bd.AbrirSistema();

        Assert.True(sistema.Memoria.Cola.EstaVacia);
        Assert.True(sistema.Memoria.Pila.EstaVacia);
        Assert.True(sistema.Memoria.IndiceSku.EstaVacio);
        Assert.Equal(0, sistema.Memoria.Grafo.CantidadNodos);
        Assert.Equal(0, sistema.Memoria.Flota.Cantidad);
        Assert.Equal(0, sistema.Memoria.Ruteador.CantidadRutas);
        int pares = 0;
        foreach (ParClaveValor<string, long> conteo in sistema.ConteoTablas())
        {
            Assert.Equal(0, conteo.Valor);
            pares++;
        }
        Assert.Equal(16, pares);
    }
}
