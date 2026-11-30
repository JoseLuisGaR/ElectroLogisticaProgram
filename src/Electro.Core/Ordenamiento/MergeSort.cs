// Ruta: src/Electro.Core/Ordenamiento/MergeSort.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Ordenamiento;

/// <summary>
/// MergeSort descendente (divide y vencerás) con un solo búfer auxiliar de n elementos, reservado
/// una vez por llamada. Es estable: a claves iguales conserva el orden original.
/// </summary>
/// <remarks>
/// Tiempo Θ(n log n) en todos los casos (no depende de la distribución de las claves); espacio
/// adicional O(n) por el búfer más O(log n) de pila: la recursión divide el rango a la mitad, así
/// que su profundidad es ⌈log₂ n⌉ (17 para 100,000 elementos).
/// </remarks>
public sealed class MergeSort<T> : IOrdenador<T>
{
    public string Nombre => "MergeSort";

    public void Ordenar(T[] datos, int cantidad, IComparador<T> comparador)
    {
        Validar.NoNulo(datos, "datos");
        Validar.NoNulo(comparador, "comparador");
        if (cantidad < 0 || cantidad > datos.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        if (cantidad < 2)
        {
            return;
        }
        T[] auxiliar = new T[cantidad];
        OrdenarRango(datos, auxiliar, 0, cantidad - 1, comparador);
    }

    private static void OrdenarRango(T[] a, T[] auxiliar, int inicio, int fin, IComparador<T> comparador)
    {
        if (inicio >= fin)
        {
            return;
        }
        int medio = inicio + (fin - inicio) / 2;
        OrdenarRango(a, auxiliar, inicio, medio, comparador);
        OrdenarRango(a, auxiliar, medio + 1, fin, comparador);
        Mezclar(a, auxiliar, inicio, medio, fin, comparador);
    }

    /// <summary>Mezcla las mitades ordenadas [inicio, medio] y [medio+1, fin] usando el búfer.</summary>
    private static void Mezclar(T[] a, T[] auxiliar, int inicio, int medio, int fin, IComparador<T> comparador)
    {
        for (int k = inicio; k <= fin; k++)
        {
            auxiliar[k] = a[k];
        }
        int i = inicio;
        int j = medio + 1;
        for (int k = inicio; k <= fin; k++)
        {
            if (i > medio)
            {
                a[k] = auxiliar[j++];
            }
            else if (j > fin)
            {
                a[k] = auxiliar[i++];
            }
            else if (comparador.Comparar(auxiliar[j], auxiliar[i]) < 0)
            {
                a[k] = auxiliar[j++];
            }
            else
            {
                a[k] = auxiliar[i++];   // a igualdad toma la izquierda: estabilidad
            }
        }
    }
}
