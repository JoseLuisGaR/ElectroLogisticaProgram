// Ruta: src/Electro.Core/Grafos/GrafoNoDirigido.cs · Responsable: A
using System;
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Ordenamiento;

namespace Electro.Core.Grafos;

/// <summary>
/// Calle de la red vista sin dirección: une los nodos A y B (con A de índice menor) y junta los
/// tramos dirigidos A → B («ida») y B → A («vuelta») que existan. Su peso es la distancia en km.
/// </summary>
public sealed class AristaNoDirigida
{
    private readonly AristaVial? _ida;
    private readonly AristaVial? _vuelta;

    internal AristaNoDirigida(int posicion, NodoDistribucion a, NodoDistribucion b, AristaVial? ida, AristaVial? vuelta)
    {
        Posicion = posicion;
        A = a;
        B = b;
        _ida = ida;
        _vuelta = vuelta;
    }

    /// <summary>Posición de la arista dentro del grafo no dirigido (0 … E − 1).</summary>
    public int Posicion { get; }

    /// <summary>Extremo de índice menor.</summary>
    public NodoDistribucion A { get; }

    /// <summary>Extremo de índice mayor.</summary>
    public NodoDistribucion B { get; }

    /// <summary>Peso de la arista: la menor distancia registrada entre los dos sentidos.</summary>
    public double DistanciaKm => _ida == null ? _vuelta!.DistanciaKm : _vuelta == null ? _ida.DistanciaKm : Math.Min(_ida.DistanciaKm, _vuelta.DistanciaKm);

    /// <summary>Costo (min) del tramo A → B, o null si ese sentido no existe.</summary>
    public double? CostoIda => _ida?.Costo;

    /// <summary>Costo (min) del tramo B → A, o null si ese sentido no existe.</summary>
    public double? CostoVuelta => _vuelta?.Costo;

    public long? IdTramoIda => _ida?.IdTramo;

    public long? IdTramoVuelta => _vuelta?.IdTramo;

    /// <summary>Hay tramo en los dos sentidos (calle de doble sentido).</summary>
    public bool DobleSentido => _ida != null && _vuelta != null;

    /// <summary>Se puede transitar al menos en un sentido.</summary>
    public bool Abierta => (_ida?.Habilitada ?? false) || (_vuelta?.Habilitada ?? false);

    /// <summary>Uno de los dos sentidos está cerrado y el otro abierto.</summary>
    public bool ParcialmenteCerrada => DobleSentido && _ida!.Habilitada != _vuelta!.Habilitada;

    /// <summary>Menor costo entre los sentidos abiertos; ∞ si la arista está cerrada.</summary>
    public double CostoMinimo
    {
        get
        {
            double costo = double.PositiveInfinity;
            if (_ida != null && _ida.Habilitada)
            {
                costo = _ida.Costo;
            }
            if (_vuelta != null && _vuelta.Habilitada && _vuelta.Costo < costo)
            {
                costo = _vuelta.Costo;
            }
            return costo;
        }
    }

    /// <summary>Extremo opuesto a <paramref name="indice"/>.</summary>
    public NodoDistribucion Opuesto(int indice) => indice == A.Indice ? B : A;

    public override string ToString() => $"{{{A.Codigo}, {B.Codigo}}} · {DistanciaKm:0.##} km";
}

/// <summary>Resultado de Kruskal: aristas del árbol (o bosque) de expansión mínima y su peso total.</summary>
public sealed class ArbolExpansionMinima
{
    private readonly bool[] _pertenece;

    internal ArbolExpansionMinima(AristaNoDirigida[] aristas, int cantidadAristasGrafo, int componentes)
    {
        Aristas = aristas;
        Componentes = componentes;
        _pertenece = new bool[cantidadAristasGrafo];
        double peso = 0;
        foreach (AristaNoDirigida arista in aristas)
        {
            _pertenece[arista.Posicion] = true;
            peso += arista.DistanciaKm;
        }
        PesoTotalKm = peso;
    }

    /// <summary>Aristas elegidas, en el orden en que Kruskal las aceptó (de menor a mayor km).</summary>
    public AristaNoDirigida[] Aristas { get; }

    public double PesoTotalKm { get; }

    /// <summary>Componentes conexas con los tramos abiertos (1 = toda la red está conectada).</summary>
    public int Componentes { get; }

    /// <summary>Es un árbol (una sola componente) y no un bosque.</summary>
    public bool EsArbol => Componentes == 1;

    public bool Contiene(AristaNoDirigida arista) => arista.Posicion < _pertenece.Length && _pertenece[arista.Posicion];
}

