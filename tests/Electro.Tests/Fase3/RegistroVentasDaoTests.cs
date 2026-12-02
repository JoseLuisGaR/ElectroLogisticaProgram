// Ruta: tests/Electro.Tests/Fase3/RegistroVentasDaoTests.cs · Responsable: C
using System;
using Electro.Core.Asignacion;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase3;

public class RegistroVentasDaoTests
{
    private static readonly DateTime Fecha = BaseDatosTemporal.FechaPruebas;

    private static SolicitudVenta Solicitud(long cliente, long almacen, params (string Sku, int Cantidad)[] renglones)
    {
        SolicitudVenta s = new SolicitudVenta(cliente, almacen, 4, TipoEntrega.Express);
        foreach ((string sku, int cantidad) in renglones)
        {
            s.AgregarRenglon(sku, cantidad);
        }
        return s;
    }

    private static long Stock(BaseDatosTemporal bd, long almacen, long producto) =>
        bd.Contar($"SELECT stock FROM inventario WHERE id_almacen = {almacen} AND id_electrodomestico = {producto}");

    private static OperacionRegistrada Tope(BaseDatosTemporal bd)
    {
        ArregloDinamico<OperacionRegistrada> aplicadas = new BitacoraDao(bd.Fabrica).ObtenerAplicadasAscendente();
        return aplicadas[aplicadas.Cantidad - 1];
    }

    [Fact]
    public void GeneradorFolios_Formatos()
    {
        Assert.Equal("PED-000013", GeneradorFolios.FolioPedido(13));
        Assert.Equal("EL261106000013", GeneradorFolios.NumeroGuia(13, Fecha));
    }

    [Fact]
    public void RegistrarVenta_EscribeTodoEnUnaTransaccion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stockRefri = Stock(bd, 1, 1);
        long stockLicuadora = Stock(bd, 1, 21);

        ResultadoVenta r = dao.RegistrarVenta(Solicitud(3, 1, ("REF-NOR-001", 1), ("peq-cul-001", 2)), Fecha);

