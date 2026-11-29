// Ruta: src/Electro.Core/Datos/FabricaConexiones.cs · Responsable: C
using System.IO;
using Electro.Core.Comun;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos;

/// <summary>
/// Fábrica de conexiones SQLite. Sin pool de conexiones: <c>Dispose</c> cierra de verdad el
/// archivo, lo que facilita verificar que no quedan conexiones abiertas (regla 8), borrar
/// bases temporales en las pruebas y simular cierres abruptos en la prueba de recuperación.
/// </summary>
public sealed class FabricaConexiones : IFabricaConexiones
{
    private readonly string _cadenaConexion;

    public FabricaConexiones(string rutaBaseDatos)
    {
        RutaBaseDatos = Path.GetFullPath(Validar.TextoNoVacio(rutaBaseDatos, "rutaBaseDatos"));
        _cadenaConexion = new SqliteConnectionStringBuilder
        {
            DataSource = RutaBaseDatos,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            DefaultTimeout = 30
        }.ToString();
    }

    public string RutaBaseDatos { get; }

    public SqliteConnection Abrir()
    {
        SqliteConnection conexion = new SqliteConnection(_cadenaConexion);
        try
        {
            conexion.Open();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
            comando.ExecuteNonQuery();
            return conexion;
        }
        catch
        {
            conexion.Dispose();
            throw;
        }
    }
}
