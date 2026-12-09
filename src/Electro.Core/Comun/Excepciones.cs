// Ruta: src/Electro.Core/Comun/Excepciones.cs · Responsable: A
using System;

namespace Electro.Core.Comun;

/// <summary>Excepción base de todas las reglas de negocio de ElectroLogística.</summary>
public class ElectroException : Exception
{
    public ElectroException(string mensaje) : base(mensaje) { }

    public ElectroException(string mensaje, Exception interna) : base(mensaje, interna) { }
}

/// <summary>Un dato de entrada no cumple su regla de validación.</summary>
public sealed class DatosInvalidosException : ElectroException
{
    public DatosInvalidosException(string campo, string mensaje)
        : base($"{campo}: {mensaje}")
    {
        Campo = campo;
    }

    public string Campo { get; }
}

/// <summary>No hay existencias suficientes para surtir un renglón (regla RI-01).</summary>
public sealed class StockInsuficienteException : ElectroException
{
    public StockInsuficienteException(string sku, long idAlmacen, int solicitado, int disponible)
        : base($"Stock insuficiente del SKU {sku} en el almacén {idAlmacen}: se solicitaron {solicitado} y hay {disponible}.")
    {
        Sku = sku;
        IdAlmacen = idAlmacen;
        Solicitado = solicitado;
        Disponible = disponible;
    }

    public string Sku { get; }
    public long IdAlmacen { get; }
    public int Solicitado { get; }
    public int Disponible { get; }
}

/// <summary>La entidad buscada no existe en la base de datos ni en memoria.</summary>
public sealed class EntidadNoEncontradaException : ElectroException
{
    public EntidadNoEncontradaException(string entidad, string clave)
        : base($"No se encontró {entidad} con clave '{clave}'.")
    {
        Entidad = entidad;
        Clave = clave;
    }

    public string Entidad { get; }
    public string Clave { get; }
}

/// <summary>La operación de la pila de deshacer ya no puede revertirse (por ejemplo, el pedido va en ruta).</summary>
public sealed class OperacionNoReversibleException : ElectroException
{
    public OperacionNoReversibleException(string mensaje) : base(mensaje) { }
}

/// <summary>Se intentó extraer o consultar el tope de una estructura vacía.</summary>
public sealed class EstructuraVaciaException : ElectroException
{
    public EstructuraVaciaException(string estructura)
        : base($"La estructura '{estructura}' está vacía.")
    {
        Estructura = estructura;
    }

    public string Estructura { get; }
}

/// <summary>Error de SQLite envuelto tras hacer ROLLBACK.</summary>
public sealed class PersistenciaException : ElectroException
{
    public PersistenciaException(string mensaje, Exception interna) : base(mensaje, interna) { }
}

/// <summary>El almacén no tiene volumen libre para recibir la mercancía.</summary>
public sealed class CapacidadAlmacenExcedidaException : ElectroException
{
    public CapacidadAlmacenExcedidaException(string almacen, double requeridoM3, double libreM3, int piezasQueCaben, string sugerencia)
        : base(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "El almacén {0} no tiene espacio: se requieren {1:F3} m³ y quedan {2:F3} m³ libres (caben {3} pieza(s)). {4}",
            almacen, requeridoM3, libreM3, piezasQueCaben, sugerencia).TrimEnd())
    {
        Almacen = almacen;
        RequeridoM3 = requeridoM3;
        LibreM3 = libreM3;
        PiezasQueCaben = piezasQueCaben;
        Sugerencia = sugerencia;
    }

    public string Almacen { get; }
    public double RequeridoM3 { get; }
    public double LibreM3 { get; }
    public int PiezasQueCaben { get; }
    public string Sugerencia { get; }
}
