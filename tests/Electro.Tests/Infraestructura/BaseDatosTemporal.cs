// Ruta: tests/Electro.Tests/Infraestructura/BaseDatosTemporal.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Servicios;
using Microsoft.Data.Sqlite;

namespace Electro.Tests.Infraestructura;

/// <summary>
/// Base SQLite desechable por prueba, creada con DDL.sql (+ DML.sql) en la carpeta temporal.
/// Uso: <c>using BaseDatosTemporal bd = BaseDatosTemporal.Crear();</c>
/// </summary>
public sealed class BaseDatosTemporal : IDisposable
{
    /// <summary>Fecha fija posterior a los datos de prueba (5 de noviembre de 2026).</summary>
    public static readonly DateTime FechaPruebas = new DateTime(2026, 11, 6, 9, 0, 0);

    private BaseDatosTemporal(string ruta)
    {
        Ruta = ruta;
        Fabrica = new FabricaConexiones(ruta);
    }

    public string Ruta { get; }

    public IFabricaConexiones Fabrica { get; }

    public static BaseDatosTemporal Crear(bool conDatosPrueba = true)
    {
        string carpeta = Path.Combine(Path.GetTempPath(), "electro_pruebas");
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, $"prueba_{Guid.NewGuid():N}.db");
        InicializadorBaseDatos.Crear(ruta, conDatosPrueba);
        return new BaseDatosTemporal(ruta);
    }

    public SistemaElectro AbrirSistema(IReloj? reloj = null) =>
        SistemaElectro.Abrir(Ruta, reloj ?? new RelojFijo(FechaPruebas));

    /// <summary>Ejecuta una consulta escalar de verificación (solo para pruebas).</summary>
    public object? Escalar(string sql)
    {
        using SqliteConnection conexion = Fabrica.Abrir();
        using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    }

    public long Contar(string sql) => Convert.ToInt64(Escalar(sql), System.Globalization.CultureInfo.InvariantCulture);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (string sufijo in new[] { "", "-journal", "-wal", "-shm" })
        {
            try
            {
                File.Delete(Ruta + sufijo);
            }
            catch (IOException)
            {
                // Si otro proceso aún la tiene abierta, la carpeta temporal del sistema la limpiará.
            }
        }
    }
}