        Assert.Equal(13, r.Pedido.Id);
        Assert.Equal("PED-000013", r.Pedido.Folio);
        Assert.Equal(EstadoPedido.Pendiente, r.Pedido.Estado);
        Assert.Equal(8999m + 2 * 899m, r.Pedido.Total());
        Assert.Equal("EL261106000013", r.Paquete.NumeroGuia);
        Assert.Equal(8, r.Paquete.IdNodoDestino);                     // domicilio del cliente 3
        Assert.Equal(stockRefri - 1, Stock(bd, 1, 1));
        Assert.Equal(stockLicuadora - 2, Stock(bd, 1, 21));
        Assert.Equal(899900, bd.Contar("SELECT precio_unitario_centavos FROM detalle_pedido WHERE id_pedido = 13 AND id_electrodomestico = 1"));
        Assert.Equal(1, bd.Contar("SELECT COUNT(*) FROM historial_estados_pedido WHERE id_pedido = 13 AND estado_nuevo = 'PENDIENTE'"));
        Assert.Equal(15, r.IdOperacion);
        Assert.Equal("VENTA", bd.Escalar("SELECT tipo FROM bitacora_operaciones WHERE id_operacion = 15"));
        Assert.Equal(TipoOperacion.Venta, r.Operacion.Tipo);
        Assert.Equal(2, SerializadorCargas.Deserializar<CargaVenta>(r.Operacion.CargaUtilJson).Lineas.Length);
    }

    [Fact]
    public void RegistrarVenta_SinStock_NoDejaNadaAMedias()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stockMicroondas = Stock(bd, 3, 11);

        // El primer renglón sí tiene stock; el segundo no: todo debe revertirse.
        StockInsuficienteException ex = Assert.Throws<StockInsuficienteException>(() =>
            dao.RegistrarVenta(Solicitud(1, 3, ("COC-CUL-003", 1), ("REF-HOG-003", 1)), Fecha));

        Assert.Equal("REF-HOG-003", ex.Sku);
        Assert.Equal(0, ex.Disponible);
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM envios"));
        Assert.Equal(14, bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones"));
        Assert.Equal(stockMicroondas, Stock(bd, 3, 11));
    }

    [Fact]
    public void RegistrarVenta_SkuOClienteInexistente_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        Assert.Throws<EntidadNoEncontradaException>(() => dao.RegistrarVenta(Solicitud(1, 1, ("NO-EXISTE-01", 1)), Fecha));
        Assert.Throws<EntidadNoEncontradaException>(() => dao.RegistrarVenta(Solicitud(999, 1, ("REF-NOR-001", 1)), Fecha));
        Assert.Throws<EntidadNoEncontradaException>(() => dao.RegistrarVenta(Solicitud(1, 99, ("REF-NOR-001", 1)), Fecha));
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
    }

    [Fact]
    public void CancelarPendiente_DevuelveStockYQuitaDeLaCola()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stock = Stock(bd, 1, 5);

        ResultadoOperacion r = dao.CancelarPedido(2, "Prueba", Fecha);

        Assert.Equal(stock + 1, Stock(bd, 1, 5));
        Assert.Equal("CANCELADO", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 2"));
        Assert.Equal("CANCELADO", bd.Escalar("SELECT estado FROM envios WHERE id_pedido = 2"));
        Assert.Equal(EstadoPedido.Pendiente, r.EstadoAnterior);
        Assert.True(r.Acciones.HasFlag(AccionMemoria.QuitarDeCola));
        Assert.True(r.Acciones.HasFlag(AccionMemoria.QuitarGuia));
        Assert.Null(r.IdVehiculoLiberado);
    }

    [Fact]
    public void CancelarAsignado_AnulaLaAsignacionYLiberaElVehiculo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        ResultadoOperacion r = dao.CancelarPedido(7, "Prueba", Fecha);

        Assert.Equal(3, r.IdVehiculoLiberado);
        Assert.True(r.Acciones.HasFlag(AccionMemoria.LiberarCargaVehiculo));
        Assert.False(r.Acciones.HasFlag(AccionMemoria.QuitarDeCola));
        Assert.Equal(0, bd.Contar("SELECT vigente FROM asignaciones_envio WHERE id_asignacion = 4"));
    }

    [Fact]
    public void CancelarEnRutaODevolverNoEntregado_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        Assert.Throws<DatosInvalidosException>(() => dao.CancelarPedido(9, "Prueba", Fecha));
        Assert.Throws<DatosInvalidosException>(() => dao.DevolverPedido(1, "Prueba", Fecha));
        Assert.Equal(14, bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones"));
    }

    [Fact]
    public void DevolverEntregado_ReingresaStock()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stock = Stock(bd, 3, 23);

        dao.DevolverPedido(10, "Prueba", Fecha);

        Assert.Equal(stock + 1, Stock(bd, 3, 23));
        Assert.Equal("DEVUELTO", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 10"));
    }

    [Fact]
    public void Reasignar_CambiaDeVehiculoYValida()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        ResultadoReasignacion r = dao.ReasignarEnvio(7, 4, Fecha);

        Assert.Equal(3, r.IdVehiculoAnterior);
        Assert.Equal(4, r.IdVehiculoNuevo);
        Assert.Equal(4, bd.Contar("SELECT id_vehiculo FROM asignaciones_envio WHERE id_envio = 7 AND vigente = 1"));
        Assert.Throws<DatosInvalidosException>(() => dao.ReasignarEnvio(7, 4, Fecha));          // mismo vehículo
        Assert.Throws<DatosInvalidosException>(() => dao.ReasignarEnvio(1, 2, Fecha));          // sin asignar
        Assert.Throws<EntidadNoEncontradaException>(() => dao.ReasignarEnvio(7, 99, Fecha));    // vehículo inexistente
    }

    [Fact]
    public void AvanzarEstado_SoloTransicionesValidas()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        Assert.Throws<DatosInvalidosException>(() => dao.AvanzarEstado(1, EstadoPedido.Entregado, Fecha));
        ResultadoOperacion enRuta = dao.AvanzarEstado(7, EstadoPedido.EnRuta, Fecha);
        ResultadoOperacion entregado = dao.AvanzarEstado(7, EstadoPedido.Entregado, Fecha);

        Assert.Equal(EstadoEnvio.EnTransito, enRuta.Paquete.Estado);
        Assert.Equal(EstadoEnvio.Entregado, entregado.Paquete.Estado);
        Assert.Equal(3, entregado.IdVehiculoLiberado);
        Assert.Null(entregado.Operacion);
    }

    [Fact]
    public void AvanzarEstado_AsignadoAEntregado_SeRechazaSinTocarNada()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        Assert.Throws<DatosInvalidosException>(() => dao.AvanzarEstado(7, EstadoPedido.Entregado, Fecha));

        Assert.Equal("ASIGNADO", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 7"));
        Assert.Equal(1, bd.Contar("SELECT vigente FROM asignaciones_envio WHERE id_asignacion = 4"));
    }

    [Fact]
    public void Entregar_AnulaLaAsignacionEnLaMismaTransaccion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);

        dao.AvanzarEstado(7, EstadoPedido.EnRuta, Fecha);
        Assert.Equal(1, bd.Contar("SELECT vigente FROM asignaciones_envio WHERE id_asignacion = 4"));   // en tránsito sigue asignado
        ResultadoOperacion r = dao.AvanzarEstado(7, EstadoPedido.Entregado, Fecha);

        Assert.True(r.Acciones.HasFlag(AccionMemoria.LiberarCargaVehiculo));
        Assert.False(r.SinCambios);
        Assert.Equal(0, bd.Contar("SELECT vigente FROM asignaciones_envio WHERE id_asignacion = 4"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM asignaciones_envio WHERE id_envio = 7 AND vigente = 1"));
    }

    [Fact]
    public void Entregar_DosVeces_NoCambiaNadaLaSegunda()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        dao.AvanzarEstado(9, EstadoPedido.Entregado, Fecha);
        long historial = bd.Contar("SELECT COUNT(*) FROM historial_estados_pedido WHERE id_pedido = 9");

        ResultadoOperacion repetido = dao.AvanzarEstado(9, EstadoPedido.Entregado, Fecha);

        Assert.True(repetido.SinCambios);
        Assert.Equal(AccionMemoria.Ninguna, repetido.Acciones);
        Assert.Null(repetido.IdVehiculoLiberado);
        Assert.Equal(EstadoPedido.Entregado, repetido.EstadoNuevo);
        Assert.Equal(historial, bd.Contar("SELECT COUNT(*) FROM historial_estados_pedido WHERE id_pedido = 9"));
        Assert.Equal("ENTREGADO", bd.Escalar("SELECT estado FROM envios WHERE id_pedido = 9"));
    }

    [Fact]
    public void Revertir_TopeDelDml_DeshaceLaDevolucion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stock = Stock(bd, 3, 20);
        OperacionRegistrada tope = Tope(bd);

        ResultadoReversion r = dao.Revertir(tope, Fecha);

        Assert.Equal(14, tope.IdOperacion);
        Assert.Equal("ENTREGADO", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 12"));
        Assert.Equal(stock - 1, Stock(bd, 3, 20));
        Assert.Equal("REVERTIDA", bd.Escalar("SELECT estado FROM bitacora_operaciones WHERE id_operacion = 14"));
        Assert.NotNull(bd.Escalar("SELECT fecha_reversion FROM bitacora_operaciones WHERE id_operacion = 14"));
        Assert.Equal(AccionMemoria.ActualizarEstadoGuia, r.Acciones);
    }

    [Fact]
    public void Revertir_OperacionQueNoEsElTope_LanzaYNoCambiaNada()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        ArregloDinamico<OperacionRegistrada> aplicadas = new BitacoraDao(bd.Fabrica).ObtenerAplicadasAscendente();
        OperacionRegistrada noTope = aplicadas[aplicadas.Cantidad - 2];   // venta del pedido 6

        Assert.Throws<OperacionNoReversibleException>(() => dao.Revertir(noTope, Fecha));

        Assert.Equal("PENDIENTE", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 6"));
        Assert.Equal(13, bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones WHERE estado = 'APLICADA'"));
    }

    [Fact]
    public void RevertirVenta_PedidoYaEnRuta_EsNoReversible()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        ResultadoVenta venta = dao.RegistrarVenta(Solicitud(2, 1, ("PEQ-BRI-004", 1)), Fecha);
        using (var conexion = bd.Fabrica.Abrir())
        using (var comando = conexion.CreateCommand())
        {
            comando.CommandText = $"UPDATE pedidos SET estado = 'EN_RUTA' WHERE id_pedido = {venta.Pedido.Id}";
            comando.ExecuteNonQuery();
        }

        Assert.Throws<OperacionNoReversibleException>(() => dao.Revertir(venta.Operacion, Fecha));
        Assert.Equal("APLICADA", bd.Escalar($"SELECT estado FROM bitacora_operaciones WHERE id_operacion = {venta.IdOperacion}"));
    }

    [Fact]
    public void RevertirCancelacion_SinStockSuficiente_RevierteTodo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        ResultadoOperacion cancelacion = dao.CancelarPedido(2, "Prueba", Fecha);
        using (var conexion = bd.Fabrica.Abrir())
        using (var comando = conexion.CreateCommand())
        {
            comando.CommandText = "UPDATE inventario SET stock = 0 WHERE id_almacen = 1 AND id_electrodomestico = 5";
            comando.ExecuteNonQuery();
        }

        Assert.Throws<StockInsuficienteException>(() => dao.Revertir(cancelacion.Operacion!, Fecha));

        Assert.Equal("CANCELADO", bd.Escalar("SELECT estado FROM pedidos WHERE id_pedido = 2"));
        Assert.Equal("APLICADA", bd.Escalar($"SELECT estado FROM bitacora_operaciones WHERE id_operacion = {cancelacion.IdOperacion}"));
    }

    [Fact]
    public void Venta_Revertir_RestauraElInventario()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        long stock = Stock(bd, 2, 14);
        ResultadoVenta venta = dao.RegistrarVenta(Solicitud(5, 2, ("CLI-BRI-002", 2)), Fecha);

        ResultadoReversion r = dao.Revertir(venta.Operacion, Fecha);

        Assert.Equal(stock, Stock(bd, 2, 14));
        Assert.Equal("CANCELADO", bd.Escalar($"SELECT estado FROM pedidos WHERE id_pedido = {venta.Pedido.Id}"));
        Assert.True(r.Acciones.HasFlag(AccionMemoria.QuitarDeCola));
        Assert.True(r.Acciones.HasFlag(AccionMemoria.QuitarGuia));
    }

    [Fact]
    public void RevertirReasignacion_VuelveAlVehiculoAnterior()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RegistroVentasDao dao = new RegistroVentasDao(bd.Fabrica);
        ResultadoReasignacion reasignacion = dao.ReasignarEnvio(7, 4, Fecha);

        ResultadoReversion r = dao.Revertir(reasignacion.Operacion, Fecha);

        Assert.Equal(3, bd.Contar("SELECT id_vehiculo FROM asignaciones_envio WHERE id_envio = 7 AND vigente = 1"));
        Assert.Equal(4, r.IdVehiculoOrigen);
        Assert.Equal(3, r.IdVehiculoDestino);
        Assert.Equal(AccionMemoria.MoverCargaVehiculo, r.Acciones);
    }

    [Fact]
    public void FlotaDao_RegistrarAsignaciones_PasaLosPedidosAAsignado()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        FlotaDao flotaDao = new FlotaDao(bd.Fabrica);
        EnvioDao envios = new EnvioDao(bd.Fabrica);
        FlotaVehicular flota = new FlotaVehicular();
        foreach (Vehiculo v in flotaDao.ObtenerVehiculosActivos())
        {
            flota.Agregar(v);
        }
        Paquete[] paquetes = { envios.ObtenerPorPedido(1)!, envios.ObtenerPorPedido(3)! };
        ResultadoAsignacion resultado = FirstFitDecreasing.Asignar(paquetes, 2, flota, idAlmacenBase: 1);

        long[] ids = flotaDao.RegistrarAsignaciones(resultado, Fecha);

        Assert.Equal(2, ids.Length);
        Assert.Equal(2, bd.Contar("SELECT COUNT(*) FROM pedidos WHERE id_pedido IN (1, 3) AND estado = 'ASIGNADO'"));
        Assert.Throws<DatosInvalidosException>(() => flotaDao.RegistrarAsignaciones(resultado, Fecha));   // ya no están disponibles
    }

    [Fact]
    public void Bitacora_AplicadasEnOrdenAscendente()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        ArregloDinamico<OperacionRegistrada> aplicadas = new BitacoraDao(bd.Fabrica).ObtenerAplicadasAscendente();

        Assert.Equal(13, aplicadas.Cantidad);
        for (int i = 1; i < aplicadas.Cantidad; i++)
        {
            Assert.True(aplicadas[i].IdOperacion > aplicadas[i - 1].IdOperacion);
            Assert.NotEqual(4, aplicadas[i].IdOperacion);   // la 4 está REVERTIDA
        }
    }
}
