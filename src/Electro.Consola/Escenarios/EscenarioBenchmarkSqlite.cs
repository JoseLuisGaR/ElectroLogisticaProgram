// Ruta: src/Electro.Consola/Escenarios/EscenarioBenchmarkSqlite.cs · Responsable: C
using System;
using System.Globalization;
using System.IO;
using Electro.Core.Datos.Rendimiento;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Rendimiento;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 6 · C: carga masiva fila por fila vs. por lote y efecto de los índices. Exporta
/// resultados/bench_carga_masiva.csv y resultados/bench_indices.csv. Las bases temporales van a
/// resultados/tmp (excluida en .gitignore) y se borran al terminar cada corrida.
/// Uso: <c>dotnet run -c Release --project src/Electro.Consola -- --bench-sqlite [rapido]</c>.
/// Aviso: fila por fila con 100,000 registros puede tardar varios minutos (una confirmación en disco por fila).
/// </summary>
public sealed class EscenarioBenchmarkSqlite : IEscenarioConsola
{
    public string Clave => "bsql";

    public string Titulo => "Benchmark SQLite: carga masiva e índices";

    public int Orden => 70;

    public string? ArgumentoCli => "--bench-sqlite";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        bool rapido = string.Equals(contexto.ArgumentoPosicional(0), "rapido", StringComparison.OrdinalIgnoreCase);
        ConfiguracionBenchmark configuracion = rapido ? ConfiguracionBenchmark.Rapida() : ConfiguracionBenchmark.PorDefecto();
        string temporal = Path.Combine(contexto.CarpetaResultados, "tmp");
        string sufijo = rapido ? "_rapido" : "";

        o.WriteLine("1) Carga masiva");
        ArregloDinamico<MedicionBenchmark> carga = new BenchmarkCargaMasiva(configuracion, temporal).Ejecutar();
        Mostrar(o, carga);
        string rutaCarga = Path.Combine(contexto.CarpetaResultados, $"bench_carga_masiva{sufijo}.csv");
        ExportadorCsv.EscribirMediciones(rutaCarga, carga);

        o.WriteLine("2) Índices");
        ArregloDinamico<MedicionBenchmark> indices = new BenchmarkIndices(configuracion, temporal).Ejecutar();
        Mostrar(o, indices);
        string rutaIndices = Path.Combine(contexto.CarpetaResultados, $"bench_indices{sufijo}.csv");
        ExportadorCsv.EscribirMediciones(rutaIndices, indices);

        o.WriteLine($"CSV exportados: {rutaCarga} · {rutaIndices}");
        return 0;
    }

    private static void Mostrar(TextWriter o, ArregloDinamico<MedicionBenchmark> mediciones)
    {
        foreach (MedicionBenchmark m in mediciones)
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0,-38} n={1,7} {2,12:F3} ± {3,9:F3} ms ({4} corridas)",
                m.Algoritmo, m.N, m.PromedioMs, m.DesviacionMs, m.Corridas));
        }
    }
}
