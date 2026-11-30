// Ruta: src/Electro.Core/Caminos/ReconstructorCamino.cs · Responsable: B
using System;
using Electro.Core.Comun;

namespace Electro.Core.Caminos;

/// <summary>
/// Reconstrucción recursiva del camino mínimo a partir del arreglo de predecesores de Dijkstra.
/// </summary>
/// <remarks>
/// <para>Idea: el camino a <c>destino</c> es el camino a <c>predecesor[destino]</c> seguido de
/// <c>destino</c>. La recursión baja hasta el origen y, al regresar, escribe los nodos en orden
/// origen → destino sin tener que invertir la lista.</para>
/// <para>Profundidad máxima = número de nodos del camino ≤ V. Para una red urbana (cientos de
/// nodos) es muy inferior a lo que admite la pila de .NET. Si los predecesores formaran un ciclo
/// (datos corruptos), la profundidad superaría V: se detecta y se informa en lugar de desbordar la pila.</para>
/// <para>Tiempo O(L) y espacio O(L) con L nodos en el camino.</para>
/// </remarks>
public static class ReconstructorCamino
{
    public static ResultadoCamino Reconstruir(int[] predecesores, double[] distancias, int origen, int destino)
    {
        Validar.NoNulo(predecesores, "predecesores");
        Validar.NoNulo(distancias, "distancias");
        int n = predecesores.Length;
        if (distancias.Length != n)
        {
            throw new DatosInvalidosException("distancias", "debe tener la misma longitud que predecesores.");
        }
        if (origen < 0 || origen >= n)
        {
            throw new ArgumentOutOfRangeException(nameof(origen));
        }
        if (destino < 0 || destino >= n)
        {
            throw new ArgumentOutOfRangeException(nameof(destino));
        }
        if (double.IsPositiveInfinity(distancias[destino]))
        {
            return ResultadoCamino.Inalcanzable(origen, destino,
                "No existe un camino con tramos habilitados desde el origen hasta el destino.");
        }

        int[] buffer = new int[n];
        int longitud = 0;
        int profundidadMaxima = 0;
        Recorrer(predecesores, origen, destino, buffer, ref longitud, 1, ref profundidadMaxima);

        int[] nodos = new int[longitud];
        for (int i = 0; i < longitud; i++)
        {
            nodos[i] = buffer[i];
        }
        return new ResultadoCamino(true, origen, destino, distancias[destino], nodos, profundidadMaxima, "");
    }

    private static void Recorrer(int[] predecesores, int origen, int actual, int[] buffer, ref int longitud, int profundidad, ref int profundidadMaxima)
    {
        if (profundidad > predecesores.Length)
        {
            throw new ElectroException("Los predecesores forman un ciclo: el arreglo no proviene de un árbol de caminos mínimos.");
        }
        if (profundidad > profundidadMaxima)
        {
            profundidadMaxima = profundidad;
        }
        if (actual != origen)
        {
            int anterior = predecesores[actual];
            if (anterior < 0)
            {
                throw new ElectroException($"El nodo {actual} tiene distancia finita pero no tiene predecesor.");
            }
            Recorrer(predecesores, origen, anterior, buffer, ref longitud, profundidad + 1, ref profundidadMaxima);
        }
        buffer[longitud++] = actual;
    }
}
