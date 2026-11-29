// Ruta: src/Electro.Core/Dominio/Ventas/SolicitudVenta.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>Renglón solicitado (SKU y cantidad) antes de confirmar la venta.</summary>
public sealed class RenglonSolicitud
{
    public RenglonSolicitud(string sku, int cantidad)
    {
        Sku = Electrodomestico.NormalizarSku(sku);
        Cantidad = Validar.Positivo(cantidad, "cantidad");
    }

    public string Sku { get; }

    public int Cantidad { get; }

    public override string ToString() => $"{Sku} × {Cantidad}";
}

/// <summary>
/// Carrito de compra: datos de una venta todavía no confirmada. Es lo que entra al buffer
/// de recepción; solo se vuelve pedido cuando su transacción hace COMMIT en SQLite.
/// </summary>
public sealed class SolicitudVenta
{
    private RenglonSolicitud[] _renglones = new RenglonSolicitud[4];

    public SolicitudVenta(long idCliente, long idAlmacen, int urgencia, TipoEntrega tipoEntrega)
    {
        IdCliente = idCliente;
        IdAlmacen = idAlmacen;
        Urgencia = urgencia;
        TipoEntrega = tipoEntrega;
    }

    public long IdCliente { get; }

    public long IdAlmacen { get; }

    public int Urgencia { get; }

    public TipoEntrega TipoEntrega { get; }

    /// <summary>Nodo de entrega; null = domicilio registrado del cliente.</summary>
    public long? IdNodoEntrega { get; set; }

    public int CantidadRenglones { get; private set; }

    /// <summary>Agrega un renglón; si el SKU ya estaba, suma la cantidad.</summary>
    public void AgregarRenglon(string sku, int cantidad)
    {
        RenglonSolicitud nuevo = new RenglonSolicitud(sku, cantidad);
        for (int i = 0; i < CantidadRenglones; i++)
        {
            if (string.Equals(_renglones[i].Sku, nuevo.Sku, StringComparison.Ordinal))
            {
                _renglones[i] = new RenglonSolicitud(nuevo.Sku, checked(_renglones[i].Cantidad + nuevo.Cantidad));
                return;
            }
        }
        if (CantidadRenglones == _renglones.Length)
        {
            RenglonSolicitud[] mayor = new RenglonSolicitud[_renglones.Length * 2];
            for (int i = 0; i < CantidadRenglones; i++)
            {
                mayor[i] = _renglones[i];
            }
            _renglones = mayor;
        }
        _renglones[CantidadRenglones] = nuevo;
        CantidadRenglones++;
    }

    public RenglonSolicitud RenglonEn(int indice)
    {
        if (indice < 0 || indice >= CantidadRenglones)
        {
            throw new ArgumentOutOfRangeException(nameof(indice));
        }
        return _renglones[indice];
    }

    public IEnumerable<RenglonSolicitud> Renglones()
    {
        for (int i = 0; i < CantidadRenglones; i++)
        {
            yield return _renglones[i];
        }
    }

    /// <summary>Validación previa a la transacción. Lanza DatosInvalidosException.</summary>
    public void Validar()
    {
        if (IdCliente <= 0)
        {
            throw new DatosInvalidosException("idCliente", "debe seleccionarse un cliente.");
        }
        if (IdAlmacen <= 0)
        {
            throw new DatosInvalidosException("idAlmacen", "debe seleccionarse un almacén.");
        }
        Comun.Validar.EnRango(Urgencia, Pedido.UrgenciaMinima, Pedido.UrgenciaMaxima, "urgencia");
        if (IdNodoEntrega is <= 0)
        {
            throw new DatosInvalidosException("idNodoEntrega", "debe ser mayor que cero.");
        }
        if (CantidadRenglones == 0)
        {
            throw new DatosInvalidosException("renglones", "la venta debe tener al menos un renglón.");
        }
    }

    public override string ToString() => $"Cliente {IdCliente} · almacén {IdAlmacen} · U{Urgencia} {TipoEntrega} · {CantidadRenglones} renglón(es)";
}
