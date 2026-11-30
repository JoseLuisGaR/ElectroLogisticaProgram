// Ruta: src/Electro.Core/Ordenamiento/ComparadorInverso.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Ordenamiento;

/// <summary>Invierte el orden de otro comparador (descendente).</summary>
public sealed class ComparadorInverso<T> : IComparador<T>
{
    private readonly IComparador<T> _base;

    public ComparadorInverso(IComparador<T> baseComparador)
    {
        _base = Validar.NoNulo(baseComparador, "baseComparador");
    }

    public int Comparar(T x, T y) => _base.Comparar(y, x);
}
