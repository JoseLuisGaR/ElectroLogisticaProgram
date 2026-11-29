// Ruta: src/Electro.Core/Contratos/IOrdenador.cs · Responsable: A
namespace Electro.Core.Contratos;

/// <summary>Algoritmo de ordenamiento en sitio sobre las primeras <c>cantidad</c> casillas del arreglo.</summary>
public interface IOrdenador<T>
{
    string Nombre { get; }

    void Ordenar(T[] datos, int cantidad, IComparador<T> comparador);
}
