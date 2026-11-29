// Ruta: src/Electro.Core/Contratos/IComparador.cs · Responsable: A
namespace Electro.Core.Contratos;

/// <summary>
/// Comparador propio (sustituye a IComparer de System.Collections.Generic).
/// </summary>
public interface IComparador<in T>
{
    /// <summary>
    /// Devuelve un valor negativo si <paramref name="x"/> va antes que <paramref name="y"/>,
    /// cero si son equivalentes y positivo si va después.
    /// </summary>
    int Comparar(T x, T y);
}
