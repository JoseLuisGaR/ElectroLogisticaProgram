// Ruta: src/Electro.Core/Despacho/ComparadorPrioridadDespacho.cs · Responsable: B
using Electro.Core.Contratos;

namespace Electro.Core.Despacho;

/// <summary>
/// Orden de despacho para un montículo de mínimo: devuelve negativo cuando <c>x</c> es más
/// prioritario. Criterios: (1) mayor puntaje; (2) pedido más antiguo; (3) menor id. El tercer
/// criterio hace el orden total y determinista, de modo que las pruebas son reproducibles.
/// </summary>
public sealed class ComparadorPrioridadDespacho : IComparador<ElementoDespacho>
{
    public int Comparar(ElementoDespacho x, ElementoDespacho y)
    {
        int porPuntaje = y.Puntaje.CompareTo(x.Puntaje);
        if (porPuntaje != 0)
        {
            return porPuntaje;
        }
        int porFecha = x.Pedido.FechaCreacion.CompareTo(y.Pedido.FechaCreacion);
        if (porFecha != 0)
        {
            return porFecha;
        }
        return x.Pedido.IdPedido.CompareTo(y.Pedido.IdPedido);
    }
}
