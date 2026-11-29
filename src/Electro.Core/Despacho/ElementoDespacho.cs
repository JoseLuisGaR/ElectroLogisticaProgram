// Ruta: src/Electro.Core/Despacho/ElementoDespacho.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Despacho;

/// <summary>
/// Elemento de la cola de despacho: el pedido, su puntaje precalculado y su posición actual
/// en el arreglo del montículo (para eliminarlo en O(log n) al deshacer una venta).
/// </summary>
public sealed class ElementoDespacho : IPosicionMonticulo
{
    public ElementoDespacho(ResumenPedido pedido)
    {
        Pedido = Validar.NoNulo(pedido, "pedido");
        Puntaje = CalculadoraPrioridad.Puntaje(pedido.Urgencia, pedido.TipoEntrega);
        PosicionMonticulo = -1;
    }

    public ResumenPedido Pedido { get; }

    public int Puntaje { get; }

    public int PosicionMonticulo { get; set; }

    public override string ToString() => $"{Pedido.Folio} (puntaje {Puntaje})";
}
