// Ruta: src/Electro.Core/Despacho/SerializadorCargas.cs · Responsable: B
using System.Text.Json;
using System.Text.Json.Serialization;
using Electro.Core.Comun;

namespace Electro.Core.Despacho;

/// <summary>
/// Serializa las cargas útiles de la bitácora con System.Text.Json: propiedades en PascalCase
/// (el formato que usa DML.sql) y enumeraciones como texto, para que el JSON sea legible.
/// </summary>
public static class SerializadorCargas
{
    private static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serializar<TCarga>(TCarga carga) where TCarga : class
    {
        Validar.NoNulo(carga, "carga");
        return JsonSerializer.Serialize(carga, Opciones);
    }

    public static TCarga Deserializar<TCarga>(string json) where TCarga : class
    {
        Validar.TextoNoVacio(json, "json");
        try
        {
            return JsonSerializer.Deserialize<TCarga>(json, Opciones)
                ?? throw new DatosInvalidosException("cargaUtil", $"el JSON no contiene un {typeof(TCarga).Name}.");
        }
        catch (JsonException ex)
        {
            throw new DatosInvalidosException("cargaUtil", $"JSON inválido para {typeof(TCarga).Name}: {ex.Message}");
        }
    }
}
