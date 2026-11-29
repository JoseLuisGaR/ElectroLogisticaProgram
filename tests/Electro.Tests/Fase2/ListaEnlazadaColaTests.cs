// Ruta: tests/Electro.Tests/Fase2/ListaEnlazadaColaTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Xunit;

namespace Electro.Tests.Fase2;

public class ListaEnlazadaColaTests
{
    [Fact]
    public void Encolar_Desencolar_RespetaFifo()
    {
        ListaEnlazadaCola<string> cola = new ListaEnlazadaCola<string>();
        cola.Encolar("a");
        cola.Encolar("b");
        cola.Encolar("c");

        Assert.Equal("a", cola.Desencolar());
        Assert.Equal("b", cola.VerFrente());
        Assert.Equal(new[] { "b", "c" }, new List<string>(cola).ToArray());
    }

    [Fact]
    public void NuncaSeLlena()
    {
        ListaEnlazadaCola<int> cola = new ListaEnlazadaCola<int>();
        for (int i = 0; i < 10_000; i++)
        {
            Assert.True(cola.Encolar(i));
        }

        Assert.False(cola.EstaLleno);
        Assert.Equal(-1, cola.Capacidad);
        Assert.Equal(10_000, cola.Cantidad);
    }

    [Fact]
    public void Vaciar_YVolverAEncolar_ActualizaFinal()
    {
        ListaEnlazadaCola<int> cola = new ListaEnlazadaCola<int>();
        cola.Encolar(1);
        cola.Desencolar();
        cola.Encolar(2);
        cola.Encolar(3);

        Assert.Equal(new[] { 2, 3 }, new List<int>(cola).ToArray());
    }

    [Fact]
    public void Vacia_DesencolarYVerFrenteLanzan()
    {
        ListaEnlazadaCola<int> cola = new ListaEnlazadaCola<int>();

        Assert.Throws<EstructuraVaciaException>(() => cola.Desencolar());
        Assert.Throws<EstructuraVaciaException>(() => cola.VerFrente());
    }

    [Fact]
    public void BytesEstimados_CrecenLinealmente()
    {
        ListaEnlazadaCola<object> cola = new ListaEnlazadaCola<object>();
        long vacia = cola.BytesEstimados();
        cola.Encolar(new object());
        long uno = cola.BytesEstimados();
        for (int i = 0; i < 9; i++)
        {
            cola.Encolar(new object());
        }
        long diez = cola.BytesEstimados();

        long porNodo = uno - vacia;
        Assert.True(porNodo > 0);
        Assert.Equal(vacia + 10 * porNodo, diez);
    }

    [Fact]
    public void Limpiar_RompeEnlacesYPermiteReutilizar()
    {
        ListaEnlazadaCola<int> cola = new ListaEnlazadaCola<int>();
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Limpiar();

        Assert.True(cola.EstaVacio);
        cola.Encolar(5);
        Assert.Equal(5, cola.Desencolar());
    }

    [Fact]
    public void Desencolar_LiberaElElementoEntregado()
    {
        ListaEnlazadaCola<object> cola = new ListaEnlazadaCola<object>();
        WeakReference referencia = EncolarYDesencolar(cola);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
        Assert.Equal(1, cola.Cantidad);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference EncolarYDesencolar(ListaEnlazadaCola<object> cola)
    {
        object efimero = new object();
        cola.Encolar(efimero);
        cola.Encolar("otro");
        cola.Desencolar();
        return new WeakReference(efimero);
    }
}
