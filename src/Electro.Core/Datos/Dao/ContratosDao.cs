// Ruta: src/Electro.Core/Datos/Dao/ContratosDao.cs · Responsable: C
// Contratos de la capa de acceso a datos. Fase 3; en la Fase 4 se agrega ICatalogoDao y en la
// Fase 5 se completan IRedDao e IRutaDao. Los métodos que reciben (conexión, transacción)
// participan en una transacción abierta por EjecutorTransaccional y nunca hacen COMMIT.
using System;
using Electro.Core.Asignacion;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public interface IClienteDao
{
    ArregloDinamico<Cliente> ObtenerTodos();

    Cliente? ObtenerPorId(long idCliente);

    Cliente? ObtenerPorId(SqliteConnection c, SqliteTransaction t, long idCliente);
}

public interface IInventarioDao
{
    int ObtenerStock(long idAlmacen, long idElectrodomestico);

    ArregloDinamico<ExistenciaAlmacen> ObtenerExistencias(long idElectrodomestico);

    /// <summary>Resta stock solo si alcanza (RI-01); si no, lanza StockInsuficienteException.</summary>
    void Descontar(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, string sku, int cantidad);

    void Reponer(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, int cantidad);

    void Establecer(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, int stock);
}

public interface IPedidoDao
{
    /// <summary>Pedido con sus renglones; null si no existe.</summary>
    Pedido? ObtenerPorId(long idPedido);

    Pedido? ObtenerPorId(SqliteConnection c, SqliteTransaction? t, long idPedido);

    ResumenPedido ObtenerResumen(SqliteConnection c, SqliteTransaction? t, long idPedido);

    ArregloDinamico<ResumenPedido> ObtenerPendientesDespacho();

    ArregloDinamico<ResumenPedido> ObtenerResumenes(EstadoPedido? estado);

    ArregloDinamico<HistorialEstadoPedido> ObtenerHistorial(long idPedido);

    EstadoPedido ObtenerEstado(SqliteConnection c, SqliteTransaction t, long idPedido);

    /// <summary>Inserta el pedido PENDIENTE y su primer registro de historial.</summary>
    long Insertar(SqliteConnection c, SqliteTransaction t, long idCliente, long idAlmacen, DateTime fecha,
        int urgencia, TipoEntrega tipo, out string folio);

    void InsertarLinea(SqliteConnection c, SqliteTransaction t, long idPedido, LineaPedido linea);

    /// <summary>
    /// Cambia el estado y registra el historial. Si <paramref name="esperado"/> no es null, el
    /// cambio solo ocurre si el estado actual coincide (control de concurrencia optimista).
    /// </summary>
    void CambiarEstado(SqliteConnection c, SqliteTransaction t, long idPedido, EstadoPedido? esperado,
        EstadoPedido nuevo, string motivo, DateTime fecha);
}

public interface IEnvioDao
{
    Paquete? ObtenerPorGuia(string numeroGuia);

    Paquete? ObtenerPorPedido(long idPedido);

    Paquete? ObtenerPorPedido(SqliteConnection c, SqliteTransaction? t, long idPedido);

    /// <summary>Envíos no cancelados, ordenados por guía (carga del ABB de guías).</summary>
    ArregloDinamico<Paquete> ObtenerActivosOrdenadosPorGuia();

    long Insertar(SqliteConnection c, SqliteTransaction t, long idPedido, long idNodoDestino, DateTime fecha, out string numeroGuia);

    void CambiarEstado(SqliteConnection c, SqliteTransaction t, long idEnvio, EstadoEnvio nuevo);

    Paquete ObtenerPorId(SqliteConnection c, SqliteTransaction? t, long idEnvio);
}

public interface IFlotaDao
{
    ArregloDinamico<Vehiculo> ObtenerVehiculosActivos();

    Vehiculo? ObtenerVehiculo(SqliteConnection c, SqliteTransaction? t, long idVehiculo);

    /// <summary>Asignaciones vigentes de envíos en preparación o en tránsito.</summary>
    ArregloDinamico<AsignacionVigente> ObtenerAsignacionesVigentes();

    AsignacionVigente? ObtenerAsignacionVigente(SqliteConnection c, SqliteTransaction t, long idEnvio);

    /// <summary>Volumen y peso que lleva hoy un vehículo según sus asignaciones vigentes.</summary>
    (double VolumenM3, double PesoKg) CargaActual(SqliteConnection c, SqliteTransaction t, long idVehiculo);

    long InsertarAsignacion(SqliteConnection c, SqliteTransaction t, long idEnvio, long idVehiculo, DateTime fecha);

    void AnularAsignacion(SqliteConnection c, SqliteTransaction t, long idAsignacion);

    void ReactivarAsignacion(SqliteConnection c, SqliteTransaction t, long idAsignacion);

    /// <summary>Transacción completa: inserta las asignaciones y pasa los pedidos a ASIGNADO.</summary>
    long[] RegistrarAsignaciones(ResultadoAsignacion resultado, DateTime fecha);
}

public interface IBitacoraDao
{
    long Registrar(SqliteConnection c, SqliteTransaction t, TipoOperacion tipo, string cargaJson, DateTime fecha);

