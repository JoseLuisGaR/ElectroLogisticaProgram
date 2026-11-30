// Ruta: src/Electro.Core/Grafos/RutaPlanificada.cs · Responsable: A
using Electro.Core.Caminos;

namespace Electro.Core.Grafos;

/// <summary>Destino a visitar: nodo del grafo y envío que se entrega ahí (si lo hay).</summary>
public sealed class DestinoEntrega
{
    public DestinoEntrega(int indiceNodo, long? idEnvio)
    {
        IndiceNodo = indiceNodo;
        IdEnvio = idEnvio;
    }

    public int IndiceNodo { get; }

    public long? IdEnvio { get; }
}

/// <summary>Parada de una ruta, con el camino mínimo desde la parada anterior.</summary>
public sealed class ParadaPlanificada
{
    internal ParadaPlanificada(int orden, int indiceNodo, long? idEnvio, double costoDesdeAnterior, double distanciaKmDesdeAnterior,
        double costoAcumulado, ResultadoCamino camino)
    {
        Orden = orden;
        IndiceNodo = indiceNodo;
        IdEnvio = idEnvio;
        CostoDesdeAnterior = costoDesdeAnterior;
        DistanciaKmDesdeAnterior = distanciaKmDesdeAnterior;
        CostoAcumulado = costoAcumulado;
        Camino = camino;
    }

    /// <summary>1, 2, 3…</summary>
    public int Orden { get; }

    public int IndiceNodo { get; }

    public long? IdEnvio { get; }

    public double CostoDesdeAnterior { get; }

    public double DistanciaKmDesdeAnterior { get; }

    public double CostoAcumulado { get; }

    /// <summary>Recorrido nodo a nodo desde la parada anterior (o el origen).</summary>
    public ResultadoCamino Camino { get; }
}

/// <summary>
/// Ruta de un vehículo: paradas en orden, destinos inalcanzables y los árboles de Dijkstra que se
/// usaron (uno por punto de partida). Esos árboles permiten decidir, ante un cambio en un tramo,
/// si la ruta está afectada sin recalcularla.
/// </summary>
public sealed class RutaPlanificada
{
    private readonly DestinoEntrega[] _destinos;

    internal RutaPlanificada(long idVehiculo, int origen, ParadaPlanificada[] paradas, DestinoEntrega[] inalcanzables,
        ResultadoDijkstra[] arbolesUsados, DestinoEntrega[] destinos)
    {
        IdVehiculo = idVehiculo;
        Origen = origen;
        Paradas = paradas;
        Inalcanzables = inalcanzables;
        ArbolesUsados = arbolesUsados;
        _destinos = destinos;
        double costo = 0;
        double kilometros = 0;
        foreach (ParadaPlanificada parada in paradas)
        {
            costo += parada.CostoDesdeAnterior;
            kilometros += parada.DistanciaKmDesdeAnterior;
        }
        CostoTotal = costo;
        DistanciaTotalKm = kilometros;
    }

    /// <summary>Id en la tabla rutas; 0 mientras no se haya persistido.</summary>
    public long IdRuta { get; internal set; }

    public long IdVehiculo { get; }

    public int Origen { get; }

    public ParadaPlanificada[] Paradas { get; }

    public int CantidadParadas => Paradas.Length;

    public DestinoEntrega[] Inalcanzables { get; }

    public int CantidadInalcanzables => Inalcanzables.Length;

    public double CostoTotal { get; }

    public double DistanciaTotalKm { get; }

    public ResultadoDijkstra[] ArbolesUsados { get; }

    public int CantidadArboles => ArbolesUsados.Length;

    /// <summary>Copia de los destinos originales, para volver a planificar.</summary>
    public DestinoEntrega[] Destinos()
    {
        DestinoEntrega[] copia = new DestinoEntrega[_destinos.Length];
        for (int i = 0; i < copia.Length; i++)
        {
            copia[i] = _destinos[i];
        }
        return copia;
    }
}
