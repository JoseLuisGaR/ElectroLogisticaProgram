// Ruta: src/Electro.Core/Servicios/ServicioRutas.cs · Responsable: A
using System;
using System.Collections.Generic;
using System.Globalization;
using Electro.Core.Auditoria;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;

namespace Electro.Core.Servicios;

/// <summary>
/// Red logística y ruteo: caminos mínimos con traza, planificación de la ruta de un vehículo
/// (Dijkstra + vecino más cercano, guardada en ruta_paradas) y ruteo dinámico.
/// </summary>
/// <remarks>
/// Un cambio de tramo hace dos transacciones: (1) persistir el tramo → COMMIT → actualizar el
/// grafo; (2) con el grafo ya actualizado, recalcular solo las rutas afectadas, guardarlas como
/// rutas nuevas (id_ruta_anterior) y marcar las anteriores como RECALCULADA → COMMIT → reemplazarlas
/// en memoria. Si la segunda transacción fallara, la base y el grafo siguen coherentes y las rutas
/// anteriores permanecen vigentes.
/// </remarks>
public sealed class ServicioRutas
{
    private readonly IRedDao _red;
    private readonly IRutaDao _rutas;
    private readonly IFlotaDao _flota;
    private readonly EjecutorTransaccional _ejecutor;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;
    private readonly BitacoraAuditoria _auditoria;

    /// <summary>Velocidad promedio supuesta (km/min ≈ 30 km/h) para estimar la distancia de un tramo creado desde la matriz.</summary>
    public const double KmPorMinutoEstimado = 0.5;

