// Ruta: src/Electro.Core/Dominio/Ventas/Cliente.cs · Responsable: B
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>TDA cliente. Solo guarda los datos personales necesarios para la entrega.</summary>
public sealed class Cliente
{
    public Cliente(long id, string nombre, string telefono, string correo, long idNodoDomicilio, string codigoPostal)
    {
        if (id <= 0)
        {
            throw new DatosInvalidosException("id", "debe ser mayor que cero.");
        }
        if (idNodoDomicilio <= 0)
        {
            throw new DatosInvalidosException("idNodoDomicilio", "debe ser mayor que cero.");
        }
        Id = id;
        Nombre = Validar.TextoNoVacio(nombre, "nombre");
        Telefono = Validar.SoloDigitos(telefono, 10, "telefono");
        Correo = ValidarCorreo(correo);
        IdNodoDomicilio = idNodoDomicilio;
        CodigoPostal = Validar.CodigoPostal(codigoPostal, "codigoPostal");
    }

    public long Id { get; }

    public string Nombre { get; }

    public string Telefono { get; }

    public string Correo { get; }

    public long IdNodoDomicilio { get; }

    public string CodigoPostal { get; }

    private static string ValidarCorreo(string? correo)
    {
        string texto = Validar.TextoNoVacio(correo, "correo");
        int arroba = texto.IndexOf('@');
        int punto = texto.LastIndexOf('.');
        if (arroba <= 0 || punto < arroba + 2 || punto == texto.Length - 1)
        {
            throw new DatosInvalidosException("correo", "no tiene un formato válido.");
        }
        return texto;
    }

    public override string ToString() => $"{Id} · {Nombre}";
}
