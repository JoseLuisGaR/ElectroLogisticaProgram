// Ruta: src/Electro.Core/Datos/Respaldo/ServicioRespaldo.cs · Responsable: C
using System.IO;
using System.Text;
using Electro.Core.Comun;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Respaldo;

/// <summary>Resultado de PRAGMA integrity_check y PRAGMA foreign_key_check.</summary>
public sealed class ResultadoIntegridad
{
    public bool Correcta { get; init; }

    /// <summary>«ok» o los mensajes de integrity_check.</summary>
    public string IntegrityCheck { get; init; } = "";

    public int ViolacionesLlaveForanea { get; init; }

    /// <summary>Filas de foreign_key_check (tabla, rowid, tabla referida).</summary>
    public string Detalle { get; init; } = "";
}

/// <summary>
/// Respaldo y restauración en línea con la API de backup de SQLite
/// (<see cref="SqliteConnection.BackupDatabase(SqliteConnection)"/>): copia página por página
/// una imagen consistente de la base aunque esté abierta, sin cerrar la aplicación.
/// </summary>
public sealed class ServicioRespaldo
{
    private readonly IFabricaConexiones _fabrica;

    public ServicioRespaldo(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    /// <summary>Crea (o reemplaza) el archivo de respaldo y devuelve su ruta completa.</summary>
    public string Respaldar(string rutaDestino)
    {
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaDestino, "rutaDestino"));
        if (string.Equals(ruta, _fabrica.RutaBaseDatos, System.StringComparison.OrdinalIgnoreCase))
        {
            throw new DatosInvalidosException("rutaDestino", "el respaldo no puede sobrescribir la base en uso.");
        }
        string? carpeta = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }
        if (File.Exists(ruta))
        {
            File.Delete(ruta);
        }
        using SqliteConnection origen = _fabrica.Abrir();
        using SqliteConnection destino = new SqliteConnection(Cadena(ruta, SqliteOpenMode.ReadWriteCreate));
        destino.Open();
        origen.BackupDatabase(destino);
        return ruta;
    }

    /// <summary>Copia el respaldo sobre la base en uso. Después hay que recargar la memoria (SistemaElectro.RestaurarDesde lo hace).</summary>
    public void Restaurar(string rutaRespaldo)
    {
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaRespaldo, "rutaRespaldo"));
        if (!File.Exists(ruta))
        {
            throw new EntidadNoEncontradaException("respaldo", ruta);
        }
        using SqliteConnection respaldo = new SqliteConnection(Cadena(ruta, SqliteOpenMode.ReadOnly));
        respaldo.Open();
        using SqliteConnection destino = _fabrica.Abrir();
        respaldo.BackupDatabase(destino);
    }

    public ResultadoIntegridad VerificarIntegridad()
    {
        using SqliteConnection conexion = _fabrica.Abrir();
        StringBuilder integridad = new StringBuilder();
        using (SqliteCommand comando = conexion.CreateCommand())
        {
            comando.CommandText = "PRAGMA integrity_check;";
            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                integridad.Append(integridad.Length == 0 ? "" : "; ").Append(lector.GetString(0));
            }
        }
        int violaciones = 0;
        StringBuilder detalle = new StringBuilder();
        using (SqliteCommand comando = conexion.CreateCommand())
        {
            comando.CommandText = "PRAGMA foreign_key_check;";
            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                violaciones++;
                detalle.Append(lector.GetString(0)).Append(" fila ").Append(lector.IsDBNull(1) ? "?" : lector.GetInt64(1).ToString(System.Globalization.CultureInfo.InvariantCulture))
                       .Append(" → ").Append(lector.GetString(2)).Append("; ");
            }
        }
        string texto = integridad.ToString();
        return new ResultadoIntegridad
        {
            Correcta = texto == "ok" && violaciones == 0,
            IntegrityCheck = texto,
            ViolacionesLlaveForanea = violaciones,
            Detalle = detalle.ToString()
        };
    }

    private static string Cadena(string ruta, SqliteOpenMode modo) =>
        new SqliteConnectionStringBuilder { DataSource = ruta, Mode = modo, Pooling = false }.ToString();
}
