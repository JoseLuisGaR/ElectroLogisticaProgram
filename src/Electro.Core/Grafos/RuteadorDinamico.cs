// Ruta: src/Electro.Core/Grafos/RuteadorDinamico.cs · Responsable: A
using System.Collections.Generic;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Grafos;

/// <summary>
/// Ruteo dinámico: registro de las rutas activas y detección exacta de las afectadas por un
/// cambio en un tramo, para recalcular solo esas.
/// </summary>
/// <remarks>
/// <para>Una ruta solo depende de las distancias desde cada punto de partida que usó (sus árboles
/// de Dijkstra) hacia sus destinos. Si ninguna de esas distancias cambia, el vecino más cercano
/// toma las mismas decisiones por los mismos caminos y la ruta sería idéntica. Con el cambio ya
/// aplicado en el grafo y el tramo u → v de nuevo costo c′:</para>
/// <list type="bullet">
/// <item>Cierre o aumento de costo: afectada si el camino mínimo de algún árbol hacia algún
/// destino pasa por el tramo. Si no pasa, esas distancias no cambian.</item>
/// <item>Apertura o disminución de costo: se ejecuta Dijkstra una vez desde v; afectada si para algún
/// árbol s y destino x se cumple d_s(u) + c′ + d_v(x) &lt; d_s(x), es decir, si el tramo acorta
/// la distancia a un destino.</item>
/// </list>
/// <para>Las rutas no afectadas cuyos árboles sí cambian (el tramo estaba en el árbol o ahora
/// mejora algún nodo intermedio) se refrescan en memoria con el mismo orden de paradas
/// (<see cref="RefrescarArboles"/>), para que los árboles guardados sigan siendo exactos.</para>
/// <para>Costo de la detección: O(R · A · k · V) para R rutas, A árboles y k destinos por ruta,
/// más un Dijkstra O(E log V) en las mejoras; recalcular cuesta O(k · E log V) por ruta afectada.</para>
/// </remarks>
public sealed class RuteadorDinamico
{
    private readonly GrafoLogistico _grafo;
    private readonly ArregloDinamico<RutaPlanificada> _rutas = new ArregloDinamico<RutaPlanificada>();

    public RuteadorDinamico(GrafoLogistico grafo)
    {
        _grafo = Validar.NoNulo(grafo, "grafo");
    }

    public int CantidadRutas => _rutas.Cantidad;

    public void Registrar(RutaPlanificada ruta)
    {
        Validar.NoNulo(ruta, "ruta");
        if (ruta.IdRuta > 0 && Posicion(ruta.IdRuta) >= 0)
        {
            throw new DatosInvalidosException("ruta", $"la ruta {ruta.IdRuta} ya está registrada.");
        }
        _rutas.Agregar(ruta);
    }

    public void Reemplazar(long idRutaAnterior, RutaPlanificada nueva)
    {
        Validar.NoNulo(nueva, "nueva");
        int posicion = Posicion(idRutaAnterior);
        if (posicion < 0)
        {
            throw new EntidadNoEncontradaException("ruta", idRutaAnterior.ToString(CultureInfo.InvariantCulture));
        }
        _rutas[posicion] = nueva;
    }

    public bool Quitar(long idRuta)
    {
        int posicion = Posicion(idRuta);
        if (posicion < 0)
        {
            return false;
        }
        _rutas.EliminarEn(posicion);
        return true;
    }

    public RutaPlanificada? BuscarPorVehiculo(long idVehiculo)
    {
        foreach (RutaPlanificada ruta in _rutas)
        {
            if (ruta.IdVehiculo == idVehiculo)
            {
                return ruta;
            }
        }
        return null;
    }

    public RutaPlanificada? Buscar(long idRuta)
    {
        int posicion = Posicion(idRuta);
        return posicion < 0 ? null : _rutas[posicion];
    }

    public IEnumerable<RutaPlanificada> Rutas() => _rutas;

    /// <summary>Decide si la ruta depende del tramo modificado (ver el criterio en la descripción de la clase).</summary>
    public bool EsAfectada(RutaPlanificada ruta, AristaVial tramo, double costoAnterior, TipoCambioTramo tipo)
    {
        Validar.NoNulo(tramo, "tramo");
        ResultadoDijkstra? desdeV = Mejora(tramo, costoAnterior, tipo) ? Dijkstra.Ejecutar(_grafo, tramo.Destino.Indice) : null;
        return EsAfectada(ruta, tramo, costoAnterior, tipo, desdeV);
    }

    /// <summary>
    /// Evalúa todas las rutas registradas contra el tramo (cuyo cambio ya se aplicó al grafo) y
    /// recalcula las afectadas con el vecino más cercano. No modifica el registro: el servicio
    /// reemplaza las rutas después de persistirlas.
    /// </summary>
    public ResultadoRecalculo CalcularRecalculo(long idTramo, double costoAnterior, TipoCambioTramo tipo)
    {
        AristaVial tramo = TramoExistente(idTramo);
        ResultadoDijkstra? desdeV = Mejora(tramo, costoAnterior, tipo) ? Dijkstra.Ejecutar(_grafo, tramo.Destino.Indice) : null;
        ArregloDinamico<RutaPlanificada> anteriores = new ArregloDinamico<RutaPlanificada>();
        ArregloDinamico<RutaPlanificada> nuevas = new ArregloDinamico<RutaPlanificada>();
        foreach (RutaPlanificada ruta in _rutas)
        {
            if (!EsAfectada(ruta, tramo, costoAnterior, tipo, desdeV))
            {
                continue;
            }
            DestinoEntrega[] destinos = ruta.Destinos();
            anteriores.Agregar(ruta);
            nuevas.Agregar(VecinoMasCercano.Planificar(_grafo, ruta.IdVehiculo, ruta.Origen, destinos, destinos.Length));
        }
        return new ResultadoRecalculo(idTramo, tipo, costoAnterior, tramo.Costo, _rutas.Cantidad, anteriores.ACopia(), nuevas.ACopia());
    }

