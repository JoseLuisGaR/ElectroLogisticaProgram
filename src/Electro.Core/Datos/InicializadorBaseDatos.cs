// Ruta: src/Electro.Core/Datos/InicializadorBaseDatos.cs · Responsable: C
using System.IO;
using System.Reflection;
using System.Text;
using Electro.Core.Comun;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos;

/// <summary>Número de filas de una tabla (pestaña Estado y escenario --crear-bd).</summary>
public sealed class ConteoTabla
{
    public ConteoTabla(string tabla, long filas)
    {
        Tabla = tabla;
        Filas = filas;
    }

    public string Tabla { get; }

    public long Filas { get; }
}

/// <summary>
/// Crea la base desde los scripts DDL.sql y DML.sql, embebidos en Electro.Core como recursos.
/// Todo el script corre en una sola transacción: o queda el esquema completo o no queda nada.
/// </summary>
public static class InicializadorBaseDatos
{
    private const string PrefijoRecurso = "Electro.Core.Sql.";

    /// <summary>Las 16 tablas del esquema, en orden de dependencia.</summary>
    public static readonly string[] Tablas =
    {
        "nodos_red", "almacenes", "electrodomesticos", "historial_precios", "inventario",
        "clientes", "pedidos", "detalle_pedido", "historial_estados_pedido", "envios",
        "vehiculos", "asignaciones_envio", "tramos", "rutas", "ruta_paradas", "bitacora_operaciones"
    };

    public static void Crear(string rutaBaseDatos, bool incluirDatosPrueba = true, bool sobrescribir = false)
    {
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaBaseDatos, "rutaBaseDatos"));
        if (File.Exists(ruta))
        {
            if (!sobrescribir)
            {
                throw new ElectroException($"La base de datos ya existe: {ruta}. Use la opción de sobrescribir.");
            }
            BorrarArchivos(ruta);
        }
        string? carpeta = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }

        string ddl = LeerScript("DDL.sql");
        string? dml = incluirDatosPrueba ? LeerScript("DML.sql") : null;
        try
        {
            new EjecutorTransaccional(new FabricaConexiones(ruta)).Ejecutar((conexion, transaccion) =>
            {
                EjecutarScript(conexion, transaccion, ddl);
                if (dml != null)
                {
                    EjecutarScript(conexion, transaccion, dml);
                }
            });
        }
        catch
        {
            BorrarArchivos(ruta);   // no dejar un archivo vacío o a medias
            throw;
        }
    }

    public static bool EsquemaExiste(IFabricaConexiones fabrica)
    {
        Validar.NoNulo(fabrica, "fabrica");
        if (!File.Exists(fabrica.RutaBaseDatos) || new FileInfo(fabrica.RutaBaseDatos).Length == 0)
        {
            return false;
        }
        using SqliteConnection conexion = fabrica.Abrir();
        using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'bitacora_operaciones';";
        return (long)comando.ExecuteScalar()! == 1;
    }

    public static string LeerScript(string nombreArchivo)
    {
        Validar.TextoNoVacio(nombreArchivo, "nombreArchivo");
        Assembly ensamblado = typeof(InicializadorBaseDatos).Assembly;
        using Stream flujo = ensamblado.GetManifestResourceStream(PrefijoRecurso + nombreArchivo)
            ?? throw new EntidadNoEncontradaException("script SQL embebido", nombreArchivo);
        using StreamReader lector = new StreamReader(flujo, Encoding.UTF8);
        return lector.ReadToEnd();
    }

    /// <summary>Ejecuta un script con varias sentencias dentro de la transacción indicada.</summary>
    public static void EjecutarScript(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        Validar.NoNulo(conexion, "conexion");
        Validar.NoNulo(transaccion, "transaccion");
        using SqliteCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = Validar.TextoNoVacio(sql, "sql");
        comando.ExecuteNonQuery();
    }

    /// <summary>Filas por tabla. Los nombres vienen de <see cref="Tablas"/>, nunca del usuario.</summary>
    public static ConteoTabla[] ContarFilas(IFabricaConexiones fabrica)
    {
        Validar.NoNulo(fabrica, "fabrica");
        ConteoTabla[] conteos = new ConteoTabla[Tablas.Length];
        using SqliteConnection conexion = fabrica.Abrir();
        for (int i = 0; i < Tablas.Length; i++)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $"SELECT COUNT(*) FROM {Tablas[i]};";
            conteos[i] = new ConteoTabla(Tablas[i], (long)comando.ExecuteScalar()!);
        }
        return conteos;
    }

    private static void BorrarArchivos(string ruta)
    {
        SqliteConnection.ClearAllPools();
        string[] sufijos = { "", "-journal", "-wal", "-shm" };
        foreach (string sufijo in sufijos)
        {
            string archivo = ruta + sufijo;
            if (File.Exists(archivo))
            {
                File.Delete(archivo);
            }
        }
    }
}
