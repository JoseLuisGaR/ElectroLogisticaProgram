// Ruta: src/Electro.Core/Datos/ConversorValores.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Datos;

/// <summary>
/// Conversión centralizada entre tipos de C# y valores de SQLite: enumeraciones ↔ TEXT de las
/// restricciones CHECK, dinero ↔ centavos y fechas ↔ ISO-8601 sin zona.
/// </summary>
public static class ConversorValores
{
    public const string FormatoFecha = "yyyy-MM-dd'T'HH:mm:ss";

    public static string ATexto(EstadoPedido valor) => valor switch
    {
        EstadoPedido.Pendiente => "PENDIENTE",
        EstadoPedido.Asignado => "ASIGNADO",
        EstadoPedido.EnRuta => "EN_RUTA",
        EstadoPedido.Entregado => "ENTREGADO",
        EstadoPedido.Cancelado => "CANCELADO",
        EstadoPedido.Devuelto => "DEVUELTO",
        _ => throw new DatosInvalidosException("estadoPedido", $"valor desconocido: {valor}.")
    };

    public static string ATexto(EstadoEnvio valor) => valor switch
    {
        EstadoEnvio.Preparacion => "PREPARACION",
        EstadoEnvio.EnTransito => "EN_TRANSITO",
        EstadoEnvio.Entregado => "ENTREGADO",
        EstadoEnvio.Devuelto => "DEVUELTO",
        EstadoEnvio.Cancelado => "CANCELADO",
        _ => throw new DatosInvalidosException("estadoEnvio", $"valor desconocido: {valor}.")
    };

    public static string ATexto(TipoEntrega valor) => valor switch
    {
        TipoEntrega.Estandar => "ESTANDAR",
        TipoEntrega.Express => "EXPRESS",
        TipoEntrega.Programada => "PROGRAMADA",
        _ => throw new DatosInvalidosException("tipoEntrega", $"valor desconocido: {valor}.")
    };

    public static string ATexto(TipoNodo valor) => valor switch
    {
        TipoNodo.AlmacenCentral => "ALMACEN_CENTRAL",
        TipoNodo.CentroAcopio => "CENTRO_ACOPIO",
        TipoNodo.Domicilio => "DOMICILIO",
        _ => throw new DatosInvalidosException("tipoNodo", $"valor desconocido: {valor}.")
    };

    public static string ATexto(TipoOperacion valor) => valor switch
    {
        TipoOperacion.Venta => "VENTA",
        TipoOperacion.Cancelacion => "CANCELACION",
        TipoOperacion.Devolucion => "DEVOLUCION",
        TipoOperacion.Reasignacion => "REASIGNACION",
        _ => throw new DatosInvalidosException("tipoOperacion", $"valor desconocido: {valor}.")
    };

    public static EstadoPedido EstadoPedidoDesde(string texto) => texto switch
    {
        "PENDIENTE" => EstadoPedido.Pendiente,
        "ASIGNADO" => EstadoPedido.Asignado,
        "EN_RUTA" => EstadoPedido.EnRuta,
        "ENTREGADO" => EstadoPedido.Entregado,
        "CANCELADO" => EstadoPedido.Cancelado,
        "DEVUELTO" => EstadoPedido.Devuelto,
        _ => throw new DatosInvalidosException("estadoPedido", $"texto desconocido: '{texto}'.")
    };

    public static EstadoEnvio EstadoEnvioDesde(string texto) => texto switch
    {
        "PREPARACION" => EstadoEnvio.Preparacion,
        "EN_TRANSITO" => EstadoEnvio.EnTransito,
        "ENTREGADO" => EstadoEnvio.Entregado,
        "DEVUELTO" => EstadoEnvio.Devuelto,
        "CANCELADO" => EstadoEnvio.Cancelado,
        _ => throw new DatosInvalidosException("estadoEnvio", $"texto desconocido: '{texto}'.")
    };

    public static TipoEntrega TipoEntregaDesde(string texto) => texto switch
    {
        "ESTANDAR" => TipoEntrega.Estandar,
        "EXPRESS" => TipoEntrega.Express,
        "PROGRAMADA" => TipoEntrega.Programada,
        _ => throw new DatosInvalidosException("tipoEntrega", $"texto desconocido: '{texto}'.")
    };

    public static TipoNodo TipoNodoDesde(string texto) => texto switch
    {
        "ALMACEN_CENTRAL" => TipoNodo.AlmacenCentral,
        "CENTRO_ACOPIO" => TipoNodo.CentroAcopio,
        "DOMICILIO" => TipoNodo.Domicilio,
        _ => throw new DatosInvalidosException("tipoNodo", $"texto desconocido: '{texto}'.")
    };

    public static TipoOperacion TipoOperacionDesde(string texto) => texto switch
    {
        "VENTA" => TipoOperacion.Venta,
        "CANCELACION" => TipoOperacion.Cancelacion,
        "DEVOLUCION" => TipoOperacion.Devolucion,
        "REASIGNACION" => TipoOperacion.Reasignacion,
        _ => throw new DatosInvalidosException("tipoOperacion", $"texto desconocido: '{texto}'.")
    };

    /// <summary>Redondea al centavo (mitad hacia afuera) y convierte a entero.</summary>
    public static long ACentavos(decimal monto)
    {
        return checked((long)decimal.Round(monto * 100m, 0, MidpointRounding.AwayFromZero));
    }

    public static decimal DesdeCentavos(long centavos) => centavos / 100m;

    public static string FechaATexto(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);

    public static DateTime FechaDesde(string texto)
    {
        Validar.TextoNoVacio(texto, "fecha");
        if (DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime exacta))
        {
            return exacta;
        }
        if (DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime flexible))
        {
            return flexible;
        }
        throw new DatosInvalidosException("fecha", $"formato no reconocido: '{texto}'.");
    }
}
