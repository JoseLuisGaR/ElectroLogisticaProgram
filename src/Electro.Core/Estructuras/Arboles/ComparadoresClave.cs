// Ruta: src/Electro.Core/Estructuras/Arboles/ComparadoresClave.cs · Responsable: B
using Electro.Core.Contratos;

namespace Electro.Core.Estructuras.Arboles;

/// <summary>Orden numérico de ids (nodos del grafo, tramos, benchmark).</summary>
public sealed class ComparadorEntero64 : IComparador<long>
{
    public int Comparar(long x, long y) => x.CompareTo(y);
}

/// <summary>
/// Orden ordinal (por código de carácter) de SKU y guías. Coincide con la intercalación BINARY de
/// SQLite, de modo que la lista que devuelve <c>ORDER BY sku</c> ya está ordenada para el ABB.
/// </summary>
public sealed class ComparadorTextoOrdinal : IComparador<string>
{
    public int Comparar(string x, string y) => string.CompareOrdinal(x, y);
}
