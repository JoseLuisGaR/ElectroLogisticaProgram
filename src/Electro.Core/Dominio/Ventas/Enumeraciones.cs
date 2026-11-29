// Ruta: src/Electro.Core/Dominio/Ventas/Enumeraciones.cs · Responsable: B
namespace Electro.Core.Dominio.Ventas;

/// <summary>Estados del pedido (columna pedidos.estado). Transiciones en la Figura 1 del reporte.</summary>
public enum EstadoPedido
{
    Pendiente,
    Asignado,
    EnRuta,
    Entregado,
    Cancelado,
    Devuelto
}

/// <summary>Estados del envío (columna envios.estado).</summary>
public enum EstadoEnvio
{
    Preparacion,
    EnTransito,
    Entregado,
    Devuelto,
    Cancelado
}

/// <summary>Tipo de entrega; participa en el puntaje de prioridad de despacho.</summary>
public enum TipoEntrega
{
    Estandar,
    Express,
    Programada
}
