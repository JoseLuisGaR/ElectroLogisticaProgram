// Ruta: src/Electro.Core/Datos/Dao/ResultadosPersistencia.cs · Responsable: C
using System;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Datos.Dao;

/// <summary>
/// Cambios que la memoria debe aplicar después del COMMIT de una operación. El DAO los
/// calcula porque conoce el estado anterior; EstadoMemoria los ejecuta.
/// </summary>
[Flags]
public enum AccionMemoria
{
    Ninguna = 0,
    QuitarDeCola = 1,
    ReinsertarEnCola = 2,
    QuitarGuia = 4,
    ReinsertarGuia = 8,
    LiberarCargaVehiculo = 16,
    RestaurarCargaVehiculo = 32,
    MoverCargaVehiculo = 64,
    ActualizarEstadoGuia = 128
}

/// <summary>Venta confirmada.</summary>
public sealed class ResultadoVenta
{
    public long IdOperacion { get; init; }

    public required Pedido Pedido { get; init; }

    public required ResumenPedido Resumen { get; init; }

    public required Paquete Paquete { get; init; }

    /// <summary>Fila de bitácora creada, para apilarla en memoria.</summary>
    public required OperacionRegistrada Operacion { get; init; }
}

/// <summary>Cancelación, devolución o avance de estado confirmado.</summary>
public sealed class ResultadoOperacion
{
    /// <summary>0 si la operación no es revertible (avance a EN_RUTA o ENTREGADO).</summary>
    public long IdOperacion { get; init; }

    public required ResumenPedido Resumen { get; init; }

    public required Paquete Paquete { get; init; }

    public EstadoPedido EstadoAnterior { get; init; }

    public EstadoPedido EstadoNuevo { get; init; }

    public long? IdVehiculoLiberado { get; init; }

    public AccionMemoria Acciones { get; init; }

    /// <summary>null si la operación no se registra en la bitácora.</summary>
    public OperacionRegistrada? Operacion { get; init; }

    /// <summary>
    /// true si el pedido ya estaba en el estado pedido (por ejemplo, entregar dos veces): no se
    /// escribió nada en SQLite y la memoria no debe cambiar.
    /// </summary>
    public bool SinCambios { get; init; }
}

/// <summary>Reasignación confirmada.</summary>
public sealed class ResultadoReasignacion
{
    public long IdOperacion { get; init; }

    public long IdEnvio { get; init; }

    public long IdVehiculoAnterior { get; init; }

    public long IdVehiculoNuevo { get; init; }

    public double VolumenM3 { get; init; }

    public double PesoKg { get; init; }

    public required OperacionRegistrada Operacion { get; init; }
}

/// <summary>Operación inversa confirmada (la fila de bitácora ya está REVERTIDA).</summary>
public sealed class ResultadoReversion
{
    public required OperacionRegistrada Operacion { get; init; }

    public ResumenPedido? Resumen { get; init; }

    public Paquete? Paquete { get; init; }

    /// <summary>Vehículo que pierde la carga (liberar o mover).</summary>
    public long? IdVehiculoOrigen { get; init; }

    /// <summary>Vehículo que recibe la carga (restaurar o mover).</summary>
    public long? IdVehiculoDestino { get; init; }

    public double VolumenM3 { get; init; }

    public double PesoKg { get; init; }

    public AccionMemoria Acciones { get; init; }

    /// <summary>Texto para la interfaz.</summary>
    public string Descripcion { get; init; } = "";
}
