// Ruta: src/Electro.Core/Datos/Dao/RegistrosDatos.cs · Responsable: C
// DTO de lectura de los DAO. En la Fase 5 se agregan RegistroTramo, RegistroRuta y RegistroParada.
using System;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Datos.Dao;

/// <summary>Existencia de un producto en un almacén.</summary>
public sealed class ExistenciaAlmacen
{
    public long IdAlmacen { get; init; }

    public string Almacen { get; init; } = "";

    public int Stock { get; init; }

    public int StockMinimo { get; init; }
}

/// <summary>Fila de historial_estados_pedido.</summary>
public sealed class HistorialEstadoPedido
{
    public long IdHistorial { get; init; }

    public EstadoPedido? Anterior { get; init; }

    public EstadoPedido Nuevo { get; init; }

    public DateTime Fecha { get; init; }

    public string Motivo { get; init; } = "";
}

/// <summary>Ocupación de un almacén: volumen (m³) y piezas en inventario.</summary>
public sealed class RegistroOcupacion
{
    public long IdAlmacen { get; init; }

    public double VolumenOcupadoM3 { get; init; }

    public long Piezas { get; init; }
}

/// <summary>Fila de tramos.</summary>
public sealed class RegistroTramo
{
    public long IdTramo { get; init; }

    public long IdNodoOrigen { get; init; }

    public long IdNodoDestino { get; init; }

    public double DistanciaKm { get; init; }

    public double Costo { get; init; }

    public bool Habilitado { get; init; }
}

/// <summary>Fila de rutas.</summary>
public sealed class RegistroRuta
{
    public long IdRuta { get; init; }

    public long IdVehiculo { get; init; }

    public long IdNodoOrigen { get; init; }

    public string Estado { get; init; } = "";

    public double CostoTotal { get; init; }

    public DateTime Fecha { get; init; }
}

/// <summary>Fila de ruta_paradas.</summary>
public sealed class RegistroParada
{
    public long IdParada { get; init; }

    public int Orden { get; init; }

    public long IdNodo { get; init; }

    public long? IdEnvio { get; init; }

    public double DistanciaKm { get; init; }

    public double Costo { get; init; }

    public double CostoAcumulado { get; init; }

    public string EstadoEntrega { get; init; } = "";
}

/// <summary>Asignación vigente de un envío activo, con su volumen y peso (para recargar la flota).</summary>
public sealed class AsignacionVigente
{
    public long IdAsignacion { get; init; }

    public long IdEnvio { get; init; }

    public long IdVehiculo { get; init; }

    public long IdNodoDestino { get; init; }

    public double VolumenM3 { get; init; }

    public double PesoKg { get; init; }

    public DateTime Fecha { get; init; }
}
