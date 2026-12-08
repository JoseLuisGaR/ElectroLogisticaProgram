// Ruta: src/Electro.Core/Grafos/GrafoLogistico.cs · Responsable: A
using System;
using System.Collections.Generic;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Estructuras.Arboles;

namespace Electro.Core.Grafos;

/// <summary>
/// Grafo ponderado dirigido de la red logística con lista de adyacencia: cada
/// <see cref="NodoDistribucion"/> encabeza la lista enlazada de sus <see cref="AristaVial"/> de salida.
/// </summary>
/// <remarks>
/// <para>Los nodos viven en un arreglo que crece a mano; su posición es el índice denso que usan
/// Dijkstra y la reconstrucción del camino. Los ids de SQLite se traducen a índices con un ABB
/// (<c>id → índice</c>) y los tramos se localizan con otro ABB (<c>id de tramo → arista</c>): sin
/// tablas hash. <see cref="IndexarIds"/> reconstruye ambos ABB balanceados después de la carga.</para>
/// <para>Espacio O(V + E). Recorrer las salidas de un nodo cuesta O(grado).</para>
/// </remarks>
public sealed class GrafoLogistico
{
    private NodoDistribucion[] _nodos;
    private ArbolBinarioBusqueda<long, int> _indicePorId = new ArbolBinarioBusqueda<long, int>(new ComparadorEntero64());
    private ArbolBinarioBusqueda<long, AristaVial> _tramos = new ArbolBinarioBusqueda<long, AristaVial>(new ComparadorEntero64());

    public GrafoLogistico(int capacidadInicial = 16)
    {
        Validar.Positivo(capacidadInicial, "capacidadInicial");
        _nodos = new NodoDistribucion[capacidadInicial];
    }

    public int CantidadNodos { get; private set; }

    public int CantidadAristas { get; private set; }

    /// <summary>Agrega un nodo y devuelve su índice denso.</summary>
    public int AgregarNodo(NodoDistribucion nodo)
    {
        Validar.NoNulo(nodo, "nodo");
        if (nodo.Indice != -1)
        {
            throw new DatosInvalidosException("nodo", $"el nodo {nodo.Codigo} ya pertenece a un grafo.");
        }
        if (!_indicePorId.Insertar(nodo.Id, CantidadNodos))
        {
            throw new DatosInvalidosException("nodo", $"ya existe un nodo con id {nodo.Id}.");
        }
        if (CantidadNodos == _nodos.Length)
        {
            NodoDistribucion[] mayor = new NodoDistribucion[_nodos.Length * 2];
            for (int i = 0; i < CantidadNodos; i++)
            {
                mayor[i] = _nodos[i];
            }
            _nodos = mayor;
        }
        nodo.Indice = CantidadNodos;
        _nodos[CantidadNodos] = nodo;
        CantidadNodos++;
        return nodo.Indice;
    }

    /// <summary>Crea la arista y la enlaza al inicio de la lista de adyacencia de su origen (O(1) + O(log E)).</summary>
    public AristaVial AgregarArista(long idTramo, long idNodoOrigen, long idNodoDestino, double distanciaKm, double costo, bool habilitada)
    {
        int origen = IndiceDe(idNodoOrigen);
        int destino = IndiceDe(idNodoDestino);
        if (origen < 0)
        {
            throw new EntidadNoEncontradaException("nodo origen", idNodoOrigen.ToString(CultureInfo.InvariantCulture));
        }
        if (destino < 0)
        {
            throw new EntidadNoEncontradaException("nodo destino", idNodoDestino.ToString(CultureInfo.InvariantCulture));
        }
        AristaVial arista = new AristaVial(idTramo, _nodos[origen], _nodos[destino], distanciaKm, costo, habilitada);
        if (!_tramos.Insertar(idTramo, arista))
        {
            throw new DatosInvalidosException("tramo", $"ya existe un tramo con id {idTramo}.");
        }
        _nodos[origen].EnlazarSalida(arista);
        CantidadAristas++;
        return arista;
    }

