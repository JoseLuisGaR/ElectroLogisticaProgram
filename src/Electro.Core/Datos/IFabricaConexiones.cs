// Ruta: src/Electro.Core/Datos/IFabricaConexiones.cs · Responsable: C
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos;

/// <summary>
/// Crea conexiones abiertas a la base de ElectroLogística con <c>PRAGMA foreign_keys = ON</c>.
/// Quien llama es dueño de la conexión y debe liberarla con <c>using</c> (regla 8).
/// </summary>
public interface IFabricaConexiones
{
    string RutaBaseDatos { get; }

    SqliteConnection Abrir();
}
