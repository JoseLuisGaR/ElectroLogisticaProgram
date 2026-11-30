// Ruta: src/Electro.Core/Rendimiento/InsertionSort.cs · Responsable: A
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Ordenamiento por inserción, solo como referencia cuadrática en el benchmark. Θ(n²) en el caso
/// promedio y peor; Θ(n) con datos ya ordenados; espacio O(1); estable. Por su costo se limita a
/// 10,000 elementos.
/// </summary>
public sealed class InsertionSort<T> : IOrdenador<T>
{
    public const int LimiteElementos = 10_000;

    public string Nombre => "InsertionSort (referencia)";

    public void Ordenar(T[] datos, int cantidad, IComparador<T> comparador)
    {
        Validar.NoNulo(datos, "datos");
        Validar.NoNulo(comparador, "comparador");
        if (cantidad < 0 || cantidad > datos.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        if (cantidad > LimiteElementos)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad),
                $"InsertionSort es solo de referencia y se limita a {LimiteElementos} elementos.");
        }
        for (int i = 1; i < cantidad; i++)
        {
            T actual = datos[i];
            int j = i - 1;
            while (j >= 0 && comparador.Comparar(datos[j], actual) > 0)
            {
                datos[j + 1] = datos[j];
                j--;
            }
            datos[j + 1] = actual;
        }
    }
}