    public ServicioRutas(IRedDao red, IRutaDao rutas, IFlotaDao flota, IFabricaConexiones fabrica, EstadoMemoria memoria, IReloj reloj,
        BitacoraAuditoria? auditoria = null)
    {
        _auditoria = auditoria ?? new BitacoraAuditoria(Validar.NoNulo(reloj, "reloj"));
        _red = Validar.NoNulo(red, "red");
        _rutas = Validar.NoNulo(rutas, "rutas");
        _flota = Validar.NoNulo(flota, "flota");
        _ejecutor = new EjecutorTransaccional(Validar.NoNulo(fabrica, "fabrica"));
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public ResultadoDijkstra CalcularDesde(long idNodoOrigen, bool registrarTraza) =>
        Dijkstra.Ejecutar(_memoria.Grafo, Indice(idNodoOrigen), registrarTraza);

    public ResultadoCamino Camino(long idNodoOrigen, long idNodoDestino) =>
        Dijkstra.Ejecutar(_memoria.Grafo, Indice(idNodoOrigen)).CaminoA(Indice(idNodoDestino));

    /// <summary>
    /// Ruta para los envíos asignados al vehículo, saliendo del nodo de su almacén base. Si el
    /// vehículo ya tenía una ruta activa, la nueva la reemplaza (la anterior queda RECALCULADA).
    /// </summary>
    public RutaPlanificada PlanificarRutaVehiculo(long idVehiculo)
    {
        Vehiculo vehiculo = _memoria.Flota.Buscar(idVehiculo) ?? throw new EntidadNoEncontradaException("vehículo", Texto(idVehiculo));
        int origen = Indice(NodoDelAlmacen(vehiculo.IdAlmacenBase));
        ArregloDinamico<DestinoEntrega> destinos = new ArregloDinamico<DestinoEntrega>();
        foreach (AsignacionVigente asignacion in _flota.ObtenerAsignacionesVigentes())
        {
            if (asignacion.IdVehiculo == idVehiculo)
            {
                destinos.Agregar(new DestinoEntrega(Indice(asignacion.IdNodoDestino), asignacion.IdEnvio));
            }
        }
        if (destinos.Cantidad == 0)
        {
            throw new DatosInvalidosException("vehiculo", $"el vehículo {vehiculo.Placa} no tiene envíos asignados.");
        }
        RutaPlanificada ruta = VecinoMasCercano.Planificar(_memoria.Grafo, idVehiculo, origen, destinos.ACopia(), destinos.Cantidad);
        RutaPlanificada? anterior = _memoria.Ruteador.BuscarPorVehiculo(idVehiculo);
        DateTime ahora = _reloj.Ahora;
        long idRuta = _ejecutor.Ejecutar((c, t) =>
        {
            if (anterior != null)
            {
                _rutas.MarcarRecalculada(c, t, anterior.IdRuta);
            }
            return _rutas.InsertarRuta(c, t, ruta, _memoria.Grafo, ahora, anterior?.IdRuta);
        });
        ruta.IdRuta = idRuta;
        if (anterior != null)
        {
            _memoria.Ruteador.Reemplazar(anterior.IdRuta, ruta);
        }
        else
        {
            _memoria.Ruteador.Registrar(ruta);
        }
        return ruta;
    }

    public HojaDeRuta HojaDeRuta(long idRuta)
    {
        RutaPlanificada ruta = _memoria.Ruteador.Buscar(idRuta) ?? throw new EntidadNoEncontradaException("ruta activa", Texto(idRuta));
        string placa = _memoria.Flota.Buscar(ruta.IdVehiculo)?.Placa ?? Texto(ruta.IdVehiculo);
        return GeneradorHojaDeRuta.Generar(_memoria.Grafo, ruta, placa, _reloj.Ahora, GuiaDeEnvio);
    }

    /// <summary>
    /// Conecta dos nodos con un tramo nuevo (modifica la red y, por lo tanto, las rutas): persiste el
    /// tramo → COMMIT → lo enlaza en la lista de adyacencia → recalcula solo las rutas a las que el
    /// tramo nuevo acorta algún destino (mismo criterio que la apertura de un tramo).
    /// </summary>
    public ResultadoRecalculo ConectarTramo(long idNodoOrigen, long idNodoDestino, double distanciaKm, double costo)
    {
        string accion = $"Conectar tramo {CodigoNodo(idNodoOrigen)} → {CodigoNodo(idNodoDestino)}";
        return _auditoria.Auditar(CategoriaAuditoria.Rutas, accion, () =>
        {
            Validar.Positivo(distanciaKm, "distanciaKm");
            Validar.Positivo(costo, "costo");
            int origen = Indice(idNodoOrigen);
            int destino = Indice(idNodoDestino);
            if (origen == destino)
            {
                throw new DatosInvalidosException("destino", "un tramo no puede iniciar y terminar en el mismo nodo.");
            }
            if (_memoria.Grafo.BuscarTramoEntre(origen, destino) != null)
            {
                throw new DatosInvalidosException("tramo", "ya existe un tramo con ese origen y destino; modifique su costo o ábralo.");
            }
            DateTime ahora = _reloj.Ahora;
            long idTramo = _ejecutor.Ejecutar((c, t) => _red.InsertarTramo(c, t, idNodoOrigen, idNodoDestino, distanciaKm, costo, ahora));
            _memoria.Grafo.AgregarArista(idTramo, idNodoOrigen, idNodoDestino, distanciaKm, costo, true);
            return Recalcular(idTramo, double.PositiveInfinity, TipoCambioTramo.Conexion);
        }, r => DescribirRecalculo(r));
    }

    /// <summary>Matriz de adyacencia actual de la red (vista densa de la lista de adyacencia).</summary>
    public MatrizAdyacencia Matriz() => _memoria.Grafo.AMatriz();

    /// <summary>Red actual como grafo ponderado no dirigido (cada par de tramos A ⇄ B es una arista en km).</summary>
    public GrafoNoDirigido RedNoDirigida() => GrafoNoDirigido.Desde(_memoria.Grafo);

    /// <summary>
    /// Edita la celda [origen, destino] de la matriz de adyacencia. <paramref name="nuevoCosto"/> null
    /// (o ≤ 0) significa «sin conexión»: cierra el tramo si existe. Un costo en una celda vacía conecta
    /// un tramo nuevo (distancia estimada con <see cref="KmPorMinutoEstimado"/>); en una celda con tramo
    /// lo abre si estaba cerrado y cambia su costo. Devuelve los recálculos hechos (puede ser vacío).
    /// </summary>
    public ResultadoRecalculo[] ModificarCeldaMatriz(long idNodoOrigen, long idNodoDestino, double? nuevoCosto)
    {
        int origen = Indice(idNodoOrigen);
        int destino = Indice(idNodoDestino);
        if (origen == destino)
        {
            throw new DatosInvalidosException("celda", "la diagonal de la matriz (un nodo consigo mismo) no se puede editar.");
        }
        AristaVial? tramo = _memoria.Grafo.BuscarTramoEntre(origen, destino);
        bool quitar = nuevoCosto == null || nuevoCosto.Value <= 0;
        ArregloDinamico<ResultadoRecalculo> cambios = new ArregloDinamico<ResultadoRecalculo>();
        if (tramo == null)
        {
            if (!quitar)
            {
                double km = Math.Round(nuevoCosto!.Value * KmPorMinutoEstimado, 2);
                cambios.Agregar(ConectarTramo(idNodoOrigen, idNodoDestino, km > 0 ? km : 0.01, nuevoCosto.Value));
            }
            return cambios.ACopia();
        }
        if (quitar)
        {
            if (tramo.Habilitada)
            {
                cambios.Agregar(CerrarTramo(tramo.IdTramo));
            }
            return cambios.ACopia();
        }
        if (!tramo.Habilitada)
        {
            cambios.Agregar(AbrirTramo(tramo.IdTramo));
        }
        if (Math.Abs(tramo.Costo - nuevoCosto!.Value) > 1e-9)
        {
            cambios.Agregar(CambiarCostoTramo(tramo.IdTramo, nuevoCosto.Value));
        }
        return cambios.ACopia();
    }

    public ResultadoRecalculo CerrarTramo(long idTramo) =>
        _auditoria.Auditar(CategoriaAuditoria.Rutas, $"Cerrar tramo T{Texto(idTramo)}", () => CerrarTramoInterno(idTramo), DescribirRecalculo);

    public ResultadoRecalculo AbrirTramo(long idTramo) =>
        _auditoria.Auditar(CategoriaAuditoria.Rutas, $"Abrir tramo T{Texto(idTramo)}", () => AbrirTramoInterno(idTramo), DescribirRecalculo);

    public ResultadoRecalculo CambiarCostoTramo(long idTramo, double nuevoCosto) =>
        _auditoria.Auditar(CategoriaAuditoria.Rutas, $"Cambiar costo de T{Texto(idTramo)} a {nuevoCosto.ToString("F1", CultureInfo.InvariantCulture)} min",
            () => CambiarCostoInterno(idTramo, nuevoCosto), DescribirRecalculo);

    private ResultadoRecalculo CerrarTramoInterno(long idTramo)
    {
        AristaVial tramo = Tramo(idTramo);
        if (!tramo.Habilitada)
        {
            throw new DatosInvalidosException("tramo", $"el tramo {idTramo} ya está cerrado.");
        }
        DateTime ahora = _reloj.Ahora;
        _ejecutor.Ejecutar((c, t) => _red.CambiarHabilitado(c, t, idTramo, false, ahora));
        _memoria.Grafo.CerrarTramo(idTramo);
        return Recalcular(idTramo, tramo.Costo, TipoCambioTramo.Cierre);
    }

    private ResultadoRecalculo AbrirTramoInterno(long idTramo)
    {
        AristaVial tramo = Tramo(idTramo);
        if (tramo.Habilitada)
        {
            throw new DatosInvalidosException("tramo", $"el tramo {idTramo} ya está abierto.");
        }
        DateTime ahora = _reloj.Ahora;
        _ejecutor.Ejecutar((c, t) => _red.CambiarHabilitado(c, t, idTramo, true, ahora));
        _memoria.Grafo.AbrirTramo(idTramo);
        return Recalcular(idTramo, tramo.Costo, TipoCambioTramo.Apertura);
    }

    private ResultadoRecalculo CambiarCostoInterno(long idTramo, double nuevoCosto)
    {
        Validar.Positivo(nuevoCosto, "nuevoCosto");
        AristaVial tramo = Tramo(idTramo);
        double anterior = tramo.Costo;
        if (anterior == nuevoCosto)
        {
            throw new DatosInvalidosException("nuevoCosto", "es igual al costo actual del tramo.");
        }
        DateTime ahora = _reloj.Ahora;
        _ejecutor.Ejecutar((c, t) => _red.ActualizarCosto(c, t, idTramo, nuevoCosto, ahora));
        _memoria.Grafo.CambiarCosto(idTramo, nuevoCosto);
        return Recalcular(idTramo, anterior, TipoCambioTramo.CambioCosto);
    }

    public IEnumerable<NodoDistribucion> Nodos() => _memoria.Grafo.Nodos();

    public IEnumerable<AristaVial> Tramos() => _memoria.Grafo.Aristas();

    public IEnumerable<RutaPlanificada> RutasActivas() => _memoria.Ruteador.Rutas();

    private ResultadoRecalculo Recalcular(long idTramo, double costoAnterior, TipoCambioTramo tipo)
    {
        ResultadoRecalculo resultado = _memoria.Ruteador.CalcularRecalculo(idTramo, costoAnterior, tipo);
        if (resultado.CantidadAfectadas == 0)
        {
            _memoria.Ruteador.RefrescarArboles(idTramo, costoAnterior, tipo);
            return resultado;
        }
        DateTime ahora = _reloj.Ahora;
        long[] ids = _ejecutor.Ejecutar((c, t) =>
        {
            long[] nuevos = new long[resultado.CantidadAfectadas];
            for (int i = 0; i < nuevos.Length; i++)
            {
                RutaPlanificada anterior = resultado.RutasAnteriores[i];
                _rutas.MarcarRecalculada(c, t, anterior.IdRuta);
                nuevos[i] = _rutas.InsertarRuta(c, t, resultado.RutasNuevas[i], _memoria.Grafo, ahora, anterior.IdRuta);
            }
            return nuevos;
        });
        for (int i = 0; i < ids.Length; i++)
        {
            long idAnterior = resultado.RutasAnteriores[i].IdRuta;
            resultado.RutasNuevas[i].IdRuta = ids[i];
            _memoria.Ruteador.Reemplazar(idAnterior, resultado.RutasNuevas[i]);
        }
        _memoria.Ruteador.RefrescarArboles(idTramo, costoAnterior, tipo);
        return resultado;
    }

    private static string DescribirRecalculo(ResultadoRecalculo r) =>
        $"{r.RutasEvaluadas} ruta(s) evaluada(s), {r.CantidadAfectadas} recalculada(s)";

    private string CodigoNodo(long idNodo)
    {
        int indice = _memoria.Grafo.IndiceDe(idNodo);
        return indice >= 0 ? _memoria.Grafo.NodoEn(indice).Codigo : Texto(idNodo);
    }

    private long NodoDelAlmacen(long idAlmacen)
    {
        foreach (Almacen almacen in _red.ObtenerAlmacenes())
        {
            if (almacen.Id == idAlmacen)
            {
                return almacen.IdNodo;
            }
        }
        throw new EntidadNoEncontradaException("almacén", Texto(idAlmacen));
    }

    private string GuiaDeEnvio(long idEnvio)
    {
        foreach (ParClaveValor<string, Paquete> par in _memoria.IndiceGuias.Inorden())
        {
            if (par.Valor.IdEnvio == idEnvio)
            {
                return par.Clave;
            }
        }
        return "envío " + Texto(idEnvio);
    }

    private int Indice(long idNodo)
    {
        int indice = _memoria.Grafo.IndiceDe(idNodo);
        return indice >= 0 ? indice : throw new EntidadNoEncontradaException("nodo", Texto(idNodo));
    }

    private AristaVial Tramo(long idTramo) =>
        _memoria.Grafo.BuscarTramo(idTramo) ?? throw new EntidadNoEncontradaException("tramo", Texto(idTramo));

    private static string Texto(long valor) => valor.ToString(CultureInfo.InvariantCulture);
}
