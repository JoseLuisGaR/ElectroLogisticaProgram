// Ruta: src/Electro.Core/Ordenamiento/ComplejidadOrdenamiento.cs · Responsable: B
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Ordenamiento;

/// <summary>Ficha de complejidad teórica de un algoritmo de ordenamiento.</summary>
public sealed class FichaComplejidad
{
    public FichaComplejidad(string algoritmo, string mejor, string promedio, string peor, string espacio, bool estable, string usoEnElPrograma)
    {
        Algoritmo = algoritmo;
        Mejor = mejor;
        Promedio = promedio;
        Peor = peor;
        Espacio = espacio;
        Estable = estable;
        UsoEnElPrograma = usoEnElPrograma;
    }

    public string Algoritmo { get; }
    public string Mejor { get; }
    public string Promedio { get; }
    public string Peor { get; }
    public string Espacio { get; }
    public bool Estable { get; }
    public string UsoEnElPrograma { get; }
}

/// <summary>Catálogo de los ordenamientos del programa: fichas de complejidad y fábrica para el banco de pruebas.</summary>
public static class ComplejidadOrdenamiento
{
    public static FichaComplejidad[] Fichas() =>
    [
        new FichaComplejidad("QuickSort (mediana de 3, 3 vías)", "O(n)", "O(n log n)", "O(n²) (improbable)", "O(log n)", false,
            "Ordenar pedidos por criterio en pantalla; con claves repetidas (urgencia) la partición de 3 vías llega a O(n)."),
        new FichaComplejidad("MergeSort", "O(n log n)", "O(n log n)", "O(n log n)", "O(n)", true,
            "Cuando se requiere estabilidad (mantener el orden previo entre empates) y para ordenar almacenes por espacio libre."),
        new FichaComplejidad("HeapSort", "O(n log n)", "O(n log n)", "O(n log n)", "O(1)", false,
            "Peor caso garantizado sin memoria extra; misma idea que el montículo de la cola de despacho."),
        new FichaComplejidad("RadixSort LSD", "O(d·(n + b))", "O(d·(n + b))", "O(d·(n + b))", "O(n + b)", true,
            "El más rápido para n grande con clave numérica (precio, peso, CP, urgencia): no compara, cuenta dígitos."),
        new FichaComplejidad("InsertionSort", "O(n)", "O(n²)", "O(n²)", "O(1)", true,
            "Solo referencia para mostrar el crecimiento cuadrático (se limita a n ≤ 10,000).")
    ];

    /// <summary>Los ordenadores que compara el banco de pruebas para un criterio.</summary>
    public static IOrdenador<ResumenPedido>[] Ordenadores(CriterioOrden criterio, bool incluirInsertion = true)
    {
        IOrdenador<ResumenPedido>[] todos =
        [
            new QuickSort3Vias<ResumenPedido>(),
            new MergeSort<ResumenPedido>(),
            new HeapSort<ResumenPedido>(),
            new RadixSortLsd<ResumenPedido>(new ClavePedido(criterio)),
            new Rendimiento.InsertionSort<ResumenPedido>()
        ];
        if (incluirInsertion)
        {
            return todos;
        }
        IOrdenador<ResumenPedido>[] sinInsertion = new IOrdenador<ResumenPedido>[todos.Length - 1];
        for (int i = 0; i < sinInsertion.Length; i++)
        {
            sinInsertion[i] = todos[i];
        }
        return sinInsertion;
    }
}
