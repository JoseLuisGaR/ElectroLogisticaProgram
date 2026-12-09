// Ruta: src/Electro.Core/Ordenamiento/HeapSort.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Ordenamiento;

/// <summary>
/// HeapSort en sitio: construye un montículo de máximos sobre el propio arreglo (Floyd, O(n)) y
/// extrae el máximo n − 1 veces hundiendo la raíz (O(log n) cada vez).
/// </summary>
/// <remarks>
/// <para>Tiempo O(n log n) en el mejor, promedio y peor caso (no se degrada con datos ordenados ni
/// con claves repetidas); espacio extra O(1): es la mejor opción cuando la memoria importa más que
/// la estabilidad. No es estable. El hundimiento es iterativo: sin riesgo de desbordar la pila.</para>
/// <para>Es la misma idea que <c>MonticuloBinario</c> de la cola de despacho, aplicada para ordenar.</para>
/// </remarks>
public sealed class HeapSort<T> : IOrdenador<T>
{
    public string Nombre => "HeapSort";

    public void Ordenar(T[] datos, int cantidad, IComparador<T> comparador)
    {
        Validar.NoNulo(datos, "datos");
        Validar.NoNulo(comparador, "comparador");
        if (cantidad < 0 || cantidad > datos.Length)
        {
            throw new DatosInvalidosException("cantidad", $"debe estar entre 0 y {datos.Length}.");
        }
        for (int i = cantidad / 2 - 1; i >= 0; i--)
        {
            Hundir(datos, i, cantidad, comparador);
        }
        for (int fin = cantidad - 1; fin > 0; fin--)
        {
            (datos[0], datos[fin]) = (datos[fin], datos[0]);
            Hundir(datos, 0, fin, comparador);
        }
    }

    private static void Hundir(T[] datos, int i, int n, IComparador<T> comparador)
    {
        T elemento = datos[i];
        while (true)
        {
            int hijo = 2 * i + 1;
            if (hijo >= n)
            {
                break;
            }
            if (hijo + 1 < n && comparador.Comparar(datos[hijo + 1], datos[hijo]) > 0)
            {
                hijo++;
            }
            if (comparador.Comparar(datos[hijo], elemento) <= 0)
            {
                break;
            }
            datos[i] = datos[hijo];
            i = hijo;
        }
        datos[i] = elemento;
    }
}
