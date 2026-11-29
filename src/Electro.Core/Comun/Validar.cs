// Ruta: src/Electro.Core/Comun/Validar.cs · Responsable: A
using System.Globalization;

namespace Electro.Core.Comun;

/// <summary>
/// Validaciones de entrada compartidas. Cada método devuelve el valor validado para
/// poder usarse en asignaciones (<c>_nombre = Validar.TextoNoVacio(nombre, "nombre");</c>).
/// </summary>
public static class Validar
{
    public static T NoNulo<T>(T? valor, string campo) where T : class
    {
        return valor ?? throw new DatosInvalidosException(campo, "es obligatorio.");
    }

    public static string TextoNoVacio(string? valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new DatosInvalidosException(campo, "no puede estar vacío.");
        }
        return valor.Trim();
    }

    public static int Positivo(int valor, string campo)
    {
        if (valor <= 0)
        {
            throw new DatosInvalidosException(campo, $"debe ser mayor que cero (valor: {valor}).");
        }
        return valor;
    }

    public static double Positivo(double valor, string campo)
    {
        if (double.IsNaN(valor) || double.IsInfinity(valor) || valor <= 0)
        {
            throw new DatosInvalidosException(campo,
                $"debe ser un número finito mayor que cero (valor: {valor.ToString(CultureInfo.InvariantCulture)}).");
        }
        return valor;
    }

    public static decimal Positivo(decimal valor, string campo)
    {
        if (valor <= 0m)
        {
            throw new DatosInvalidosException(campo,
                $"debe ser mayor que cero (valor: {valor.ToString(CultureInfo.InvariantCulture)}).");
        }
        return valor;
    }

    public static int EnRango(int valor, int minimo, int maximo, string campo)
    {
        if (valor < minimo || valor > maximo)
        {
            throw new DatosInvalidosException(campo, $"debe estar entre {minimo} y {maximo} (valor: {valor}).");
        }
        return valor;
    }

    public static int NoNegativo(int valor, string campo)
    {
        if (valor < 0)
        {
            throw new DatosInvalidosException(campo, $"no puede ser negativo (valor: {valor}).");
        }
        return valor;
    }

    /// <summary>Exige exactamente <paramref name="longitud"/> dígitos decimales.</summary>
    public static string SoloDigitos(string? valor, int longitud, string campo)
    {
        string texto = TextoNoVacio(valor, campo);
        if (texto.Length != longitud)
        {
            throw new DatosInvalidosException(campo, $"debe tener exactamente {longitud} dígitos.");
        }
        for (int i = 0; i < texto.Length; i++)
        {
            if (texto[i] < '0' || texto[i] > '9')
            {
                throw new DatosInvalidosException(campo, "solo admite dígitos.");
            }
        }
        return texto;
    }

    /// <summary>Código postal mexicano de 5 dígitos.</summary>
    public static string CodigoPostal(string? valor, string campo) => SoloDigitos(valor, 5, campo);
}
