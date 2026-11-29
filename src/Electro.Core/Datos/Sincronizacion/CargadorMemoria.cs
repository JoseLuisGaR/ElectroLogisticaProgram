// Ruta: src/Electro.Core/Datos/Sincronizacion/CargadorMemoria.cs · Responsable: C
// Fase 5: cola, pila, flota, ABB de SKU y de guías, grafo de la red y rutas activas.
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;

namespace Electro.Core.Datos.Sincronizacion;

/// <summary>
/// Reconstruye las estructuras en memoria desde SQLite al iniciar (regla 3): ABB de SKU y de
/// guías (construcción balanceada desde la lista ordenada), cola con los pedidos PENDIENTE, pila
/// con las operaciones APLICADA, flota con su carga vigente, grafo con el costo y estado actual de
/// cada tramo y rutas activas con el orden guardado en ruta_paradas.
/// </summary>
public sealed class CargadorMemoria
{
    private readonly IPedidoDao _pedidos;
    private readonly IBitacoraDao _bitacora;
    private readonly IFlotaDao _flota;
    private readonly ICatalogoDao _catalogo;
    private readonly IEnvioDao _envios;
    private readonly IRedDao _red;
    private readonly IRutaDao _rutas;

    public CargadorMemoria(IFabricaConexiones fabrica)
    {
        Validar.NoNulo(fabrica, "fabrica");
        _pedidos = new PedidoDao(fabrica);
        _bitacora = new BitacoraDao(fabrica);
        _flota = new FlotaDao(fabrica);
        _catalogo = new CatalogoDao(fabrica);
        _envios = new EnvioDao(fabrica);
        _red = new RedDao(fabrica);
        _rutas = new RutaDao(fabrica);
    }

    public EstadoMemoria CargarTodo()
    {
        GrafoLogistico grafo = CargarGrafo();
        return new EstadoMemoria(CargarCola(), CargarPila(), CargarFlota(), CargarCatalogo(), CargarGuias(), grafo, CargarRutas(grafo));
    }

    public void RecargarEn(EstadoMemoria destino)
    {
        Validar.NoNulo(destino, "destino");
        destino.Reemplazar(CargarTodo());
    }

    /// <summary>O(n log n) con n pedidos pendientes.</summary>
    public ColaDespacho CargarCola()
    {
        ColaDespacho cola = new ColaDespacho();
        foreach (ResumenPedido pedido in _pedidos.ObtenerPendientesDespacho())
        {
            cola.Encolar(pedido);
        }
        return cola;
    }

    /// <summary>O(n) con n operaciones aplicadas; quedan en el mismo orden LIFO que la bitácora.</summary>
    public PilaDeshacer CargarPila()
    {
        PilaDeshacer pila = new PilaDeshacer();
        pila.CargarDesdeBitacora(_bitacora.ObtenerAplicadasAscendente());
        return pila;
    }

    /// <summary>Vehículos activos con la suma de sus asignaciones vigentes de envíos activos.</summary>
    public FlotaVehicular CargarFlota()
    {
        FlotaVehicular flota = new FlotaVehicular();
        foreach (Vehiculo vehiculo in _flota.ObtenerVehiculosActivos())
        {
            flota.Agregar(vehiculo);
        }
        foreach (AsignacionVigente asignacion in _flota.ObtenerAsignacionesVigentes())
        {
            flota.Buscar(asignacion.IdVehiculo)?.Cargar(asignacion.VolumenM3, asignacion.PesoKg);
        }
        return flota;
    }

    /// <summary>ABB de SKU construido balanceado desde <c>ORDER BY sku</c>: altura ⌈log₂(n+1)⌉, O(n).</summary>
    public ArbolBinarioBusqueda<string, Electrodomestico> CargarCatalogo()
    {
        ArregloDinamico<Electrodomestico> productos = _catalogo.ObtenerActivosOrdenadosPorSku();
        ParClaveValor<string, Electrodomestico>[] pares = new ParClaveValor<string, Electrodomestico>[productos.Cantidad];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = new ParClaveValor<string, Electrodomestico>(productos[i].Sku, productos[i]);
        }
        ArbolBinarioBusqueda<string, Electrodomestico> arbol = new ArbolBinarioBusqueda<string, Electrodomestico>(new ComparadorTextoOrdinal());
        arbol.ConstruirBalanceado(pares, pares.Length);
        return arbol;
    }

    /// <summary>ABB de guías de envíos no cancelados, construido balanceado desde <c>ORDER BY numero_guia</c>.</summary>
    public ArbolBinarioBusqueda<string, Paquete> CargarGuias()
    {
        ArregloDinamico<Paquete> paquetes = _envios.ObtenerActivosOrdenadosPorGuia();
        ParClaveValor<string, Paquete>[] pares = new ParClaveValor<string, Paquete>[paquetes.Cantidad];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = new ParClaveValor<string, Paquete>(paquetes[i].NumeroGuia, paquetes[i]);
        }
        ArbolBinarioBusqueda<string, Paquete> arbol = new ArbolBinarioBusqueda<string, Paquete>(new ComparadorTextoOrdinal());
        arbol.ConstruirBalanceado(pares, pares.Length);
        return arbol;
    }

    /// <summary>
    /// Grafo con todos los tramos y su costo actual. Los cerrados quedan con Habilitada = false y
    /// Dijkstra los ignora: el grafo efectivo es el de tramos habilitados, y reabrir un tramo no
    /// requiere volver a leer la base.
    /// </summary>
    public GrafoLogistico CargarGrafo()
    {
        ArregloDinamico<NodoDistribucion> nodos = _red.ObtenerNodosOrdenadosPorId();
        GrafoLogistico grafo = new GrafoLogistico(nodos.Cantidad > 0 ? nodos.Cantidad : 1);
        foreach (NodoDistribucion nodo in nodos)
        {
            grafo.AgregarNodo(nodo);
        }
        foreach (RegistroTramo tramo in _red.ObtenerTramos())
        {
            grafo.AgregarArista(tramo.IdTramo, tramo.IdNodoOrigen, tramo.IdNodoDestino, tramo.DistanciaKm, tramo.Costo, tramo.Habilitado);
        }
        grafo.IndexarIds();
        return grafo;
    }

    /// <summary>Rutas PLANIFICADA o EN_CURSO, con sus caminos recalculados en el orden guardado.</summary>
    public RuteadorDinamico CargarRutas(GrafoLogistico grafo)
    {
        Validar.NoNulo(grafo, "grafo");
        RuteadorDinamico ruteador = new RuteadorDinamico(grafo);
        foreach (RegistroRuta registro in _rutas.ObtenerRutasActivas())
        {
            ArregloDinamico<RegistroParada> paradas = _rutas.ObtenerParadas(registro.IdRuta);
            DestinoEntrega[] destinos = new DestinoEntrega[paradas.Cantidad];
            for (int i = 0; i < destinos.Length; i++)
            {
                destinos[i] = new DestinoEntrega(grafo.IndiceDe(paradas[i].IdNodo), paradas[i].IdEnvio);
            }
            RutaPlanificada ruta = VecinoMasCercano.ReconstruirConOrden(grafo, registro.IdVehiculo, grafo.IndiceDe(registro.IdNodoOrigen),
                destinos, destinos.Length);
            ruta.IdRuta = registro.IdRuta;
            ruteador.Registrar(ruta);
        }
        return ruteador;
    }
}
