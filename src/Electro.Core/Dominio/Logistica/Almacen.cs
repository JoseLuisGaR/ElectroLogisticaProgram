// Ruta: src/Electro.Core/Dominio/Logistica/Almacen.cs · Responsable: A
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>Almacén central o sucursal, ubicado en un nodo de la red.</summary>
public sealed class Almacen
{
    public Almacen(long id, string codigo, string nombre, bool esCentral, long idNodo)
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
    }

    public long Id { get; }

    public string Codigo { get; }

    public string Nombre { get; }

    public bool EsCentral { get; }

    public long IdNodo { get; }

    public override string ToString() => $"{Codigo} · {Nombre}";
}
