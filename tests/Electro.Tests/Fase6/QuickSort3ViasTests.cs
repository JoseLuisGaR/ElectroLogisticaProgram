// Ruta: tests/Electro.Tests/Fase6/QuickSort3ViasTests.cs · Responsable: B
using System;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class QuickSort3ViasTests
{
    private static readonly ComparadorEntero64 PorValor = new ComparadorEntero64();

    private static void AssertOrdenado<T>(T[] datos, IComparador<T> comparador)
    {
        for (int i = 1; i < datos.Length; i++)
        {
            Assert.True(comparador.Comparar(datos[i - 1], datos[i]) <= 0, $"Desorden en la posición {i}.");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(17)]
    [InlineData(1_000)]
    public void OrdenaAleatorios_IgualQueArraySort(int n)
    {
        Random azar = new Random(n);
        long[] datos = new long[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = azar.Next(-1_000, 1_000);
        }
        long[] esperado = (long[])datos.Clone();
        Array.Sort(esperado);

        new QuickSort3Vias<long>().Ordenar(datos, n, PorValor);

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void CienMilOrdenados_ProfundidadLogaritmica()
    {
        long[] datos = new long[100_000];
        for (int i = 0; i < datos.Length; i++)
        {
            datos[i] = i;
        }
        QuickSort3Vias<long> quick = new QuickSort3Vias<long>();

        quick.Ordenar(datos, datos.Length, PorValor);

        AssertOrdenado(datos, PorValor);
        Assert.True(quick.ProfundidadMaximaUltimaEjecucion <= 17, $"Profundidad {quick.ProfundidadMaximaUltimaEjecucion}");
    }

    [Fact]
    public void CienMilInvertidos_SinDesbordamiento()
    {
        long[] datos = new long[100_000];
        for (int i = 0; i < datos.Length; i++)
        {
            datos[i] = datos.Length - i;
        }
        QuickSort3Vias<long> quick = new QuickSort3Vias<long>();

        quick.Ordenar(datos, datos.Length, PorValor);

        AssertOrdenado(datos, PorValor);
        Assert.True(quick.ProfundidadMaximaUltimaEjecucion <= 17);
    }

    [Fact]
    public void CienMilPedidosPorUrgencia_CincoClavesMuyRepetidas()
    {
        ResumenPedido[] pedidos = GeneradorDatos.GenerarResumenes(100_000, 2026);
        IComparador<ResumenPedido> porUrgencia = FabricaComparadores.Crear(CriterioOrden.Urgencia);
        QuickSort3Vias<ResumenPedido> quick = new QuickSort3Vias<ResumenPedido>();

        quick.Ordenar(pedidos, pedidos.Length, porUrgencia);

        AssertOrdenado(pedidos, porUrgencia);
        // Con 3 vías, cada partición fija todo un bloque de iguales: con 5 claves la recursión es mínima.
        Assert.True(quick.ProfundidadMaximaUltimaEjecucion <= 5, $"Profundidad {quick.ProfundidadMaximaUltimaEjecucion}");
    }

    [Fact]
    public void TodosIguales_UnaSolaParticion()
    {
        long[] datos = new long[50_000];
        Array.Fill(datos, 7);
        QuickSort3Vias<long> quick = new QuickSort3Vias<long>();

        quick.Ordenar(datos, datos.Length, PorValor);

        Assert.Equal(1, quick.ProfundidadMaximaUltimaEjecucion);
    }

    [Fact]
    public void OrdenaSoloLaCantidadIndicada()
    {
        long[] datos = { 5, 3, 1, 9, 0 };

        new QuickSort3Vias<long>().Ordenar(datos, 3, PorValor);

        Assert.Equal(new long[] { 1, 3, 5, 9, 0 }, datos);
        Assert.Throws<ArgumentOutOfRangeException>(() => new QuickSort3Vias<long>().Ordenar(datos, 6, PorValor));
    }

    [Theory]
    [InlineData(CriterioOrden.Precio)]
    [InlineData(CriterioOrden.Peso)]
    [InlineData(CriterioOrden.CodigoPostal)]
    [InlineData(CriterioOrden.Urgencia)]
    public void TodosLosCriterios_CoincidenConMergeSort(CriterioOrden criterio)
    {
        ResumenPedido[] quick = GeneradorDatos.GenerarResumenes(5_000, 7);
        ResumenPedido[] merge = (ResumenPedido[])quick.Clone();
        IComparador<ResumenPedido> comparador = FabricaComparadores.Crear(criterio);

        new QuickSort3Vias<ResumenPedido>().Ordenar(quick, quick.Length, comparador);
        new MergeSort<ResumenPedido>().Ordenar(merge, merge.Length, comparador);

        for (int i = 0; i < quick.Length; i++)
        {
            Assert.Equal(0, comparador.Comparar(quick[i], merge[i]));
        }
    }
}
