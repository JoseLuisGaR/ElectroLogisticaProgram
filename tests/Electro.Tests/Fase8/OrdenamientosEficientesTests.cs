// Ruta: tests/Electro.Tests/Fase8/OrdenamientosEficientesTests.cs · Responsable: B
using System;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase8;

/// <summary>HeapSort y RadixSort LSD: correctos en todos los criterios, casos límite y en el banco de pruebas.</summary>
public class OrdenamientosEficientesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(33)]
    [InlineData(20_000)]
    public void HeapSort_OrdenaIgualQueArraySort(int n)
    {
        Random azar = new Random(n + 7);
        long[] datos = new long[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = azar.Next(-1000, 1000);   // con muchos repetidos
        }
        long[] esperado = (long[])datos.Clone();
        Array.Sort(esperado);

        new HeapSort<long>().Ordenar(datos, n, new ComparadorEntero64());

        Assert.Equal(esperado, datos);
    }

    [Theory]
    [InlineData(CriterioOrden.Precio)]
    [InlineData(CriterioOrden.Peso)]
    [InlineData(CriterioOrden.CodigoPostal)]
    [InlineData(CriterioOrden.Urgencia)]
    public void HeapYRadix_DejanLosPedidosEnOrdenSegunElCriterio(CriterioOrden criterio)
    {
        IComparador<ResumenPedido> comparador = FabricaComparadores.Crear(criterio);
        foreach (IOrdenador<ResumenPedido> ordenador in new IOrdenador<ResumenPedido>[]
                 { new HeapSort<ResumenPedido>(), new RadixSortLsd<ResumenPedido>(new ClavePedido(criterio)) })
        {
            ResumenPedido[] pedidos = GeneradorDatos.GenerarResumenes(15_000, 5);
            ordenador.Ordenar(pedidos, pedidos.Length, comparador);
            for (int i = 1; i < pedidos.Length; i++)
            {
                Assert.True(comparador.Comparar(pedidos[i - 1], pedidos[i]) <= 0, $"{ordenador.Nombre} falla en {i}");
            }
        }
    }

    [Fact]
    public void RadixSort_EsEstable()
    {
        ResumenPedido[] pedidos = GeneradorDatos.GenerarResumenes(10_000, 11);   // ids 1..n en orden original
        new RadixSortLsd<ResumenPedido>(new ClavePedido(CriterioOrden.Urgencia))
            .Ordenar(pedidos, pedidos.Length, FabricaComparadores.Crear(CriterioOrden.Urgencia));
        for (int i = 1; i < pedidos.Length; i++)
        {
            if (pedidos[i - 1].Urgencia == pedidos[i].Urgencia)
            {
                Assert.True(pedidos[i - 1].IdPedido < pedidos[i].IdPedido);
            }
        }
    }

    [Fact]
    public void Banco_IncluyeLosCincoAlgoritmosYLasFichasDeComplejidad()
    {
        ArregloDinamicoDeMediciones(out int heap, out int radix, out int total);
        Assert.True(heap > 0);
        Assert.True(radix > 0);
        Assert.Equal(2 * 2 * 5, total);   // 2 tamaños × 2 escenarios × 5 algoritmos (Insertion entra: n ≤ 10,000)
        Assert.Equal(5, ComplejidadOrdenamiento.Fichas().Length);
    }

    private static void ArregloDinamicoDeMediciones(out int heap, out int radix, out int total)
    {
        heap = radix = total = 0;
        foreach (MedicionBenchmark m in new BancoBenchmarks(ConfiguracionBenchmark.Rapida()).EjecutarOrdenamientos(CriterioOrden.Precio))
        {
            total++;
            heap += m.Algoritmo == "HeapSort" ? 1 : 0;
            radix += m.Algoritmo == "RadixSort LSD" ? 1 : 0;
        }
    }
}
