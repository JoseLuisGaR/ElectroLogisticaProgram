// Ruta: src/Electro.Consola/Escenarios/EscenarioBenchmarkAbb.cs · Responsable: A
using System;
using System.Globalization;
using System.IO;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Rendimiento;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 4 · A: benchmark de búsqueda ABB vs. secuencial con 10,000, 50,000 y 100,000 claves.
/// Uso: <c>dotnet run -c Release --project src/Electro.Consola -- --bench-abb [rapido]</c>.
/// Exporta resultados/bench_abb.csv para scripts/graficas.py.
/// </summary>
public sealed class EscenarioBenchmarkAbb : IEscenarioConsola
{
    public string Clave => "babb";

    public string Titulo => "Benchmark: búsqueda en ABB vs. búsqueda secuencial";

    public int Orden => 45;

    public string? ArgumentoCli => "--bench-abb";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        bool rapido = string.Equals(contexto.ArgumentoPosicional(0), "rapido", StringComparison.OrdinalIgnoreCase);
        ConfiguracionBenchmark configuracion = rapido ? ConfiguracionBenchmark.Rapida() : ConfiguracionBenchmark.PorDefecto();
#if DEBUG
        o.WriteLine("AVISO: compilación Debug. Para el reporte ejecute con -c Release.");
#endif
        o.WriteLine($"Tamaños: {string.Join(", ", configuracion.Tamanos)} · calentamiento {configuracion.CorridasCalentamiento} · corridas {configuracion.CorridasMedidas} · semilla {configuracion.Semilla}");
        o.WriteLine("Cada corrida: 10,000 búsquedas (mitad existentes, mitad inexistentes).");
        ArregloDinamico<MedicionBusquedaAbb> mediciones = new BenchmarkBusquedaAbb(configuracion).Ejecutar(10_000);

        o.WriteLine();
        o.WriteLine($"   {"Algoritmo",-36} {"n",8} {"Promedio ms",12} {"Desv. ms",9} {"Altura",7} {"⌈log₂(n+1)⌉",12} {"Comp./búsq.",12}");
        foreach (MedicionBusquedaAbb m in mediciones)
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0,-36} {1,8} {2,12:F3} {3,9:F3} {4,7} {5,12} {6,12:F1}",
                m.Algoritmo, m.N, m.PromedioMs, m.DesviacionMs, m.AlturaArbol == 0 ? "—" : m.AlturaArbol.ToString(CultureInfo.InvariantCulture),
                m.AlturaTeorica, m.ComparacionesPromedio));
        }
        string ruta = Path.Combine(contexto.CarpetaResultados, rapido ? "bench_abb_rapido.csv" : "bench_abb.csv");
        ExportadorCsv.EscribirBusquedaAbb(ruta, mediciones);
        o.WriteLine();
        o.WriteLine($"CSV exportado: {ruta}");
        return 0;
    }
}
