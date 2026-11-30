// Ruta: tests/Electro.Tests/Fase6/BenchmarkSqliteTests.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Datos.Rendimiento;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class BenchmarkSqliteTests
{
    private static readonly ConfiguracionBenchmark Pequena = new ConfiguracionBenchmark
    {
        Tamanos = [300],
        CorridasCalentamiento = 0,
        CorridasMedidas = 2
    };

    private static string CarpetaTemporal() => Path.Combine(Path.GetTempPath(), "electro_pruebas", "bench_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void CargaMasiva_MideAmbasEstrategiasYLimpiaLasBases()
    {
        string carpeta = CarpetaTemporal();
        try
        {
            ArregloDinamico<MedicionBenchmark> mediciones = new BenchmarkCargaMasiva(Pequena, carpeta) { CorridasFilaPorFila = 1 }.Ejecutar();

            Assert.Equal(2, mediciones.Cantidad);
            Assert.Equal(BenchmarkCargaMasiva.FilaPorFila, mediciones[0].Algoritmo);
            Assert.Equal(1, mediciones[0].Corridas);
            Assert.Equal(BenchmarkCargaMasiva.PorLote, mediciones[1].Algoritmo);
            Assert.Empty(Directory.GetFiles(carpeta, "*.db"));
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }

    [Fact]
    public void Indices_MideConsultasConYSinIndiceEInsercion()
    {
        string carpeta = CarpetaTemporal();
        try
        {
            ArregloDinamico<MedicionBenchmark> mediciones = new BenchmarkIndices(Pequena, carpeta).Ejecutar(20);

            Assert.Equal(6, mediciones.Cantidad);
            string[] esperados =
            {
                BenchmarkIndices.InsercionConIndices, BenchmarkIndices.InsercionSinIndices, BenchmarkIndices.SkuConIndice,
                BenchmarkIndices.CategoriaConIndice, BenchmarkIndices.SkuSinIndice, BenchmarkIndices.CategoriaSinIndice
            };
            for (int i = 0; i < esperados.Length; i++)
            {
                Assert.Equal(esperados[i], mediciones[i].Algoritmo);
                Assert.True(mediciones[i].PromedioMs >= 0);
            }
            Assert.Empty(Directory.GetFiles(carpeta, "*.db"));
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }
}
