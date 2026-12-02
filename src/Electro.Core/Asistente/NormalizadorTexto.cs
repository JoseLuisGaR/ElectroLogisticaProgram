// Ruta: src/Electro.Core/Asistente/NormalizadorTexto.cs · Responsable: C
using System;
using System.Globalization;
using System.Text;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Asistente;

/// <summary>
/// Preprocesamiento del lenguaje natural del asistente: minúsculas, sin acentos ni signos, división
/// en palabras y comparación tolerante a errores de escritura (distancia de Levenshtein).
/// </summary>
/// <remarks>
/// Así «¿Cuál es la RUTA del vehículo?» y «cual es la ruta del vehiculo» producen las mismas palabras,
/// y «envios», «envíos» y «enbios» se reconocen como la misma.
/// </remarks>
public static class NormalizadorTexto
{
    /// <summary>Minúsculas, sin acentos (á→a, ñ se conserva como n) y cada signo convertido en espacio.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return "";
        }
        string descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder salida = new StringBuilder(descompuesto.Length);
        bool espacioPrevio = true;
        foreach (char c in descompuesto)
        {
            UnicodeCategory categoria = CharUnicodeInfo.GetUnicodeCategory(c);
            if (categoria == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (char.IsLetterOrDigit(c) || c == '-')
            {
                salida.Append(c);
                espacioPrevio = false;
            }
            else if (!espacioPrevio)
            {
                salida.Append(' ');
                espacioPrevio = true;
            }
        }
        return salida.ToString().Trim();
    }

    /// <summary>Palabras del texto ya normalizado.</summary>
    public static ArregloDinamico<string> Tokenizar(string normalizado)
    {
        ArregloDinamico<string> palabras = new ArregloDinamico<string>();
        foreach (string parte in normalizado.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            palabras.Agregar(parte);
        }
        return palabras;
    }

    /// <summary>
    /// Distancia de Levenshtein: mínimo de inserciones, borrados y sustituciones para convertir una
    /// palabra en otra. Programación dinámica con dos filas: O(n·m) tiempo y O(m) espacio.
    /// </summary>
    public static int DistanciaEdicion(string a, string b)
    {
        if (a.Length == 0)
        {
            return b.Length;
        }
        if (b.Length == 0)
        {
            return a.Length;
        }
        int[] anterior = new int[b.Length + 1];
        int[] actual = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++)
        {
            anterior[j] = j;
        }
        for (int i = 1; i <= a.Length; i++)
        {
            actual[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int costo = a[i - 1] == b[j - 1] ? 0 : 1;
                actual[j] = Math.Min(Math.Min(actual[j - 1] + 1, anterior[j] + 1), anterior[j - 1] + costo);
            }
            (anterior, actual) = (actual, anterior);
        }
        return anterior[b.Length];
    }

    /// <summary>Errores de escritura tolerados según la longitud: 0 hasta 4 letras, 1 hasta 7 y 2 desde 8.</summary>
    public static int Tolerancia(int longitud) => longitud <= 4 ? 0 : longitud <= 7 ? 1 : 2;

    /// <summary>
    /// Grado de coincidencia entre una palabra del usuario y una palabra clave: 1 si coincide o empieza
    /// con ella (raíz: «envios» contiene «envio»), 0.75 si difiere por un error de escritura tolerado, 0 si no.
    /// </summary>
    public static double Coincidencia(string palabra, string clave)
    {
        if (palabra == clave || (clave.Length >= 4 && palabra.StartsWith(clave, StringComparison.Ordinal)))
        {
            return 1.0;
        }
        int tolerancia = Tolerancia(clave.Length);
        if (tolerancia == 0 || Math.Abs(palabra.Length - clave.Length) > tolerancia + 2)
        {
            return 0.0;
        }
        // Se compara también contra el prefijo del mismo largo que la clave (plurales y conjugaciones con error).
        string prefijo = palabra.Length > clave.Length ? palabra.Substring(0, clave.Length) : palabra;
        int distancia = Math.Min(DistanciaEdicion(palabra, clave), DistanciaEdicion(prefijo, clave));
        return distancia <= tolerancia ? 0.75 : 0.0;
    }
}
