// Ruta: src/Electro.Core/Datos/Rendimiento/BenchmarkCargaMasiva.cs · Responsable: C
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
/// Benchmark de carga masiva (Fase 6, C): insertar n electrodomésticos fila por fila, donde cada
/// INSERT es su propia transacción implícita (autocommit), frente a insertarlos por lote en una
/// sola transacción con un comando preparado que se reutiliza.
/// </summary>
/// <remarks>
/// <para>Cada corrida usa una base nueva (solo el esquema) en <c>carpetaTemporal</c>; crearla no se
/// cronometra. En autocommit SQLite confirma cada fila en disco (journal + sincronización), así que
/// el costo por fila es dominado por la E/S; en lote solo hay una confirmación al final.</para>
/// <para>Como fila por fila con 100,000 registros puede tardar minutos, se mide con
/// <see cref="CorridasFilaPorFila"/> corridas (por omisión 3, sin calentamiento) y se documenta.</para>
/// </remarks>
public sealed class BenchmarkCargaMasiva
{
    public const string FilaPorFila = "Inserción fila por fila (autocommit)";
    public const string PorLote = "Inserción por lote (1 transacción)";

    private const string Insercion =
        "INSERT INTO electrodomesticos (sku, nombre, marca, categoria, peso_kg, volumen_m3, activo, fecha_alta) " +
        "VALUES (@sku, @nombre, @marca, @categoria, @peso, @volumen, 1, '2026-11-01T00:00:00');";

    private readonly ConfiguracionBenchmark _configuracion;
    private readonly string _carpeta;

    public BenchmarkCargaMasiva(ConfiguracionBenchmark configuracion, string carpetaTemporal)
    {
        _configuracion = Validar.NoNulo(configuracion, "configuracion");
        _carpeta = Path.GetFullPath(Validar.TextoNoVacio(carpetaTemporal, "carpetaTemporal"));
    }

    /// <summary>Corridas medidas para fila por fila (la más lenta).</summary>
    public int CorridasFilaPorFila { get; init; } = 3;

    public ArregloDinamico<MedicionBenchmark> Ejecutar()
    {
        Directory.CreateDirectory(_carpeta);
        ArregloDinamico<MedicionBenchmark> mediciones = new ArregloDinamico<MedicionBenchmark>();
        foreach (int n in _configuracion.Tamanos)
        {
            mediciones.Agregar(Medir(FilaPorFila, n, 0, Math.Min(CorridasFilaPorFila, _configuracion.CorridasMedidas), enLote: false));
            mediciones.Agregar(Medir(PorLote, n, _configuracion.CorridasCalentamiento, _configuracion.CorridasMedidas, enLote: true));
        }
        return mediciones;
    }

    private MedicionBenchmark Medir(string nombre, int n, int calentamiento, int corridas, bool enLote)
    {
        for (int i = 0; i < calentamiento; i++)
        {
            Correr(n, enLote);
        }
        double[] tiempos = new double[corridas];
        for (int i = 0; i < corridas; i++)
        {
            tiempos[i] = Correr(n, enLote);
        }
        return new MedicionBenchmark(nombre, "electrodomesticos", n, corridas,
            Estadistica.Promedio(tiempos, corridas), Estadistica.DesviacionEstandar(tiempos, corridas));
    }

    /// <summary>Crea una base vacía, inserta n filas y devuelve los milisegundos de la inserción.</summary>
    private double Correr(int n, bool enLote)
    {
        string ruta = Path.Combine(_carpeta, $"bench_carga_{Guid.NewGuid():N}.db");
        try
        {
            InicializadorBaseDatos.Crear(ruta, incluirDatosPrueba: false);
            using SqliteConnection conexion = new FabricaConexiones(ruta).Abrir();
            Stopwatch reloj = Stopwatch.StartNew();
            if (enLote)
            {
                using SqliteTransaction transaccion = conexion.BeginTransaction();
                Insertar(conexion, transaccion, n);
                transaccion.Commit();
            }
            else
            {
                Insertar(conexion, null, n);
            }
            reloj.Stop();
            return reloj.Elapsed.TotalMilliseconds;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            BorrarConAuxiliares(ruta);
        }
    }

    /// <summary>Un solo comando preparado; en cada fila solo cambian los valores de los parámetros.</summary>
    internal static void Insertar(SqliteConnection conexion, SqliteTransaction? transaccion, int n, int semilla = 2026)
    {
        Random azar = new Random(semilla);
        using SqliteCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = Insercion;
        SqliteParameter sku = comando.Parameters.Add("@sku", SqliteType.Text);
        SqliteParameter nombre = comando.Parameters.Add("@nombre", SqliteType.Text);
        SqliteParameter marca = comando.Parameters.Add("@marca", SqliteType.Text);
        SqliteParameter categoria = comando.Parameters.Add("@categoria", SqliteType.Text);
        SqliteParameter peso = comando.Parameters.Add("@peso", SqliteType.Real);
        SqliteParameter volumen = comando.Parameters.Add("@volumen", SqliteType.Real);
        comando.Prepare();
        for (int i = 0; i < n; i++)
        {
            sku.Value = "BEN-" + i.ToString("0000000", CultureInfo.InvariantCulture);
            nombre.Value = "Producto " + i.ToString(CultureInfo.InvariantCulture);
            marca.Value = "Marca" + azar.Next(0, 50).ToString("00", CultureInfo.InvariantCulture);
            categoria.Value = "Categoria" + azar.Next(0, 20).ToString("00", CultureInfo.InvariantCulture);
            peso.Value = 1 + azar.NextDouble() * 100;
            volumen.Value = 0.01 + azar.NextDouble();
            comando.ExecuteNonQuery();
        }
    }

    internal static void BorrarConAuxiliares(string ruta)
    {
        foreach (string sufijo in new[] { "", "-journal", "-wal", "-shm" })
        {
            try
            {
                File.Delete(ruta + sufijo);
            }
            catch (IOException)
            {
                // La carpeta temporal se puede limpiar después; el resultado no depende de esto.
            }
        }
    }
}
