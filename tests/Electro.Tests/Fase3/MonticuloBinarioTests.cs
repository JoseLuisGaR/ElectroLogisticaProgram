// Ruta: tests/Electro.Tests/Fase3/MonticuloBinarioTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Estructuras.Monticulo;
using Xunit;

namespace Electro.Tests.Fase3;

public class MonticuloBinarioTests
{
    private sealed class Elemento : IPosicionMonticulo
    {
        public Elemento(int valor)
        {
            Valor = valor;
        }

        public int Valor { get; set; }

        public int PosicionMonticulo { get; set; } = -1;
    }

    private sealed class PorValor : IComparador<Elemento>
    {
        public int Comparar(Elemento x, Elemento y) => x.Valor.CompareTo(y.Valor);
    }

    private static MonticuloBinario<Elemento> Nuevo(int capacidad = 4) => new MonticuloBinario<Elemento>(new PorValor(), capacidad);

    [Fact]
    public void Extraer_DevuelveEnOrdenAscendente()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Random azar = new Random(2026);
        List<int> esperados = new List<int>();
        for (int i = 0; i < 1_000; i++)
        {
            int valor = azar.Next(0, 500);   // con repetidos
            esperados.Add(valor);
            monticulo.Insertar(new Elemento(valor));
        }
        esperados.Sort();

        Assert.True(monticulo.EsValido());
        foreach (int esperado in esperados)
        {
            Assert.Equal(esperado, monticulo.Extraer().Valor);
        }
        Assert.True(monticulo.EstaVacia);
    }

    [Fact]
    public void Extraer_DejaPosicionEnMenosUno()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Elemento unico = new Elemento(7);
        monticulo.Insertar(unico);

        Assert.Same(unico, monticulo.Extraer());
        Assert.Equal(-1, unico.PosicionMonticulo);
        Assert.False(monticulo.Contiene(unico));
    }

    [Fact]
    public void Eliminar_ElementoArbitrario_MantieneLaPropiedad()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Elemento[] elementos = new Elemento[200];
        for (int i = 0; i < elementos.Length; i++)
        {
            elementos[i] = new Elemento((i * 37) % 200);
            monticulo.Insertar(elementos[i]);
        }

        List<int> restantes = new List<int>();
        for (int i = 0; i < elementos.Length; i++)
        {
            if (i % 3 == 0)
            {
                Assert.True(monticulo.Eliminar(elementos[i]));
                Assert.Equal(-1, elementos[i].PosicionMonticulo);
                Assert.True(monticulo.EsValido());
            }
            else
            {
                restantes.Add(elementos[i].Valor);
            }
        }
        restantes.Sort();

        Assert.Equal(restantes.Count, monticulo.Cantidad);
        foreach (int esperado in restantes)
        {
            Assert.Equal(esperado, monticulo.Extraer().Valor);
        }
    }

    [Fact]
    public void Eliminar_ElementoAusente_DevuelveFalse()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        monticulo.Insertar(new Elemento(1));

        Assert.False(monticulo.Eliminar(new Elemento(1)));
        Assert.Equal(1, monticulo.Cantidad);
    }

    [Fact]
    public void Reubicar_TrasCambiarPrioridad_SubeOBaja()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Elemento a = new Elemento(10);
        Elemento b = new Elemento(20);
        Elemento c = new Elemento(30);
        monticulo.Insertar(a);
        monticulo.Insertar(b);
        monticulo.Insertar(c);

        c.Valor = 1;
        monticulo.Reubicar(c);
        Assert.Same(c, monticulo.VerTope());

        c.Valor = 99;
        monticulo.Reubicar(c);
        Assert.True(monticulo.EsValido());
        Assert.Same(a, monticulo.Extraer());
        Assert.Same(b, monticulo.Extraer());
        Assert.Same(c, monticulo.Extraer());
    }

    [Fact]
    public void Insertar_ElementoRepetido_Lanza()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Elemento e = new Elemento(5);
        monticulo.Insertar(e);

        Assert.Throws<DatosInvalidosException>(() => monticulo.Insertar(e));
    }

    [Fact]
    public void Vacio_ExtraerYVerTopeLanzan()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();

        Assert.Throws<EstructuraVaciaException>(() => monticulo.Extraer());
        Assert.Throws<EstructuraVaciaException>(() => monticulo.VerTope());
    }

    [Fact]
    public void Limpiar_ReiniciaPosiciones()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        Elemento e = new Elemento(1);
        monticulo.Insertar(e);
        monticulo.Insertar(new Elemento(2));

        monticulo.Limpiar();

        Assert.True(monticulo.EstaVacia);
        Assert.Equal(-1, e.PosicionMonticulo);
        Assert.True(monticulo.EsValido());
    }

    [Fact]
    public void CienMilElementos_SinErrorYOrdenados()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo(16);
        for (int i = 100_000; i > 0; i--)
        {
            monticulo.Insertar(new Elemento(i % 5));   // urgencias muy repetidas
        }
        int anterior = int.MinValue;
        while (!monticulo.EstaVacia)
        {
            int actual = monticulo.Extraer().Valor;
            Assert.True(actual >= anterior);
            anterior = actual;
        }
    }

    [Fact]
    public void Extraer_NoRetieneElElemento()
    {
        MonticuloBinario<Elemento> monticulo = Nuevo();
        WeakReference referencia = InsertarYExtraer(monticulo);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference InsertarYExtraer(MonticuloBinario<Elemento> monticulo)
    {
        Elemento efimero = new Elemento(0);
        monticulo.Insertar(efimero);
        monticulo.Insertar(new Elemento(5));
        monticulo.Extraer();
        return new WeakReference(efimero);
    }
}