    /// <summary>
    /// Para las rutas que no se recalculan pero cuyos árboles cambiaron con el tramo, recalcula los
    /// árboles con el mismo orden de paradas (la ruta, su costo y su persistencia no cambian).
    /// Devuelve cuántas rutas se refrescaron.
    /// </summary>
    public int RefrescarArboles(long idTramo, double costoAnterior, TipoCambioTramo tipo)
    {
        AristaVial tramo = TramoExistente(idTramo);
        bool empeora = Empeora(tramo, costoAnterior, tipo);
        int refrescadas = 0;
        for (int i = 0; i < _rutas.Cantidad; i++)
        {
            RutaPlanificada ruta = _rutas[i];
            bool cambiaArbol = false;
            foreach (ResultadoDijkstra arbol in ruta.ArbolesUsados)
            {
                cambiaArbol |= empeora ? arbol.TramoEnArbol(idTramo) : MejoraAlgunNodo(arbol, tramo);
            }
            if (!cambiaArbol)
            {
                continue;
            }
            DestinoEntrega[] enOrden = OrdenActual(ruta);
            RutaPlanificada refrescada = VecinoMasCercano.ReconstruirConOrden(_grafo, ruta.IdVehiculo, ruta.Origen, enOrden, enOrden.Length);
            refrescada.IdRuta = ruta.IdRuta;
            _rutas[i] = refrescada;
            refrescadas++;
        }
        return refrescadas;
    }

    private bool EsAfectada(RutaPlanificada ruta, AristaVial tramo, double costoAnterior, TipoCambioTramo tipo, ResultadoDijkstra? desdeV)
    {
        Validar.NoNulo(ruta, "ruta");
        DestinoEntrega[] destinos = ruta.Destinos();
        if (Empeora(tramo, costoAnterior, tipo))
        {
            foreach (ResultadoDijkstra arbol in ruta.ArbolesUsados)
            {
                foreach (DestinoEntrega destino in destinos)
                {
                    if (arbol.CaminoUsaTramo(destino.IndiceNodo, tramo.IdTramo))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        if (desdeV == null || !tramo.Habilitada)
        {
            return false;
        }
        int u = tramo.Origen.Indice;
        foreach (ResultadoDijkstra arbol in ruta.ArbolesUsados)
        {
            double hastaU = arbol.Distancias[u];
            if (double.IsPositiveInfinity(hastaU))
            {
                continue;
            }
            foreach (DestinoEntrega destino in destinos)
            {
                double desdeVaX = desdeV.Distancias[destino.IndiceNodo];
                if (!double.IsPositiveInfinity(desdeVaX) && hastaU + tramo.Costo + desdeVaX < arbol.Distancias[destino.IndiceNodo])
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool Empeora(AristaVial tramo, double costoAnterior, TipoCambioTramo tipo) =>
        tipo == TipoCambioTramo.Cierre || (tipo == TipoCambioTramo.CambioCosto && tramo.Costo > costoAnterior);

    private static bool Mejora(AristaVial tramo, double costoAnterior, TipoCambioTramo tipo) =>
        tipo == TipoCambioTramo.Apertura || tipo == TipoCambioTramo.Conexion || (tipo == TipoCambioTramo.CambioCosto && tramo.Costo < costoAnterior);

    private static bool MejoraAlgunNodo(ResultadoDijkstra arbol, AristaVial tramo)
    {
        double hastaU = arbol.Distancias[tramo.Origen.Indice];
        return tramo.Habilitada && !double.IsPositiveInfinity(hastaU) && hastaU + tramo.Costo < arbol.Distancias[tramo.Destino.Indice];
    }

    /// <summary>Paradas en su orden actual seguidas de las inalcanzables.</summary>
    private static DestinoEntrega[] OrdenActual(RutaPlanificada ruta)
    {
        DestinoEntrega[] enOrden = new DestinoEntrega[ruta.CantidadParadas + ruta.CantidadInalcanzables];
        int i = 0;
        foreach (ParadaPlanificada parada in ruta.Paradas)
        {
            enOrden[i++] = new DestinoEntrega(parada.IndiceNodo, parada.IdEnvio);
        }
        foreach (DestinoEntrega destino in ruta.Inalcanzables)
        {
            enOrden[i++] = destino;
        }
        return enOrden;
    }

    private AristaVial TramoExistente(long idTramo) =>
        _grafo.BuscarTramo(idTramo) ?? throw new EntidadNoEncontradaException("tramo", idTramo.ToString(CultureInfo.InvariantCulture));

    private int Posicion(long idRuta)
    {
        for (int i = 0; i < _rutas.Cantidad; i++)
        {
            if (_rutas[i].IdRuta == idRuta)
            {
                return i;
            }
        }
        return -1;
    }
}
