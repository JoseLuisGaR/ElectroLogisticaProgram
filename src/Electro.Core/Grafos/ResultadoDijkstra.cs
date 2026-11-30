// Ruta: src/Electro.Core/Grafos/ResultadoDijkstra.cs · Responsable: A
using System;
using Electro.Core.Caminos;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Grafos;

/// <summary>Árbol de caminos mínimos desde un origen: distancias, predecesores y tramo usado para llegar a cada nodo.</summary>
public sealed class ResultadoDijkstra
{
    internal ResultadoDijkstra(int origen, double[] distancias, int[] predecesores, long[] tramoPredecesor,
        ArregloDinamico<PasoTrazaDijkstra>? traza, int iteraciones, int entradasObsoletas)
    {
        Origen = origen;
        Distancias = distancias;
        Predecesores = predecesores;
        TramoPredecesor = tramoPredecesor;
        Traza = traza;
        Iteraciones = iteraciones;
        EntradasObsoletas = entradasObsoletas;
    }

    public int Origen { get; }

    /// <summary>Costo mínimo a cada nodo; <see cref="double.PositiveInfinity"/> si es inalcanzable.</summary>
    public double[] Distancias { get; }

    /// <summary>Nodo anterior en el camino mínimo; −1 para el origen y los inalcanzables.</summary>
    public int[] Predecesores { get; }

    /// <summary>Id del tramo por el que se llega a cada nodo en el árbol; −1 si no hay.</summary>
    public long[] TramoPredecesor { get; }

    /// <summary>Traza paso a paso (solo si se pidió al ejecutar).</summary>
    public ArregloDinamico<PasoTrazaDijkstra>? Traza { get; }

    /// <summary>Extracciones válidas (nodos definitivos).</summary>
    public int Iteraciones { get; }

    /// <summary>Entradas descartadas por inserción perezosa.</summary>
    public int EntradasObsoletas { get; }

    public bool EsAlcanzable(int destino) => !double.IsPositiveInfinity(Distancias[destino]);

    /// <summary>Camino mínimo al destino reconstruido recursivamente desde los predecesores.</summary>
    public ResultadoCamino CaminoA(int destino) => ReconstructorCamino.Reconstruir(Predecesores, Distancias, Origen, destino);

    /// <summary>true si el tramo pertenece al árbol de caminos mínimos (algún nodo se alcanza por él).</summary>
    public bool TramoEnArbol(long idTramo)
    {
        for (int i = 0; i < TramoPredecesor.Length; i++)
        {
            if (TramoPredecesor[i] == idTramo)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>true si el camino mínimo del origen al destino pasa por el tramo (recorre los predecesores).</summary>
    public bool CaminoUsaTramo(int destino, long idTramo)
    {
        if (!EsAlcanzable(destino))
        {
            return false;
        }
        int actual = destino;
        int pasos = 0;
        while (actual != Origen)
        {
            if (TramoPredecesor[actual] == idTramo)
            {
                return true;
            }
            if (++pasos > Predecesores.Length)
            {
                throw new InvalidOperationException("Los predecesores forman un ciclo.");
            }
            actual = Predecesores[actual];
        }
        return false;
    }

    /// <summary>Suma de kilómetros del camino mínimo al destino (0 si es el origen; ∞ si es inalcanzable).</summary>
    public double DistanciaKmA(int destino, GrafoLogistico grafo)
    {
        if (!EsAlcanzable(destino))
        {
            return double.PositiveInfinity;
        }
        double kilometros = 0;
        int actual = destino;
        int pasos = 0;
        while (actual != Origen)
        {
            if (++pasos > Predecesores.Length)
            {
                throw new InvalidOperationException("Los predecesores forman un ciclo.");
            }
            kilometros += grafo.BuscarTramo(TramoPredecesor[actual])!.DistanciaKm;
            actual = Predecesores[actual];
        }
        return kilometros;
    }
}
