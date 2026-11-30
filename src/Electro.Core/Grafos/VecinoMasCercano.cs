// Ruta: src/Electro.Core/Grafos/VecinoMasCercano.cs · Responsable: A
using System;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Grafos;

/// <summary>
/// Orden de paradas para un vehículo con varias entregas: heurística del vecino más cercano sobre
/// las distancias de Dijkstra. Desde la posición actual se ejecuta Dijkstra y se elige el destino
/// pendiente de menor costo; se avanza a él y se repite.
/// </summary>
/// <remarks>
/// <para>Ordenar las paradas de forma óptima es el problema del viajante (TSP), NP-difícil; el
/// vecino más cercano no garantiza el óptimo, pero cada tramo entre paradas sí es un camino mínimo.</para>
/// <para>Complejidad: k ejecuciones de Dijkstra para k destinos, O(k · E log V), más O(k²) para
/// elegir el siguiente destino.</para>
/// <para>Un destino que no se alcanza desde la posición actual con ningún tramo habilitado se
/// reporta en <see cref="RutaPlanificada.Inalcanzables"/>.</para>
/// </remarks>
public static class VecinoMasCercano
{
    public static RutaPlanificada Planificar(GrafoLogistico grafo, long idVehiculo, int origen, DestinoEntrega[] destinos, int cantidad)
    {
        Validar(grafo, origen, destinos, cantidad);
        bool[] pendiente = new bool[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            pendiente[i] = true;
        }
        int restantes = cantidad;
        ArregloDinamico<ParadaPlanificada> paradas = new ArregloDinamico<ParadaPlanificada>(cantidad > 0 ? cantidad : 1);
        ArregloDinamico<DestinoEntrega> inalcanzables = new ArregloDinamico<DestinoEntrega>();
        ArregloDinamico<ResultadoDijkstra> arboles = new ArregloDinamico<ResultadoDijkstra>(cantidad + 1);
        int actual = origen;
        double acumulado = 0;

        while (restantes > 0)
        {
            ResultadoDijkstra arbol = Dijkstra.Ejecutar(grafo, actual);
            arboles.Agregar(arbol);
            int elegido = -1;
            double mejor = double.PositiveInfinity;
            for (int i = 0; i < cantidad; i++)
            {
                if (pendiente[i] && arbol.Distancias[destinos[i].IndiceNodo] < mejor)
                {
                    mejor = arbol.Distancias[destinos[i].IndiceNodo];
                    elegido = i;
                }
            }
            if (elegido < 0)
            {
                for (int i = 0; i < cantidad; i++)
                {
                    if (pendiente[i])
                    {
                        inalcanzables.Agregar(destinos[i]);
                        pendiente[i] = false;
                    }
                }
                break;
            }
            DestinoEntrega destino = destinos[elegido];
            acumulado += mejor;
            paradas.Agregar(new ParadaPlanificada(paradas.Cantidad + 1, destino.IndiceNodo, destino.IdEnvio, mejor,
                arbol.DistanciaKmA(destino.IndiceNodo, grafo), acumulado, arbol.CaminoA(destino.IndiceNodo)));
            pendiente[elegido] = false;
            restantes--;
            actual = destino.IndiceNodo;
        }
        return new RutaPlanificada(idVehiculo, origen, paradas.ACopia(), inalcanzables.ACopia(), arboles.ACopia(), Copiar(destinos, cantidad));
    }

    /// <summary>
    /// Recalcula los caminos respetando un orden de paradas ya decidido (por ejemplo, el guardado
    /// en ruta_paradas al recargar desde SQLite). Los destinos inalcanzables se saltan y se reportan.
    /// </summary>
    public static RutaPlanificada ReconstruirConOrden(GrafoLogistico grafo, long idVehiculo, int origen, DestinoEntrega[] enOrden, int cantidad)
    {
        Validar(grafo, origen, enOrden, cantidad);
        ArregloDinamico<ParadaPlanificada> paradas = new ArregloDinamico<ParadaPlanificada>(cantidad > 0 ? cantidad : 1);
        ArregloDinamico<DestinoEntrega> inalcanzables = new ArregloDinamico<DestinoEntrega>();
        ArregloDinamico<ResultadoDijkstra> arboles = new ArregloDinamico<ResultadoDijkstra>(cantidad + 1);
        int actual = origen;
        double acumulado = 0;
        ResultadoDijkstra? arbol = null;
        for (int i = 0; i < cantidad; i++)
        {
            if (arbol == null || arbol.Origen != actual)
            {
                arbol = Dijkstra.Ejecutar(grafo, actual);
                arboles.Agregar(arbol);
            }
            DestinoEntrega destino = enOrden[i];
            if (!arbol.EsAlcanzable(destino.IndiceNodo))
            {
                inalcanzables.Agregar(destino);
                continue;
            }
            double costo = arbol.Distancias[destino.IndiceNodo];
            acumulado += costo;
            paradas.Agregar(new ParadaPlanificada(paradas.Cantidad + 1, destino.IndiceNodo, destino.IdEnvio, costo,
                arbol.DistanciaKmA(destino.IndiceNodo, grafo), acumulado, arbol.CaminoA(destino.IndiceNodo)));
            actual = destino.IndiceNodo;
        }
        if (arboles.Cantidad == 0)
        {
            arboles.Agregar(Dijkstra.Ejecutar(grafo, origen));
        }
        return new RutaPlanificada(idVehiculo, origen, paradas.ACopia(), inalcanzables.ACopia(), arboles.ACopia(), Copiar(enOrden, cantidad));
    }

    private static void Validar(GrafoLogistico grafo, int origen, DestinoEntrega[] destinos, int cantidad)
    {
        Comun.Validar.NoNulo(grafo, "grafo");
        Comun.Validar.NoNulo(destinos, "destinos");
        if (cantidad < 0 || cantidad > destinos.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        if (origen < 0 || origen >= grafo.CantidadNodos)
        {
            throw new ArgumentOutOfRangeException(nameof(origen));
        }
        for (int i = 0; i < cantidad; i++)
        {
            Comun.Validar.NoNulo(destinos[i], "destino");
            if (destinos[i].IndiceNodo < 0 || destinos[i].IndiceNodo >= grafo.CantidadNodos)
            {
                throw new DatosInvalidosException("destino", $"el índice {destinos[i].IndiceNodo} no pertenece al grafo.");
            }
        }
    }

    private static DestinoEntrega[] Copiar(DestinoEntrega[] origen, int cantidad)
    {
        DestinoEntrega[] copia = new DestinoEntrega[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            copia[i] = origen[i];
        }
        return copia;
    }
}
