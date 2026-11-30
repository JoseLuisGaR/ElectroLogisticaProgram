// Ruta: src/Electro.Core/Grafos/PasoTrazaDijkstra.cs · Responsable: A
namespace Electro.Core.Grafos;

/// <summary>
/// Una extracción del montículo durante Dijkstra: nodo extraído, su distancia, si la entrada era
/// obsoleta y las relajaciones realizadas, con instantáneas de distancias y predecesores.
/// </summary>
public sealed class PasoTrazaDijkstra
{
    internal PasoTrazaDijkstra(int iteracion, int nodoExtraido, string codigoNodo, double distanciaExtraida, bool obsoleta,
        string relajaciones, double[] distancias, int[] predecesores)
    {
        Iteracion = iteracion;
        NodoExtraido = nodoExtraido;
        CodigoNodo = codigoNodo;
        DistanciaExtraida = distanciaExtraida;
        Obsoleta = obsoleta;
        Relajaciones = relajaciones;
        Distancias = distancias;
        Predecesores = predecesores;
    }

    /// <summary>Número de extracción (cuenta también las entradas obsoletas).</summary>
    public int Iteracion { get; }

    public int NodoExtraido { get; }

    public string CodigoNodo { get; }

    public double DistanciaExtraida { get; }

    /// <summary>true si la entrada se descartó por inserción perezosa.</summary>
    public bool Obsoleta { get; }

    /// <summary>Texto como «ACO-CEN: ∞→10; DOM-03: ∞→6»; vacío si no hubo mejoras.</summary>
    public string Relajaciones { get; }

    /// <summary>Copia de las distancias después de esta iteración.</summary>
    public double[] Distancias { get; }

    /// <summary>Copia de los predecesores después de esta iteración (−1 = sin predecesor).</summary>
    public int[] Predecesores { get; }
}
