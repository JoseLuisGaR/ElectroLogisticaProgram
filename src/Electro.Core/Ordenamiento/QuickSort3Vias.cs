// Ruta: src/Electro.Core/Ordenamiento/QuickSort3Vias.cs · Responsable: B
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Ordenamiento;

/// <summary>
/// QuickSort con pivote por mediana de tres y partición en tres vías (Dijkstra, «bandera holandesa»).
/// </summary>
/// <remarks>
/// <para><b>Mediana de tres:</b> el pivote es la mediana de los elementos inicial, central y final.
/// Evita el peor caso O(n²) del pivote fijo con datos ya ordenados o invertidos.</para>
/// <para><b>Tres vías:</b> cada partición deja tres zonas: &lt; pivote, = pivote y &gt; pivote. La
/// zona de iguales queda en su lugar definitivo y no se vuelve a procesar. Al ordenar por urgencia
/// (solo 5 valores distintos y muchísimos repetidos), una partición en dos vías seguiría
/// dividiendo bloques de claves iguales y se degradaría hacia O(n²); con tres vías el costo es
/// O(n · k) para k claves distintas, y O(n log n) en general.</para>
/// <para><b>Sin desbordamiento:</b> se hace recursión solo sobre la partición menor y se itera sobre
/// la mayor, así la profundidad de recursión es a lo más ⌊log₂ n⌋.</para>
/// <para>Tiempo O(n log n) esperado; espacio adicional O(log n); no es estable.</para>
/// </remarks>
public sealed class QuickSort3Vias<T> : IOrdenador<T>
{
    public string Nombre => "QuickSort (mediana de 3, 3 vías)";

    /// <summary>Profundidad máxima de recursión alcanzada en la última llamada a <see cref="Ordenar"/>.</summary>
    public int ProfundidadMaximaUltimaEjecucion { get; private set; }

    public void Ordenar(T[] datos, int cantidad, IComparador<T> comparador)
    {
        Validar.NoNulo(datos, "datos");
        Validar.NoNulo(comparador, "comparador");
        if (cantidad < 0 || cantidad > datos.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        ProfundidadMaximaUltimaEjecucion = 0;
        if (cantidad > 1)
        {
            OrdenarRango(datos, 0, cantidad - 1, comparador, 1);
        }
    }

    private void OrdenarRango(T[] a, int inicio, int fin, IComparador<T> comparador, int profundidad)
    {
        if (inicio >= fin)
        {
            return;   // rango de 0 o 1 elementos: ya está ordenado
        }
        if (profundidad > ProfundidadMaximaUltimaEjecucion)
        {
            ProfundidadMaximaUltimaEjecucion = profundidad;
        }
        while (inicio < fin)
        {
            T pivote = MedianaDeTres(a, inicio, fin, comparador);

            // Invariante: [inicio, menores) < pivote; [menores, i) = pivote; (mayores, fin] > pivote.
            int menores = inicio;
            int i = inicio;
            int mayores = fin;
            while (i <= mayores)
            {
                int c = comparador.Comparar(a[i], pivote);
                if (c < 0)
                {
                    Intercambiar(a, menores++, i++);
                }
                else if (c > 0)
                {
                    Intercambiar(a, i, mayores--);
                }
                else
                {
                    i++;
                }
            }

            // Recursión sobre la parte menor; la mayor se procesa en la siguiente vuelta del ciclo.
            if (menores - inicio < fin - mayores)
            {
                OrdenarRango(a, inicio, menores - 1, comparador, profundidad + 1);
                inicio = mayores + 1;
            }
            else
            {
                OrdenarRango(a, mayores + 1, fin, comparador, profundidad + 1);
                fin = menores - 1;
            }
        }
    }

    /// <summary>Ordena a[inicio], a[medio] y a[fin] entre sí y devuelve el valor central.</summary>
    private static T MedianaDeTres(T[] a, int inicio, int fin, IComparador<T> comparador)
    {
        int medio = inicio + (fin - inicio) / 2;
        if (comparador.Comparar(a[medio], a[inicio]) < 0)
        {
            Intercambiar(a, medio, inicio);
        }
        if (comparador.Comparar(a[fin], a[inicio]) < 0)
        {
            Intercambiar(a, fin, inicio);
        }
        if (comparador.Comparar(a[fin], a[medio]) < 0)
        {
            Intercambiar(a, fin, medio);
        }
        return a[medio];
    }

    private static void Intercambiar(T[] a, int i, int j)
    {
        (a[i], a[j]) = (a[j], a[i]);
    }
}
