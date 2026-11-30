// Ruta: src/Electro.Core/Ordenamiento/FabricaComparadores.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Ordenamiento;

/// <summary>Crea el comparador de pedidos para un criterio y sentido.</summary>
public static class FabricaComparadores
{
    public static IComparador<ResumenPedido> Crear(CriterioOrden criterio, bool descendente = false)
    {
        IComparador<ResumenPedido> comparador = criterio switch
        {
            CriterioOrden.Precio => new ComparadorPorPrecio(),
            CriterioOrden.Peso => new ComparadorPorPeso(),
            CriterioOrden.CodigoPostal => new ComparadorPorCodigoPostal(),
            CriterioOrden.Urgencia => new ComparadorPorUrgencia(),
            _ => throw new DatosInvalidosException("criterio", $"criterio desconocido: {criterio}.")
        };
        return descendente ? new ComparadorInverso<ResumenPedido>(comparador) : comparador;
    }
}
