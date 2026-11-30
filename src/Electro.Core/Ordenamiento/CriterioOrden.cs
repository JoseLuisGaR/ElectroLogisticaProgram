// Ruta: src/Electro.Core/Ordenamiento/CriterioOrden.cs · Responsable: B
namespace Electro.Core.Ordenamiento;

/// <summary>Criterios de ordenamiento de pedidos.</summary>
public enum CriterioOrden
{
    Precio,
    Peso,
    CodigoPostal,
    /// <summary>Solo 5 valores distintos (1–5): el caso de muchas claves repetidas.</summary>
    Urgencia
}
