// Ruta: tests/Electro.Tests/Fase6/EstadisticaCsvTests.cs · Responsable: A
using System;
using System.IO;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class EstadisticaCsvTests
{
    [Fact]
    public void BancoBenchmarks_ConfiguracionRapida_MideAlgoritmosEscenariosYTamanos()
    {
        ArregloDinamico<MedicionBenchmark> mediciones = new BancoBenchmarks(ConfiguracionBenchmark.Rapida()).EjecutarOrdenamientos(CriterioOrden.Urgencia);

        // 2 tamaños × 2 escenarios × 5 algoritmos (Quick, Merge, Heap, Radix e Insertion; todos ≤ 10,000).
        Assert.Equal(20, mediciones.Cantidad);
        int insercion = 0;
        foreach (MedicionBenchmark m in mediciones)
        {
            Assert.True(m.PromedioMs >= 0);
            Assert.EndsWith("Urgencia", m.Escenario, StringComparison.Ordinal);
            insercion += m.Algoritmo.StartsWith("InsertionSort", StringComparison.Ordinal) ? 1 : 0;
        }
        Assert.Equal(4, insercion);
    }

    [Fact]
    public void BancoBenchmarks_OmiteInsercionArribaDelLimite()
    {
        ConfiguracionBenchmark configuracion = new ConfiguracionBenchmark { Tamanos = [10_001], CorridasCalentamiento = 0, CorridasMedidas = 1 };

        ArregloDinamico<MedicionBenchmark> mediciones = new BancoBenchmarks(configuracion).EjecutarOrdenamientos(CriterioOrden.Precio);

        Assert.Equal(8, mediciones.Cantidad);   // QuickSort, MergeSort, HeapSort y RadixSort × 2 escenarios
        foreach (MedicionBenchmark m in mediciones)
        {
            Assert.DoesNotContain("Insertion", m.Algoritmo, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ExportadorCsv_EscalaCadaSerieASuPrimerPunto()
    {
        ArregloDinamico<MedicionBenchmark> mediciones = new ArregloDinamico<MedicionBenchmark>();
        mediciones.Agregar(new MedicionBenchmark("QS", "Aleatorio", 1_024, 5, 10.0, 1.0));
        mediciones.Agregar(new MedicionBenchmark("QS", "Aleatorio", 2_048, 5, 21.0, 1.5));
        mediciones.Agregar(new MedicionBenchmark("MS", "Aleatorio", 1_024, 5, 4.0, 0.5));
        string ruta = Path.Combine(Path.GetTempPath(), "electro_pruebas", $"csv_{Guid.NewGuid():N}.csv");
        try
        {
            ExportadorCsv.EscribirMediciones(ruta, mediciones);
            string[] lineas = File.ReadAllLines(ruta);

            Assert.Equal("algoritmo,escenario,n,corridas,promedio_ms,desviacion_ms,teorica_nlogn_ms,teorica_n2_ms,teorica_n_ms,teorica_logn_ms", lineas[0]);
            Assert.StartsWith("QS,Aleatorio,1024,5,10,1,10,10,10,10", lineas[1], StringComparison.Ordinal);
            // n log n escalada: 10 × (2048·11)/(1024·10) = 22; n² escalada: 40; n: 20; log n: 11.
            Assert.Equal("QS,Aleatorio,2048,5,21,1.5,22,40,20,11", lineas[2]);
            Assert.StartsWith("MS,Aleatorio,1024,5,4,0.5,4,4,4,4", lineas[3], StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
