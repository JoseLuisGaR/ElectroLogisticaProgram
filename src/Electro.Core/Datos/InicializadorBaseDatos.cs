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

    /// <summary>
    /// Migración incremental de bases creadas con una versión anterior del esquema: agrega
    /// almacenes.capacidad_m3 (con su CHECK) si falta y fija las capacidades de los almacenes del DML.
    /// Es idempotente y corre en una transacción. Devuelve true si cambió algo.
    /// </summary>
    public static bool Migrar(IFabricaConexiones fabrica)
    {
        Validar.NoNulo(fabrica, "fabrica");
        return new EjecutorTransaccional(fabrica).Ejecutar((conexion, transaccion) =>
        {
            using SqliteCommand existe = conexion.CreateCommand();
            existe.Transaction = transaccion;
            existe.CommandText = "SELECT COUNT(*) FROM pragma_table_info('almacenes') WHERE name = 'capacidad_m3';";
            if ((long)existe.ExecuteScalar()! == 1)
            {
                return false;
            }
            EjecutarScript(conexion, transaccion,
                "ALTER TABLE almacenes ADD COLUMN capacidad_m3 REAL NOT NULL DEFAULT 1000 " +
                "CONSTRAINT ck_almacenes_capacidad CHECK (capacidad_m3 > 0);" +
                "UPDATE almacenes SET capacidad_m3 = 120.0 WHERE codigo IN ('ALM-NTE', 'ALM-SUR');" +
                "UPDATE almacenes SET capacidad_m3 = 20.0 WHERE codigo = 'SUC-CEN';");
            return true;
        });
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
