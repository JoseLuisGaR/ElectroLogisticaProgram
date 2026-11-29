// Ruta: tests/Electro.Tests/Fase2/ArregloDinamicoTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Xunit;

namespace Electro.Tests.Fase2;

public class ArregloDinamicoTests
{
    [Fact]
    public void Agregar_MasAllaDeLaCapacidad_DuplicaYConservaElOrden()
    {
        ArregloDinamico<int> arreglo = new ArregloDinamico<int>(2);
        for (int i = 0; i < 9; i++)
        {
            arreglo.Agregar(i * 10);
        }

        Assert.Equal(9, arreglo.Cantidad);
        Assert.Equal(16, arreglo.Capacidad);
        for (int i = 0; i < 9; i++)
        {
            Assert.Equal(i * 10, arreglo[i]);
        }
    }

    [Fact]
    public void Indexador_FueraDeRango_Lanza()
    {
        ArregloDinamico<string> arreglo = new ArregloDinamico<string>();
        arreglo.Agregar("a");

        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => arreglo[-1]);
    }

    [Fact]
    public void InsertarYEliminarEn_CorrenLosElementos()
    {
        ArregloDinamico<string> arreglo = new ArregloDinamico<string>(2);
        arreglo.Agregar("a");
        arreglo.Agregar("c");
        arreglo.InsertarEn(1, "b");
        arreglo.InsertarEn(0, "inicio");

        Assert.Equal(new[] { "inicio", "a", "b", "c" }, arreglo.ACopia());

        string eliminado = arreglo.EliminarEn(0);

        Assert.Equal("inicio", eliminado);
        Assert.Equal(new[] { "a", "b", "c" }, arreglo.ACopia());
    }

    [Fact]
    public void Enumerar_ModificandoDuranteElRecorrido_Lanza()
    {
        ArregloDinamico<int> arreglo = ArregloDinamico<int>.Desde(new[] { 1, 2, 3 }, 3);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int valor in arreglo)
            {
                arreglo.Agregar(valor);
            }
        });
    }

    [Fact]
    public void Desde_CopiaSoloLaCantidadIndicada()
    {
        ArregloDinamico<int> arreglo = ArregloDinamico<int>.Desde(new[] { 5, 6, 7, 8 }, 2);

        Assert.Equal(new[] { 5, 6 }, arreglo.ACopia());
    }

    [Fact]
    public void CapacidadInicialNoPositiva_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() => new ArregloDinamico<int>(0));
    }

    [Fact]
    public void EliminarEn_LiberaLaReferencia()
    {
        ArregloDinamico<object> arreglo = new ArregloDinamico<object>();
        WeakReference referencia = AgregarYEliminar(arreglo);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
        Assert.Equal(1, arreglo.Cantidad);
    }

    [Fact]
    public void Limpiar_DejaVacioYReutilizable()
    {
        ArregloDinamico<int> arreglo = ArregloDinamico<int>.Desde(new[] { 1, 2, 3 }, 3);
        arreglo.Limpiar();
        arreglo.Agregar(9);

        Assert.Equal(new List<int> { 9 }, new List<int>(arreglo));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AgregarYEliminar(ArregloDinamico<object> arreglo)
    {
        object efimero = new object();
        arreglo.Agregar("permanente");
        arreglo.Agregar(efimero);
        arreglo.EliminarEn(1);
        return new WeakReference(efimero);
    }
}
