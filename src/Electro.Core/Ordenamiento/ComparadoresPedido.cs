// Ruta: src/Electro.Core/Ordenamiento/ComparadoresPedido.cs · Responsable: B
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Ordenamiento;

/// <summary>Total del pedido, ascendente.</summary>
public sealed class ComparadorPorPrecio : IComparador<ResumenPedido>
{
    public int Comparar(ResumenPedido x, ResumenPedido y) => x.Total.CompareTo(y.Total);
}

/// <summary>Peso en kg, ascendente.</summary>
public sealed class ComparadorPorPeso : IComparador<ResumenPedido>
{
    public int Comparar(ResumenPedido x, ResumenPedido y) => x.PesoKg.CompareTo(y.PesoKg);
}

/// <summary>Código postal, orden ordinal (agrupa entregas por zona).</summary>
public sealed class ComparadorPorCodigoPostal : IComparador<ResumenPedido>
{
    public int Comparar(ResumenPedido x, ResumenPedido y) => string.CompareOrdinal(x.CodigoPostal, y.CodigoPostal);
}

/// <summary>Urgencia 1–5, ascendente (use <see cref="ComparadorInverso{T}"/> para la más urgente primero).</summary>
public sealed class ComparadorPorUrgencia : IComparador<ResumenPedido>
{
    public int Comparar(ResumenPedido x, ResumenPedido y) => x.Urgencia.CompareTo(y.Urgencia);
}