    /// <summary>Marca REVERTIDA; exige que sea la operación APLICADA de mayor id (LIFO).</summary>
    void MarcarRevertida(SqliteConnection c, SqliteTransaction t, long idOperacion, DateTime fecha);

    ArregloDinamico<OperacionRegistrada> ObtenerAplicadasAscendente();
}

/// <summary>Operaciones de venta completas: cada método es una transacción.</summary>
public interface IRegistroVentasDao
{
    ResultadoVenta RegistrarVenta(SolicitudVenta solicitud, DateTime fecha);

    ResultadoOperacion CancelarPedido(long idPedido, string motivo, DateTime fecha);

    ResultadoOperacion DevolverPedido(long idPedido, string motivo, DateTime fecha);

    ResultadoReasignacion ReasignarEnvio(long idEnvio, long idVehiculoNuevo, DateTime fecha);

    /// <summary>ASIGNADO → EN_RUTA o EN_RUTA → ENTREGADO (no revertible).</summary>
    ResultadoOperacion AvanzarEstado(long idPedido, EstadoPedido nuevo, DateTime fecha);

    ResultadoReversion Revertir(OperacionRegistrada operacion, DateTime fecha);
}

/// <summary>Catálogo de electrodomésticos (Fase 4).</summary>
public interface ICatalogoDao
{
    /// <summary>Productos activos ordenados por SKU (índice ux_electrodomesticos_sku): entrada del ABB.</summary>
    ArregloDinamico<Electrodomestico> ObtenerActivosOrdenadosPorSku();

    Electrodomestico? BuscarPorSku(string sku);

    /// <summary>Consulta parametrizada; solo agrega las condiciones de los filtros presentes.</summary>
    ArregloDinamico<Electrodomestico> Filtrar(FiltroCatalogo filtro);

    ArregloDinamico<string> ObtenerMarcas();

    ArregloDinamico<string> ObtenerCategorias();

    long Insertar(SqliteConnection c, SqliteTransaction t, Electrodomestico e, DateTime fecha);

    /// <summary>Cierra el precio vigente e inserta el nuevo (RI-03).</summary>
    void CambiarPrecio(SqliteConnection c, SqliteTransaction t, long idElectrodomestico, decimal nuevoPrecio, DateTime fecha);

    void DarDeBaja(SqliteConnection c, SqliteTransaction t, long idElectrodomestico);

    /// <summary>Transacción completa: producto, precio vigente y stock inicial en un almacén.</summary>
    long RegistrarProducto(Electrodomestico e, long idAlmacen, int stockInicial, DateTime fecha);

    /// <summary>Transacción completa de <see cref="CambiarPrecio(SqliteConnection, SqliteTransaction, long, decimal, DateTime)"/>.</summary>
    void RegistrarCambioPrecio(long idElectrodomestico, decimal nuevoPrecio, DateTime fecha);

    /// <summary>Transacción completa de <see cref="DarDeBaja(SqliteConnection, SqliteTransaction, long)"/>.</summary>
    void RegistrarBaja(long idElectrodomestico);
}

/// <summary>Red logística: nodos, almacenes y tramos.</summary>
public interface IRedDao
{
    ArregloDinamico<NodoDistribucion> ObtenerNodosOrdenadosPorId();

    ArregloDinamico<Almacen> ObtenerAlmacenes();

    /// <summary>Todos los tramos (abiertos y cerrados) con su costo actual, por id.</summary>
    ArregloDinamico<RegistroTramo> ObtenerTramos();

    void ActualizarCosto(SqliteConnection c, SqliteTransaction t, long idTramo, double nuevoCosto, DateTime fecha);

    void CambiarHabilitado(SqliteConnection c, SqliteTransaction t, long idTramo, bool habilitado, DateTime fecha);

    /// <summary>Conecta dos nodos con un tramo nuevo y abierto; devuelve su id.</summary>
    long InsertarTramo(SqliteConnection c, SqliteTransaction t, long idNodoOrigen, long idNodoDestino, double distanciaKm, double costo, DateTime fecha);

    /// <summary>Ocupación (m³ y piezas) de cada almacén.</summary>
    ArregloDinamico<RegistroOcupacion> ObtenerOcupacion();

    /// <summary>Volumen ocupado de un almacén dentro de la transacción indicada.</summary>
    double VolumenOcupado(SqliteConnection c, SqliteTransaction t, long idAlmacen);
}

/// <summary>Rutas planificadas y sus paradas (tabla ruta_paradas).</summary>
public interface IRutaDao
{
    /// <summary>Inserta la ruta y sus paradas (las inalcanzables al final, con estado INALCANZABLE); devuelve el id.</summary>
    long InsertarRuta(SqliteConnection c, SqliteTransaction t, RutaPlanificada ruta, GrafoLogistico grafo, DateTime fecha, long? idRutaAnterior);

    void MarcarRecalculada(SqliteConnection c, SqliteTransaction t, long idRuta);

    /// <summary>Rutas PLANIFICADA o EN_CURSO.</summary>
    ArregloDinamico<RegistroRuta> ObtenerRutasActivas();

    ArregloDinamico<RegistroParada> ObtenerParadas(long idRuta);

    void ActualizarEstadoParada(SqliteConnection c, SqliteTransaction t, long idParada, string estadoEntrega);
}