    /// <summary>Reconstruye balanceados los ABB de ids y de tramos (sus recorridos inorden ya vienen ordenados).</summary>
    public void IndexarIds()
    {
        _indicePorId = Rebalancear(_indicePorId);
        _tramos = Rebalancear(_tramos);
    }

    /// <summary>Índice denso del nodo con ese id, o −1 si no existe (O(log V)).</summary>
    public int IndiceDe(long idNodo) => _indicePorId.Buscar(idNodo, out int indice) ? indice : -1;

    public NodoDistribucion NodoEn(int indice)
    {
        if (indice < 0 || indice >= CantidadNodos)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de [0, {CantidadNodos}).");
        }
        return _nodos[indice];
    }

    /// <summary>Arista del tramo, o null si no existe (O(log E)).</summary>
    public AristaVial? BuscarTramo(long idTramo) => _tramos.Buscar(idTramo, out AristaVial? arista) ? arista : null;

    /// <summary>Tramo dirigido entre dos índices (abierto o cerrado), o null; recorre la lista de adyacencia en O(grado).</summary>
    public AristaVial? BuscarTramoEntre(int indiceOrigen, int indiceDestino)
    {
        for (AristaVial? arista = NodoEn(indiceOrigen).PrimeraSalida; arista != null; arista = arista.Siguiente)
        {
            if (arista.Destino.Indice == indiceDestino)
            {
                return arista;
            }
        }
        return null;
    }

    /// <summary>Representación alterna de la red como matriz de adyacencia V × V (O(V²) espacio).</summary>
    public MatrizAdyacencia AMatriz() => MatrizAdyacencia.Construir(this);

    public void CerrarTramo(long idTramo)
    {
        AristaVial arista = TramoExistente(idTramo);
        if (!arista.Habilitada)
        {
            throw new DatosInvalidosException("tramo", $"el tramo {idTramo} ya está cerrado.");
        }
        arista.Habilitada = false;
    }

    public void AbrirTramo(long idTramo)
    {
        AristaVial arista = TramoExistente(idTramo);
        if (arista.Habilitada)
        {
            throw new DatosInvalidosException("tramo", $"el tramo {idTramo} ya está abierto.");
        }
        arista.Habilitada = true;
    }

    public void CambiarCosto(long idTramo, double nuevoCosto)
    {
        Validar.Positivo(nuevoCosto, "nuevoCosto");
        TramoExistente(idTramo).Costo = nuevoCosto;
    }

    public IEnumerable<NodoDistribucion> Nodos()
    {
        for (int i = 0; i < CantidadNodos; i++)
        {
            yield return _nodos[i];
        }
    }

    /// <summary>Todas las aristas (abiertas y cerradas), en orden de id de tramo.</summary>
    public IEnumerable<AristaVial> Aristas()
    {
        foreach (ParClaveValor<long, AristaVial> par in _tramos.Inorden())
        {
            yield return par.Valor;
        }
    }

    private AristaVial TramoExistente(long idTramo) =>
        BuscarTramo(idTramo) ?? throw new EntidadNoEncontradaException("tramo", idTramo.ToString(CultureInfo.InvariantCulture));

    private static ArbolBinarioBusqueda<long, T> Rebalancear<T>(ArbolBinarioBusqueda<long, T> arbol)
    {
        ParClaveValor<long, T>[] pares = new ParClaveValor<long, T>[arbol.Cantidad];
        int i = 0;
        foreach (ParClaveValor<long, T> par in arbol.Inorden())
        {
            pares[i++] = par;
        }
        ArbolBinarioBusqueda<long, T> balanceado = new ArbolBinarioBusqueda<long, T>(new ComparadorEntero64());
        balanceado.ConstruirBalanceado(pares, pares.Length);
        return balanceado;
    }
}
