// Ruta: src/Electro.Core/Dominio/Ventas/Electrodomestico.cs · Responsable: B
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>
/// TDA electrodoméstico del catálogo. El SKU se normaliza a mayúsculas invariantes para que
/// el orden ordinal del ABB coincida con el orden BINARY del índice ux_electrodomesticos_sku.
/// </summary>
public sealed class Electrodomestico
{
    public const int LongitudMinimaSku = 4;
    public const int LongitudMaximaSku = 20;

    public Electrodomestico(long id, string sku, string nombre, string marca, string categoria,
        decimal precio, double pesoKg, double volumenM3, bool activo = true)
    {
        if (id < 0)
        {
            throw new DatosInvalidosException("id", "no puede ser negativo.");
        }
        Id = id;
        Sku = NormalizarSku(sku);
        Nombre = Validar.TextoNoVacio(nombre, "nombre");
        Marca = Validar.TextoNoVacio(marca, "marca");
        Categoria = Validar.TextoNoVacio(categoria, "categoria");
        Precio = Validar.Positivo(precio, "precio");
        PesoKg = Validar.Positivo(pesoKg, "pesoKg");
        VolumenM3 = Validar.Positivo(volumenM3, "volumenM3");
        Activo = activo;
    }

    /// <summary>0 mientras no se haya insertado en SQLite.</summary>
    public long Id { get; internal set; }

    public string Sku { get; }

    public string Nombre { get; }

    public string Marca { get; }

    public string Categoria { get; }

    /// <summary>Precio vigente (fila de historial_precios con vigente_hasta NULL).</summary>
    public decimal Precio { get; internal set; }

    public double PesoKg { get; }

    public double VolumenM3 { get; }

    public bool Activo { get; internal set; }

    /// <summary>Recorta espacios, pasa a mayúsculas y valida la longitud 4–20.</summary>
    public static string NormalizarSku(string? sku)
    {
        string normalizado = Validar.TextoNoVacio(sku, "sku").ToUpperInvariant();
        if (normalizado.Length < LongitudMinimaSku || normalizado.Length > LongitudMaximaSku)
        {
            throw new DatosInvalidosException("sku",
                $"debe tener entre {LongitudMinimaSku} y {LongitudMaximaSku} caracteres.");
        }
        return normalizado;
    }

    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "{0} · {1} {2} · ${3:N2}", Sku, Marca, Nombre, Precio);
}
