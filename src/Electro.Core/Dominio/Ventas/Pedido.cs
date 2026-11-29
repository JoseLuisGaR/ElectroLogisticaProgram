// Ruta: src/Electro.Core/Dominio/Ventas/Pedido.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>
/// TDA pedido con sus renglones. Los renglones se guardan en un arreglo que crece a mano
/// (duplicando su capacidad), sin colecciones de .NET.
/// </summary>
public sealed class Pedido
{
    public const int UrgenciaMinima = 1;
    public const int UrgenciaMaxima = 5;

    private LineaPedido[] _lineas = new LineaPedido[4];

    public Pedido(long id, string folio, long idCliente, long idAlmacenOrigen, DateTime fechaCreacion,
        EstadoPedido estado, int urgencia, TipoEntrega tipoEntrega, long idNodoDestino, string codigoPostal)
    {
        if (id <= 0)
        {
            throw new DatosInvalidosException("id", "debe ser mayor que cero.");
        }
        if (idCliente <= 0)
        {
            throw new DatosInvalidosException("idCliente", "debe ser mayor que cero.");
        }
        if (idAlmacenOrigen <= 0)
        {
            throw new DatosInvalidosException("idAlmacenOrigen", "debe ser mayor que cero.");
        }
        if (idNodoDestino <= 0)
        {
            throw new DatosInvalidosException("idNodoDestino", "debe ser mayor que cero.");
        }
        Id = id;
        Folio = Validar.TextoNoVacio(folio, "folio");
        IdCliente = idCliente;
        IdAlmacenOrigen = idAlmacenOrigen;
        FechaCreacion = fechaCreacion;
        Estado = estado;
        Urgencia = Validar.EnRango(urgencia, UrgenciaMinima, UrgenciaMaxima, "urgencia");
        TipoEntrega = tipoEntrega;
        IdNodoDestino = idNodoDestino;
        CodigoPostal = Validar.CodigoPostal(codigoPostal, "codigoPostal");
    }

    public long Id { get; }

    public string Folio { get; }

    public long IdCliente { get; }

    public long IdAlmacenOrigen { get; }

    public DateTime FechaCreacion { get; }

    public EstadoPedido Estado { get; internal set; }

    public int Urgencia { get; }

    public TipoEntrega TipoEntrega { get; }

    public long IdNodoDestino { get; }

    public string CodigoPostal { get; }

    public int CantidadLineas { get; private set; }

    public void AgregarLinea(LineaPedido linea)
    {
        Validar.NoNulo(linea, "linea");
        if (CantidadLineas == _lineas.Length)
        {
            LineaPedido[] mayor = new LineaPedido[_lineas.Length * 2];
            for (int i = 0; i < CantidadLineas; i++)
            {
                mayor[i] = _lineas[i];
            }
            _lineas = mayor;
        }
        _lineas[CantidadLineas] = linea;
        CantidadLineas++;
    }

    public LineaPedido LineaEn(int indice)
    {
        if (indice < 0 || indice >= CantidadLineas)
        {
            throw new ArgumentOutOfRangeException(nameof(indice));
        }
        return _lineas[indice];
    }

    public IEnumerable<LineaPedido> Lineas()
    {
        for (int i = 0; i < CantidadLineas; i++)
        {
            yield return _lineas[i];
        }
    }

    public decimal Total()
    {
        decimal total = 0m;
        for (int i = 0; i < CantidadLineas; i++)
        {
            total += _lineas[i].Subtotal;
        }
        return total;
    }

    public double PesoTotalKg()
    {
        double total = 0;
        for (int i = 0; i < CantidadLineas; i++)
        {
            total += _lineas[i].PesoKg;
        }
        return total;
    }

    public double VolumenTotalM3()
    {
        double total = 0;
        for (int i = 0; i < CantidadLineas; i++)
        {
            total += _lineas[i].VolumenM3;
        }
        return total;
    }

    /// <summary>Vista ligera para la cola de despacho, el ordenamiento y la interfaz.</summary>
    public ResumenPedido ARResumen()
    {
        return new ResumenPedido(Id, Folio, Total(), PesoTotalKg(), VolumenTotalM3(), CodigoPostal,
            Urgencia, TipoEntrega, FechaCreacion, IdNodoDestino);
    }

    public override string ToString() => $"{Folio} ({Estado})";
}
