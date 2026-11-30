// Ruta: src/Electro.Consola/Escenarios/EscenarioBenchmarkOrdenamiento.cs · Responsable: A
using System;
using System.Globalization;
using System.IO;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 6 · A: banco de ordenamiento (QuickSort 3 vías, MergeSort, InsertionSort ≤ 10,000) con
/// 10,000, 50,000 y 100,000 pedidos aleatorios y ya ordenados, por urgencia (muchas claves
/// repetidas) y por precio (casi todas distintas). Exporta resultados/bench_ordenamiento.csv.
/// Uso: <c>dotnet run -c Release --project src/Electro.Consola -- --bench-orden [rapido]</c>.
/// </summary>
public sealed class EscenarioBenchmarkOrdenamiento : IEscenarioConsola
{
    public string Clave => "bord";

    public string Titulo => "Benchmark de ordenamiento: QuickSort vs. MergeSort (+ inserción)";

    public int Orden => 65;

    public string? ArgumentoCli => "--bench-orden";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        bool rapido = string.Equals(contexto.ArgumentoPosicional(0), "rapido", StringComparison.OrdinalIgnoreCase);
        ConfiguracionBenchmark configuracion = rapido ? ConfiguracionBenchmark.Rapida() : ConfiguracionBenchmark.PorDefecto();
#if DEBUG
        o.WriteLine("AVISO: compilación Debug. Para el reporte ejecute con -c Release.");
#endif
        o.WriteLine($"Tamaños: {string.Join(", ", configuracion.Tamanos)} · calentamiento {configuracion.CorridasCalentamiento} · corridas {configuracion.CorridasMedidas} · semilla {configuracion.Semilla}");

        BancoBenchmarks banco = new BancoBenchmarks(configuracion);
        ArregloDinamico<MedicionBenchmark> todas = new ArregloDinamico<MedicionBenchmark>();
        foreach (CriterioOrden criterio in new[] { CriterioOrden.Urgencia, CriterioOrden.Precio })
        {
            foreach (MedicionBenchmark m in banco.EjecutarOrdenamientos(criterio))
            {
                todas.Agregar(m);
                o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0,-34} {1,-22} n={2,7} {3,12:F3} ± {4,8:F3} ms",
                    m.Algoritmo, m.Escenario, m.N, m.PromedioMs, m.DesviacionMs));
            }
        }
        string ruta = Path.Combine(contexto.CarpetaResultados, rapido ? "bench_ordenamiento_rapido.csv" : "bench_ordenamiento.csv");
        ExportadorCsv.EscribirMediciones(ruta, todas);
        o.WriteLine($"CSV exportado: {ruta}");
        return 0;
    }
}
