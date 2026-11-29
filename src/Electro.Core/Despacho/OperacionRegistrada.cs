// Ruta: src/Electro.Core/Despacho/OperacionRegistrada.cs · Responsable: B
using System;
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Despacho;

/// <summary>Fila APLICADA de bitacora_operaciones: un elemento de la pila de deshacer.</summary>
public sealed class OperacionRegistrada
{
    public OperacionRegistrada(long idOperacion, TipoOperacion tipo, string cargaUtilJson, DateTime fecha)
    {
        if (idOperacion <= 0)
        {
            throw new DatosInvalidosException("idOperacion", "debe ser mayor que cero.");
        }
        IdOperacion = idOperacion;
        Tipo = tipo;
        CargaUtilJson = Validar.TextoNoVacio(cargaUtilJson, "cargaUtilJson");
        Fecha = fecha;
    }

    public long IdOperacion { get; }

    public TipoOperacion Tipo { get; }

    public string CargaUtilJson { get; }

    public DateTime Fecha { get; }

    /// <summary>Texto para la interfaz, por ejemplo «#8 · Venta del pedido 1 (guía EL…) · 04/11 09:20».</summary>
    public string Descripcion()
    {
        string fecha = Fecha.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);
        string detalle = Tipo switch
        {
            TipoOperacion.Venta => DescribirVenta(),
            TipoOperacion.Cancelacion => DescribirCancelacion(),
            TipoOperacion.Devolucion => $"Devolución del pedido {SerializadorCargas.Deserializar<CargaDevolucion>(CargaUtilJson).IdPedido}",
            TipoOperacion.Reasignacion => DescribirReasignacion(),
            _ => Tipo.ToString()
        };
        return $"#{IdOperacion} · {detalle} · {fecha}";
    }

    private string DescribirVenta()
    {
        CargaVenta carga = SerializadorCargas.Deserializar<CargaVenta>(CargaUtilJson);
        return $"Venta del pedido {carga.IdPedido} (guía {carga.NumeroGuia})";
    }

    private string DescribirCancelacion()
    {
        CargaCancelacion carga = SerializadorCargas.Deserializar<CargaCancelacion>(CargaUtilJson);
        return $"Cancelación del pedido {carga.IdPedido} (estaba {carga.EstadoAnterior})";
    }

    private string DescribirReasignacion()
    {
        CargaReasignacion carga = SerializadorCargas.Deserializar<CargaReasignacion>(CargaUtilJson);
        return $"Reasignación del envío {carga.IdEnvio}: vehículo {carga.IdVehiculoAnterior} → {carga.IdVehiculoNuevo}";
    }

    public override string ToString() => $"#{IdOperacion} {Tipo}";
}
