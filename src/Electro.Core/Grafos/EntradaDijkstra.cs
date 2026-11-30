// Ruta: src/Electro.Core/Grafos/EntradaDijkstra.cs · Responsable: A
using Electro.Core.Contratos;

namespace Electro.Core.Grafos;

/// <summary>
/// Entrada del montículo de Dijkstra: (nodo, distancia tentativa al momento de insertarla). Con
/// inserción perezosa, un nodo puede tener varias entradas; al extraer, las que ya no coinciden
/// con la mejor distancia conocida se descartan como obsoletas.
/// </summary>
public sealed class EntradaDijkstra : IPosicionMonticulo
{
    public EntradaDijkstra(int indice, double distancia)
    {
        Indice = indice;
        Distancia = distancia;
        PosicionMonticulo = -1;
    }

    public int Indice { get; }

    public double Distancia { get; }

    public int PosicionMonticulo { get; set; }
}

/// <summary>Menor distancia primero; a igual distancia, menor índice (orden determinista).</summary>
public sealed class ComparadorEntradaDijkstra : IComparador<EntradaDijkstra>
{
    public int Comparar(EntradaDijkstra x, EntradaDijkstra y)
    {
        int porDistancia = x.Distancia.CompareTo(y.Distancia);
        return porDistancia != 0 ? porDistancia : x.Indice.CompareTo(y.Indice);
    }
}
