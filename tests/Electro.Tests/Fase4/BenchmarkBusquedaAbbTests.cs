// Ruta: tests/Electro.Tests/Fase4/BenchmarkBusquedaAbbTests.cs · Responsable: A
using System;
using System.IO;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase4;

public class BenchmarkBusquedaAbbTests
{
    [Fact]
    public void Ejecutar_ConfiguracionRapida_MideLosTresAlgoritmosPorTamano()
    {
        ArregloDinamico<MedicionBusquedaAbb> mediciones = new BenchmarkBusquedaAbb(ConfiguracionBenchmark.Rapida()).Ejecutar(500);

        Assert.Equal(6, mediciones.Cantidad);   // 2 tamaños × 3 algoritmos
        foreach (MedicionBusquedaAbb m in mediciones)
        {
            Assert.True(m.PromedioMs >= 0);
            Assert.Equal(2, m.Corridas);
            if (m.Algoritmo == BenchmarkBusquedaAbb.AbbBalanceado)
            {
                Assert.Equal(m.AlturaTeorica, m.AlturaArbol);
                Assert.True(m.ComparacionesPromedio <= m.AlturaArbol);
            }
            if (m.Algoritmo == BenchmarkBusquedaAbb.AbbAleatorio)
            {
                Assert.True(m.AlturaArbol >= m.AlturaTeorica);
            }
            if (m.Algoritmo == BenchmarkBusquedaAbb.Secuencial)
            {
                Assert.True(m.ComparacionesPromedio > m.N / 2.0);   // la mitad de las búsquedas recorre todo
            }
        }
    }

    [Fact]
    public void GeneradorDatos_EsReproducibleYSinRepetidos()
    {
        long[] a = GeneradorDatos.GenerarClavesUnicas(1_000, 7);
        long[] b = GeneradorDatos.GenerarClavesUnicas(1_000, 7);
        long[] ordenadas = GeneradorDatos.GenerarClavesOrdenadas(1_000, 7);

        Assert.Equal(a, b);
        long[] copia = (long[])a.Clone();
        Array.Sort(copia);
        Assert.Equal(ordenadas, copia);
        for (int i = 1; i < ordenadas.Length; i++)
        {
            Assert.True(ordenadas[i] > ordenadas[i - 1]);
        }
    }

    [Fact]
    public void Estadistica_PromedioYDesviacionMuestral()
    {
        double[] valores = { 2, 4, 4, 4, 5, 5, 7, 9 };

        Assert.Equal(5, Estadistica.Promedio(valores, valores.Length), 9);
        Assert.Equal(2.138089935, Estadistica.DesviacionEstandar(valores, valores.Length), 6);
        Assert.Equal(0, Estadistica.DesviacionEstandar(new double[] { 3 }, 1));
    }

    [Fact]
    public void CurvaTeorica_FactorAjustaAlPrimerPunto()
    {
        double k = CurvaTeorica.Factor(10, CurvaTeorica.NLogN(1_024));

        Assert.Equal(10, k * CurvaTeorica.NLogN(1_024), 9);
        Assert.Equal(10, CurvaTeorica.LogN(1_024), 9);
        Assert.Equal(0, CurvaTeorica.Factor(5, 0));
    }

    [Fact]
    public void ExportadorCsv_UsaCulturaInvarianteYCurvasEscaladas()
    {
        ArregloDinamico<MedicionBusquedaAbb> mediciones = new ArregloDinamico<MedicionBusquedaAbb>();
        mediciones.Agregar(new MedicionBusquedaAbb("ABB", "x", 1_000, 3, 1.5, 0.25, 10, 10, 9.5));
        mediciones.Agregar(new MedicionBusquedaAbb("ABB", "x", 4_000, 3, 2.0, 0.5, 12, 12, 11.2));
        string ruta = Path.Combine(Path.GetTempPath(), "electro_pruebas", $"csv_{Guid.NewGuid():N}.csv");
        try
        {
            ExportadorCsv.EscribirBusquedaAbb(ruta, mediciones);
            string[] lineas = File.ReadAllLines(ruta);

            Assert.Equal(3, lineas.Length);
            Assert.StartsWith("algoritmo,escenario,n,corridas,promedio_ms", lineas[0], StringComparison.Ordinal);
            Assert.Contains("1.5,0.25,10,10,9.5,1.5,1.5", lineas[1], StringComparison.Ordinal);   // teóricas = empírico en el primer punto
            Assert.Contains(",6", lineas[2], StringComparison.Ordinal);                         // lineal escalada: 1.5 × 4
            Assert.DoesNotContain(";", lineas[1], StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