/// <summary>
/// Vista no dirigida y ponderada (km) de la red logística. El <see cref="GrafoLogistico"/> es dirigido
/// porque el costo en minutos puede cambiar según el sentido; para ver la red completa basta con
/// saber qué puntos están unidos por una calle, así que cada par de tramos A → B y B → A se funde en
/// una sola arista {A, B}.
/// </summary>
/// <remarks>
/// <para>Las aristas viven en un arreglo y una matriz V × V de posiciones responde
/// «¿qué arista une i y j?» en O(1) (−1 si ninguna). Construir: O(V² + E).</para>
/// <para><see cref="ArbolMinimo"/> aplica Kruskal: ordena las aristas abiertas por km con
/// <see cref="HeapSort{T}"/> (O(E log E)) y las acepta si unen dos componentes distintas de un
/// conjunto disjunto (unión por rango + compresión de caminos, casi O(1) por operación).</para>
/// </remarks>
public sealed class GrafoNoDirigido
{
    private readonly NodoDistribucion[] _nodos;
    private readonly AristaNoDirigida[] _aristas;
    private readonly int[,] _posicion;

    private GrafoNoDirigido(NodoDistribucion[] nodos, AristaNoDirigida[] aristas, int[,] posicion)
    {
        _nodos = nodos;
        _aristas = aristas;
        _posicion = posicion;
    }

    public int CantidadNodos => _nodos.Length;

    public int CantidadAristas => _aristas.Length;

    /// <summary>Construye la vista a partir del grafo dirigido (tramos abiertos y cerrados).</summary>
    public static GrafoNoDirigido Desde(GrafoLogistico grafo)
    {
        Validar.NoNulo(grafo, "grafo");
        int v = grafo.CantidadNodos;
        NodoDistribucion[] nodos = new NodoDistribucion[v];
        int[,] posicion = new int[v, v];
        for (int i = 0; i < v; i++)
        {
            nodos[i] = grafo.NodoEn(i);
            for (int j = 0; j < v; j++)
            {
                posicion[i, j] = -1;
            }
        }

        AristaNoDirigida[] aristas = new AristaNoDirigida[Math.Max(1, grafo.CantidadAristas)];
        int cantidad = 0;
        foreach (AristaVial tramo in grafo.Aristas())
        {
            int a = Math.Min(tramo.Origen.Indice, tramo.Destino.Indice);
            int b = Math.Max(tramo.Origen.Indice, tramo.Destino.Indice);
            if (a == b || posicion[a, b] >= 0)
            {
                continue;   // lazo (no existe en la red) o par ya fundido desde el otro sentido
            }
            AristaVial? ida = grafo.BuscarTramoEntre(a, b);
            AristaVial? vuelta = grafo.BuscarTramoEntre(b, a);
            aristas[cantidad] = new AristaNoDirigida(cantidad, nodos[a], nodos[b], ida, vuelta);
            posicion[a, b] = cantidad;
            posicion[b, a] = cantidad;
            cantidad++;
        }

        AristaNoDirigida[] exactas = new AristaNoDirigida[cantidad];
        for (int k = 0; k < cantidad; k++)
        {
            exactas[k] = aristas[k];
        }
        return new GrafoNoDirigido(nodos, exactas, posicion);
    }

    public NodoDistribucion Nodo(int indice)
    {
        Revisar(indice);
        return _nodos[indice];
    }

