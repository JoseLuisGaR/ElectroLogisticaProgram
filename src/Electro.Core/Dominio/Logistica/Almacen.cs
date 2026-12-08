// Ruta: src/Electro.Core/Dominio/Logistica/Almacen.cs · Responsable: A
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>Almacén central o sucursal, ubicado en un nodo de la red, con capacidad volumétrica.</summary>
/// <remarks>
/// La capacidad se mide en m³ porque es lo que limita físicamente un almacén de electrodomésticos;
/// la ocupación es Σ (stock × volumen unitario) del inventario y la calcula SQLite.
/// </remarks>
public sealed class Almacen
{
    /// <summary>Capacidad por omisión de la columna almacenes.capacidad_m3.</summary>
    public const double CapacidadPorOmisionM3 = 1000;

    public Almacen(long id, string codigo, string nombre, bool esCentral, long idNodo, double capacidadM3 = CapacidadPorOmisionM3)
    {
        if (id <= 0)
        {
            throw new DatosInvalidosException("id", "debe ser mayor que cero.");
        }
        if (idNodo <= 0)
        {
            throw new DatosInvalidosException("idNodo", "debe ser mayor que cero.");
        }
        Id = id;
        Codigo = Validar.TextoNoVacio(codigo, "codigo");
        Nombre = Validar.TextoNoVacio(nombre, "nombre");
        EsCentral = esCentral;
        IdNodo = idNodo;
        CapacidadM3 = Validar.Positivo(capacidadM3, "capacidadM3");
    }

    public long Id { get; }

    public string Codigo { get; }

    public string Nombre { get; }

    public bool EsCentral { get; }

    public long IdNodo { get; }

    /// <summary>Volumen máximo almacenable en m³.</summary>
    public double CapacidadM3 { get; }

    public override string ToString() => $"{Codigo} · {Nombre}";
}
