// Ruta: tests/Electro.Tests/Fase6/MergeSortTests.cs · Responsable: C
using System;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class MergeSortTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(31)]
    [InlineData(10_000)]
    public void OrdenaAleatorios_IgualQueArraySort(int n)
    {
        Random azar = new Random(n + 3);
        long[] datos = new long[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = azar.Next();
        }
        long[] esperado = (long[])datos.Clone();
        Array.Sort(esperado);

        new MergeSort<long>().Ordenar(datos, n, new ComparadorEntero64());

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void EsEstable_ConservaElOrdenDeLosIguales()
    {
        ResumenPedido[] pedidos = GeneradorDatos.GenerarResumenes(20_000, 11);   // ids 1..n en orden original
        IComparador<ResumenPedido> porUrgencia = FabricaComparadores.Crear(CriterioOrden.Urgencia);

        new MergeSort<ResumenPedido>().Ordenar(pedidos, pedidos.Length, porUrgencia);

        for (int i = 1; i < pedidos.Length; i++)
        {
            int c = porUrgencia.Comparar(pedidos[i - 1], pedidos[i]);
            Assert.True(c < 0 || (c == 0 && pedidos[i - 1].IdPedido < pedidos[i].IdPedido));
        }
    }

    [Fact]
    public void CienMilOrdenadosEInvertidos()
    {
        long[] ordenados = new long[100_000];
        long[] invertidos = new long[100_000];
        for (int i = 0; i < ordenados.Length; i++)
        {
            ordenados[i] = i;
            invertidos[i] = ordenados.Length - i;
        }

        new MergeSort<long>().Ordenar(ordenados, ordenados.Length, new ComparadorEntero64());
        new MergeSort<long>().Ordenar(invertidos, invertidos.Length, new ComparadorEntero64());

        for (int i = 1; i < ordenados.Length; i++)
        {
            Assert.True(ordenados[i - 1] <= ordenados[i]);
            Assert.True(invertidos[i - 1] <= invertidos[i]);
        }
    }

    [Fact]
    public void CantidadFueraDeRango_Lanza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MergeSort<long>().Ordenar(new long[2], 3, new ComparadorEntero64()));
    }
}
