// Ruta: src/Electro.Core/Dominio/Ventas/ResumenPedido.cs · Responsable: B
using System;
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>
/// Vista inmutable y ligera de un pedido: lo que necesitan la cola de despacho, los
/// comparadores de ordenamiento (precio, peso, código postal, urgencia) y la interfaz.
/// </summary>
public sealed class ResumenPedido
{
    public ResumenPedido(long idPedido, string folio, decimal total, double pesoKg, double volumenM3,
        string codigoPostal, int urgencia, TipoEntrega tipoEntrega, DateTime fechaCreacion, long idNodoDestino)
    {
        if (idPedido <= 0)
        {
            throw new DatosInvalidosException("idPedido", "debe ser mayor que cero.");
        }
        if (total < 0m)
        {
            throw new DatosInvalidosException("total", "no puede ser negativo.");
        }
        if (pesoKg < 0 || volumenM3 < 0 || double.IsNaN(pesoKg) || double.IsNaN(volumenM3))
        {
            throw new DatosInvalidosException("pesoKg/volumenM3", "no pueden ser negativos.");
        }
        IdPedido = idPedido;
        Folio = Validar.TextoNoVacio(folio, "folio");
        Total = total;
        PesoKg = pesoKg;
        VolumenM3 = volumenM3;
        CodigoPostal = Validar.CodigoPostal(codigoPostal, "codigoPostal");
        Urgencia = Validar.EnRango(urgencia, Pedido.UrgenciaMinima, Pedido.UrgenciaMaxima, "urgencia");
        TipoEntrega = tipoEntrega;
        FechaCreacion = fechaCreacion;
        IdNodoDestino = idNodoDestino;
    }

    public long IdPedido { get; }

    public string Folio { get; }

    public decimal Total { get; }

    public double PesoKg { get; }

    public double VolumenM3 { get; }

    public string CodigoPostal { get; }

    public int Urgencia { get; }

    public TipoEntrega TipoEntrega { get; }

    public DateTime FechaCreacion { get; }

    public long IdNodoDestino { get; }

    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "{0} · U{1} {2} · ${3:N2} · {4:F1} kg · CP {5}",
            Folio, Urgencia, TipoEntrega, Total, PesoKg, CodigoPostal);
}
