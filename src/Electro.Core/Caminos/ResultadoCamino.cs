// Ruta: src/Electro.Core/Caminos/ResultadoCamino.cs · Responsable: B
using System;

namespace Electro.Core.Caminos;

/// <summary>
/// Camino mínimo de un origen a un destino (índices densos del grafo) o el resultado explícito
/// de que el destino es inalcanzable.
/// </summary>
public sealed class ResultadoCamino
{
    internal ResultadoCamino(bool alcanzable, int origen, int destino, double costoTotal, int[] nodos, int profundidadRecursion, string motivo)
    {
        Alcanzable = alcanzable;
        Origen = origen;
        Destino = destino;
        CostoTotal = costoTotal;
        Nodos = nodos;
        ProfundidadRecursion = profundidadRecursion;
        Motivo = motivo;
    }

    public bool Alcanzable { get; }

    public int Origen { get; }

    public int Destino { get; }

    /// <summary>Costo del camino; <see cref="double.PositiveInfinity"/> si es inalcanzable.</summary>
    public double CostoTotal { get; }

    /// <summary>Índices de origen a destino; vacío si es inalcanzable.</summary>
    public int[] Nodos { get; }

    public int Longitud => Nodos.Length;

    /// <summary>Llamadas recursivas anidadas que usó la reconstrucción (= nodos del camino).</summary>
    public int ProfundidadRecursion { get; }

    /// <summary>Explicación cuando el destino es inalcanzable; vacío si hay camino.</summary>
    public string Motivo { get; }

    public static ResultadoCamino Inalcanzable(int origen, int destino, string motivo) =>
        new ResultadoCamino(false, origen, destino, double.PositiveInfinity, Array.Empty<int>(), 0, motivo);
}
