// Ruta: src/Electro.Core/Dominio/Ventas/LineaPedido.cs · Responsable: B
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>Renglón de un pedido con el precio unitario congelado al momento de la venta (RI-04).</summary>
public sealed class LineaPedido
{
    public LineaPedido(long idElectrodomestico, string sku, int cantidad, decimal precioUnitario,
        double pesoUnitarioKg, double volumenUnitarioM3)
    {
        if (idElectrodomestico <= 0)
        {
            throw new DatosInvalidosException("idElectrodomestico", "debe ser mayor que cero.");
        }
        IdElectrodomestico = idElectrodomestico;
        Sku = Electrodomestico.NormalizarSku(sku);
        Cantidad = Validar.Positivo(cantidad, "cantidad");
        PrecioUnitario = Validar.Positivo(precioUnitario, "precioUnitario");
        PesoUnitarioKg = Validar.Positivo(pesoUnitarioKg, "pesoUnitarioKg");
        VolumenUnitarioM3 = Validar.Positivo(volumenUnitarioM3, "volumenUnitarioM3");
    }

    public long IdElectrodomestico { get; }

    public string Sku { get; }

    public int Cantidad { get; }

    public decimal PrecioUnitario { get; }

    public double PesoUnitarioKg { get; }

    public double VolumenUnitarioM3 { get; }

    public decimal Subtotal => PrecioUnitario * Cantidad;

    public double PesoKg => PesoUnitarioKg * Cantidad;

    public double VolumenM3 => VolumenUnitarioM3 * Cantidad;

    public override string ToString() => $"{Sku} × {Cantidad}";
}