    public AristaNoDirigida Arista(int posicion)
    {
        if (posicion < 0 || posicion >= _aristas.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(posicion), $"Posición {posicion} fuera de [0, {_aristas.Length}).");
        }
        return _aristas[posicion];
    }

    /// <summary>Aristas en orden de construcción (por id del primer tramo).</summary>
    public IEnumerable<AristaNoDirigida> Aristas()
    {
        for (int k = 0; k < _aristas.Length; k++)
        {
            yield return _aristas[k];
        }
    }

    /// <summary>Arista que une i y j (en cualquier orden), o null; O(1).</summary>
    public AristaNoDirigida? Entre(int i, int j)
    {
        Revisar(i);
        Revisar(j);
        int p = _posicion[i, j];
        return p < 0 ? null : _aristas[p];
    }

    /// <summary>Número de aristas abiertas que tocan el nodo.</summary>
    public int Grado(int indice)
    {
        Revisar(indice);
        int grado = 0;
        for (int j = 0; j < _nodos.Length; j++)
        {
            int p = _posicion[indice, j];
            if (p >= 0 && _aristas[p].Abierta)
            {
                grado++;
            }
        }
        return grado;
    }

    public int AristasAbiertas
    {
        get
        {
            int abiertas = 0;
            foreach (AristaNoDirigida arista in _aristas)
            {
                if (arista.Abierta)
                {
                    abiertas++;
                }
            }
            return abiertas;
        }
    }

    /// <summary>Suma de km de las aristas abiertas.</summary>
    public double PesoTotalKm
    {
        get
        {
            double total = 0;
            foreach (AristaNoDirigida arista in _aristas)
            {
                if (arista.Abierta)
                {
                    total += arista.DistanciaKm;
                }
            }
            return total;
        }
    }

    /// <summary>Densidad de un grafo no dirigido: 2E / (V (V − 1)).</summary>
    public double Densidad => _nodos.Length < 2 ? 0 : 2.0 * _aristas.Length / ((double)_nodos.Length * (_nodos.Length - 1));

    /// <summary>Grado promedio con aristas abiertas: 2E / V.</summary>
    public double GradoPromedio => _nodos.Length == 0 ? 0 : 2.0 * AristasAbiertas / _nodos.Length;

    /// <summary>
    /// Aristas que recorre una secuencia de nodos (por ejemplo el camino de Dijkstra o la ruta de un
    /// vehículo). Los pasos sin arista (o que repiten nodo) se omiten.
    /// </summary>
    public AristaNoDirigida[] AristasDeRecorrido(int[] nodos, int cantidad)
    {
        Validar.NoNulo(nodos, "nodos");
        AristaNoDirigida[] usadas = new AristaNoDirigida[Math.Max(0, cantidad - 1)];
        int total = 0;
        for (int k = 1; k < cantidad; k++)
        {
            if (nodos[k - 1] == nodos[k])
            {
                continue;
            }
            AristaNoDirigida? arista = Entre(nodos[k - 1], nodos[k]);
            if (arista != null)
            {
                usadas[total++] = arista;
            }
        }
        AristaNoDirigida[] exactas = new AristaNoDirigida[total];
        for (int k = 0; k < total; k++)
        {
            exactas[k] = usadas[k];
        }
        return exactas;
    }

    /// <summary>Árbol (o bosque) de expansión mínima por km con Kruskal, solo con aristas abiertas.</summary>
    public ArbolExpansionMinima ArbolMinimo()
    {
        AristaNoDirigida[] candidatas = new AristaNoDirigida[_aristas.Length];
        int cantidad = 0;
        foreach (AristaNoDirigida arista in _aristas)
        {
            if (arista.Abierta)
            {
                candidatas[cantidad++] = arista;
            }
        }
        new HeapSort<AristaNoDirigida>().Ordenar(candidatas, cantidad, new ComparadorPorKm());

        int v = _nodos.Length;
        int[] padre = new int[v];
        int[] rango = new int[v];
        for (int i = 0; i < v; i++)
        {
            padre[i] = i;
        }
        AristaNoDirigida[] elegidas = new AristaNoDirigida[Math.Max(0, v - 1)];
        int total = 0;
        int componentes = v;
        for (int k = 0; k < cantidad && total < elegidas.Length; k++)
        {
            int ra = Raiz(padre, candidatas[k].A.Indice);
            int rb = Raiz(padre, candidatas[k].B.Indice);
            if (ra == rb)
            {
                continue;   // cerraría un ciclo
            }
            if (rango[ra] < rango[rb])
            {
                (ra, rb) = (rb, ra);
            }
            padre[rb] = ra;
            if (rango[ra] == rango[rb])
            {
                rango[ra]++;
            }
            elegidas[total++] = candidatas[k];
            componentes--;
        }

        AristaNoDirigida[] exactas = new AristaNoDirigida[total];
        for (int k = 0; k < total; k++)
        {
            exactas[k] = elegidas[k];
        }
        return new ArbolExpansionMinima(exactas, _aristas.Length, componentes);
    }

    private static int Raiz(int[] padre, int x)
    {
        int raiz = x;
        while (padre[raiz] != raiz)
        {
            raiz = padre[raiz];
        }
        while (padre[x] != raiz)   // compresión de caminos
        {
            int siguiente = padre[x];
            padre[x] = raiz;
            x = siguiente;
        }
        return raiz;
    }

    private void Revisar(int indice)
    {
        if (indice < 0 || indice >= _nodos.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de [0, {_nodos.Length}).");
        }
    }

    /// <summary>Km ascendente; a igualdad, la posición (para que Kruskal sea determinista).</summary>
    private sealed class ComparadorPorKm : IComparador<AristaNoDirigida>
    {
        public int Comparar(AristaNoDirigida x, AristaNoDirigida y)
        {
            int porKm = x.DistanciaKm.CompareTo(y.DistanciaKm);
            return porKm != 0 ? porKm : x.Posicion.CompareTo(y.Posicion);
        }
    }
}
