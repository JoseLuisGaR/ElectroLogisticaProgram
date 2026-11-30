// Ruta: src/Electro.Core/Grafos/Dijkstra.cs · Responsable: A
using System;
using System.Globalization;
using System.Text;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Estructuras.Monticulo;

namespace Electro.Core.Grafos;

/// <summary>
/// Algoritmo de Dijkstra para caminos mínimos desde un origen con costos positivos, usando el
/// <see cref="MonticuloBinario{T}"/> de la Fase 3 con <b>inserción perezosa</b>: en lugar de
/// disminuir la clave de un nodo, se inserta una entrada nueva con la distancia mejorada; al
/// extraer, la entrada se descarta si el nodo ya es definitivo o si su distancia quedó vieja.
/// </summary>
/// <remarks>
/// Complejidad O((V + E) log E) = O(E log V) en tiempo, porque cada relajación exitosa inserta a lo
/// más una entrada (E entradas como máximo), y O(V + E) en espacio. Los tramos cerrados
/// (<see cref="AristaVial.Habilitada"/> = false) se ignoran.
/// </remarks>
public static class Dijkstra
{
    public static ResultadoDijkstra Ejecutar(GrafoLogistico grafo, int origen, bool registrarTraza = false)
    {
        Validar.NoNulo(grafo, "grafo");
        int n = grafo.CantidadNodos;
        if (origen < 0 || origen >= n)
        {
            throw new ArgumentOutOfRangeException(nameof(origen), $"El origen {origen} no está en el grafo.");
        }

        double[] distancias = new double[n];
        int[] predecesores = new int[n];
        long[] tramoPredecesor = new long[n];
        bool[] definitivo = new bool[n];
        for (int i = 0; i < n; i++)
        {
            distancias[i] = double.PositiveInfinity;
            predecesores[i] = -1;
            tramoPredecesor[i] = -1;
        }
        ArregloDinamico<PasoTrazaDijkstra>? traza = registrarTraza ? new ArregloDinamico<PasoTrazaDijkstra>(n) : null;

        MonticuloBinario<EntradaDijkstra> monticulo = new MonticuloBinario<EntradaDijkstra>(new ComparadorEntradaDijkstra(), n);
        distancias[origen] = 0;
        monticulo.Insertar(new EntradaDijkstra(origen, 0));
        int extracciones = 0;
        int validas = 0;
        int obsoletas = 0;

        while (!monticulo.EstaVacia)
        {
            EntradaDijkstra entrada = monticulo.Extraer();
            int u = entrada.Indice;
            extracciones++;
            if (definitivo[u] || entrada.Distancia > distancias[u])
            {
                obsoletas++;
                traza?.Agregar(new PasoTrazaDijkstra(extracciones, u, grafo.NodoEn(u).Codigo, entrada.Distancia, true, "",
                    Copiar(distancias), Copiar(predecesores)));
                continue;
            }
            definitivo[u] = true;
            validas++;

            StringBuilder? relajaciones = registrarTraza ? new StringBuilder() : null;
            foreach (AristaVial arista in grafo.NodoEn(u).Salidas(soloHabilitadas: true))
            {
                int v = arista.Destino.Indice;
                double candidata = distancias[u] + arista.Costo;
                if (candidata < distancias[v])
                {
                    relajaciones?.Append(relajaciones.Length == 0 ? "" : "; ")
                        .Append(arista.Destino.Codigo).Append(": ").Append(Formato(distancias[v])).Append("→").Append(Formato(candidata));
                    distancias[v] = candidata;
                    predecesores[v] = u;
                    tramoPredecesor[v] = arista.IdTramo;
                    monticulo.Insertar(new EntradaDijkstra(v, candidata));
                }
            }
            traza?.Agregar(new PasoTrazaDijkstra(extracciones, u, grafo.NodoEn(u).Codigo, entrada.Distancia, false,
                relajaciones!.ToString(), Copiar(distancias), Copiar(predecesores)));
        }
        return new ResultadoDijkstra(origen, distancias, predecesores, tramoPredecesor, traza, validas, obsoletas);
    }

    /// <summary>«∞» para infinito; entero sin decimales si es exacto; si no, con hasta 2 decimales.</summary>
    internal static string Formato(double valor) =>
        double.IsPositiveInfinity(valor) ? "∞" : valor.ToString("0.##", CultureInfo.InvariantCulture);

    private static double[] Copiar(double[] origen)
    {
        double[] copia = new double[origen.Length];
        for (int i = 0; i < origen.Length; i++)
        {
            copia[i] = origen[i];
        }
        return copia;
    }

    private static int[] Copiar(int[] origen)
    {
        int[] copia = new int[origen.Length];
        for (int i = 0; i < origen.Length; i++)
        {
            copia[i] = origen[i];
        }
        return copia;
    }
}
