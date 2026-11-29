// Ruta: src/Electro.Core/Despacho/CargasOperacion.cs · Responsable: B
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Despacho;

// Cargas útiles (JSON en bitacora_operaciones.carga_util). Cada una guarda exactamente lo que
// necesita la operación inversa, de modo que deshacer funciona aunque la app se haya cerrado.

/// <summary>Renglón afectado por una operación (para devolver o volver a descontar stock).</summary>
public sealed class LineaCarga
{
    public long IdElectrodomestico { get; init; }

    public string Sku { get; init; } = "";

    public int Cantidad { get; init; }
}

/// <summary>VENTA. Inversa: stock += cantidades, pedido y envío CANCELADO, sale de la cola y del ABB de guías.</summary>
public sealed class CargaVenta
{
    public long IdPedido { get; init; }

    public long IdEnvio { get; init; }

    public string NumeroGuia { get; init; } = "";

    public long IdAlmacen { get; init; }

    public LineaCarga[] Lineas { get; init; } = [];
}

/// <summary>CANCELACION. Inversa: stock −= cantidades, estado anterior, asignación reactivada, reencolar.</summary>
public sealed class CargaCancelacion
{
    public long IdPedido { get; init; }

    public long IdEnvio { get; init; }

    public string NumeroGuia { get; init; } = "";

    public long IdAlmacen { get; init; }

    public EstadoPedido EstadoAnterior { get; init; }

    public long? IdAsignacionAnulada { get; init; }

    public LineaCarga[] Lineas { get; init; } = [];
}

/// <summary>DEVOLUCION. Inversa: stock −= cantidades, pedido y envío ENTREGADO.</summary>
public sealed class CargaDevolucion
{
    public long IdPedido { get; init; }

    public long IdEnvio { get; init; }

    public long IdAlmacen { get; init; }

    public LineaCarga[] Lineas { get; init; } = [];
}

/// <summary>REASIGNACION. Inversa: anula la asignación nueva y reactiva la anterior.</summary>
public sealed class CargaReasignacion
{
    public long IdEnvio { get; init; }

    public long IdAsignacionAnterior { get; init; }

    public long IdAsignacionNueva { get; init; }

    public long IdVehiculoAnterior { get; init; }

    public long IdVehiculoNuevo { get; init; }
}
