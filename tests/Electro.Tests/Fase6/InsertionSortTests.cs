// Ruta: tests/Electro.Tests/Fase6/InsertionSortTests.cs · Responsable: A
using System;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Rendimiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class InsertionSortTests
{
    [Fact]
    public void OrdenaHastaElLimite()
    {
        Random azar = new Random(5);
        long[] datos = new long[InsertionSort<long>.LimiteElementos];
        for (int i = 0; i < datos.Length; i++)
        {
            datos[i] = azar.Next(0, 100);
        }
        long[] esperado = (long[])datos.Clone();
        Array.Sort(esperado);

        new InsertionSort<long>().Ordenar(datos, datos.Length, new ComparadorEntero64());

        Assert.Equal(esperado, datos);
    }

    [Fact]
    public void MasDeDiezMil_Lanza()
    {
        long[] datos = new long[10_001];

        Assert.Throws<ArgumentOutOfRangeException>(() => new InsertionSort<long>().Ordenar(datos, datos.Length, new ComparadorEntero64()));
    }
}
