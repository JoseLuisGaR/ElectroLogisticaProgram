// Ruta: src/Electro.Core/Datos/Rendimiento/BenchmarkIndices.cs · Responsable: C
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Rendimiento;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Rendimiento;

/// <summary>
/// Efecto de los índices de SQLite (Fase 6, C): consultas por SKU (igualdad sobre un índice
/// único) y por categoría (índice no único) con y sin su índice, y el costo de mantener los
/// índices durante una carga por lote.
/// </summary>
/// <remarks>
/// Con índice, SQLite busca en un árbol B: O(log n) por consulta. Sin él recorre toda la tabla:
/// O(n) por consulta. Cada índice adicional obliga a actualizar su árbol en cada INSERT.
/// </remarks>
public sealed class BenchmarkIndices
{
    public const string SkuConIndice = "Consulta por SKU con índice";
    public const string SkuSinIndice = "Consulta por SKU sin índice";
    public const string CategoriaConIndice = "Consulta por categoría con índice";
    public const string CategoriaSinIndice = "Consulta por categoría sin índice";
    public const string InsercionConIndices = "Inserción por lote con índices";
    public const string InsercionSinIndices = "Inserción por lote sin índices";

    private readonly ConfiguracionBenchmark _configuracion;
    private readonly string _carpeta;

    public BenchmarkIndices(ConfiguracionBenchmark configuracion, string carpetaTemporal)
    {
        _configuracion = Validar.NoNulo(configuracion, "configuracion");
        _carpeta = Path.GetFullPath(Validar.TextoNoVacio(carpetaTemporal, "carpetaTemporal"));
    }

    public ArregloDinamico<MedicionBenchmark> Ejecutar(int consultasPorCorrida = 200)
    {
        Validar.Positivo(consultasPorCorrida, "consultasPorCorrida");
        Directory.CreateDirectory(_carpeta);
        ArregloDinamico<MedicionBenchmark> mediciones = new ArregloDinamico<MedicionBenchmark>();
        foreach (int n in _configuracion.Tamanos)
        {
            mediciones.Agregar(MedirInsercion(InsercionConIndices, n, quitarIndices: false));
            mediciones.Agregar(MedirInsercion(InsercionSinIndices, n, quitarIndices: true));

            string ruta = Path.Combine(_carpeta, $"bench_indices_{Guid.NewGuid():N}.db");
            try
            {
                InicializadorBaseDatos.Crear(ruta, incluirDatosPrueba: false);
                using SqliteConnection conexion = new FabricaConexiones(ruta).Abrir();
                using (SqliteTransaction transaccion = conexion.BeginTransaction())
                {
                    BenchmarkCargaMasiva.Insertar(conexion, transaccion, n, _configuracion.Semilla);
                    transaccion.Commit();
                }
                Ejecutar(conexion, "ANALYZE;");
                string[] skus = Consultas(n, consultasPorCorrida, porSku: true);
                string[] categorias = Consultas(n, consultasPorCorrida, porSku: false);
                const string porSku = "SELECT id_electrodomestico FROM electrodomesticos WHERE sku = @v;";
                const string porCategoria = "SELECT COUNT(*) FROM electrodomesticos WHERE categoria = @v;";

                mediciones.Agregar(MedirConsultas(SkuConIndice, conexion, porSku, skus, n));
                mediciones.Agregar(MedirConsultas(CategoriaConIndice, conexion, porCategoria, categorias, n));
                Ejecutar(conexion, "DROP INDEX ux_electrodomesticos_sku; DROP INDEX ix_electrodomesticos_categoria;");
                mediciones.Agregar(MedirConsultas(SkuSinIndice, conexion, porSku, skus, n));
                mediciones.Agregar(MedirConsultas(CategoriaSinIndice, conexion, porCategoria, categorias, n));
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                BenchmarkCargaMasiva.BorrarConAuxiliares(ruta);
            }
        }
        return mediciones;
    }

    private MedicionBenchmark MedirConsultas(string nombre, SqliteConnection conexion, string sql, string[] valores, int n)
    {
        using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = sql;
        SqliteParameter parametro = comando.Parameters.Add("@v", SqliteType.Text);
        comando.Prepare();
        void Trabajo()
        {
            for (int i = 0; i < valores.Length; i++)
            {
                parametro.Value = valores[i];
                comando.ExecuteScalar();
            }
        }
        for (int i = 0; i < _configuracion.CorridasCalentamiento; i++)
        {
            Trabajo();
        }
        double[] tiempos = new double[_configuracion.CorridasMedidas];
        for (int i = 0; i < tiempos.Length; i++)
        {
            Stopwatch reloj = Stopwatch.StartNew();
            Trabajo();
            reloj.Stop();
            tiempos[i] = reloj.Elapsed.TotalMilliseconds;
        }
        return new MedicionBenchmark(nombre, $"{valores.Length} consultas", n, tiempos.Length,
            Estadistica.Promedio(tiempos, tiempos.Length), Estadistica.DesviacionEstandar(tiempos, tiempos.Length));
    }

    private MedicionBenchmark MedirInsercion(string nombre, int n, bool quitarIndices)
    {
        int total = _configuracion.CorridasCalentamiento + _configuracion.CorridasMedidas;
        double[] tiempos = new double[_configuracion.CorridasMedidas];
        for (int corrida = 0; corrida < total; corrida++)
        {
            string ruta = Path.Combine(_carpeta, $"bench_insercion_{Guid.NewGuid():N}.db");
            try
            {
                InicializadorBaseDatos.Crear(ruta, incluirDatosPrueba: false);
                using SqliteConnection conexion = new FabricaConexiones(ruta).Abrir();
                if (quitarIndices)
                {
                    Ejecutar(conexion, "DROP INDEX ux_electrodomesticos_sku; DROP INDEX ix_electrodomesticos_categoria; DROP INDEX ix_electrodomesticos_marca;");
                }
                Stopwatch reloj = Stopwatch.StartNew();
                using (SqliteTransaction transaccion = conexion.BeginTransaction())
                {
                    BenchmarkCargaMasiva.Insertar(conexion, transaccion, n, _configuracion.Semilla);
                    transaccion.Commit();
                }
                reloj.Stop();
                if (corrida >= _configuracion.CorridasCalentamiento)
                {
                    tiempos[corrida - _configuracion.CorridasCalentamiento] = reloj.Elapsed.TotalMilliseconds;
                }
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                BenchmarkCargaMasiva.BorrarConAuxiliares(ruta);
            }
        }
        return new MedicionBenchmark(nombre, "electrodomesticos", n, tiempos.Length,
            Estadistica.Promedio(tiempos, tiempos.Length), Estadistica.DesviacionEstandar(tiempos, tiempos.Length));
    }

    /// <summary>SKU existentes al azar (la mitad) e inexistentes (la otra mitad), o categorías existentes.</summary>
    private string[] Consultas(int n, int cantidad, bool porSku)
    {
        Random azar = new Random(_configuracion.Semilla + n);
        string[] valores = new string[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            valores[i] = porSku
                ? (i % 2 == 0 ? "BEN-" + azar.Next(0, n).ToString("0000000", CultureInfo.InvariantCulture) : "NO-EXISTE-" + i.ToString(CultureInfo.InvariantCulture))
                : "Categoria" + azar.Next(0, 20).ToString("00", CultureInfo.InvariantCulture);
        }
        return valores;
    }

    private static void Ejecutar(SqliteConnection conexion, string sql)
    {
        using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}
