// Ruta: tests/Electro.Tests/Fase3/PilaArregloTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Xunit;

namespace Electro.Tests.Fase3;

public class PilaArregloTests
{
    [Fact]
    public void ApilarDesapilar_RespetaLifoYCrece()
    {
        PilaArreglo<int> pila = new PilaArreglo<int>(2);
        for (int i = 1; i <= 100; i++)
        {
            pila.Apilar(i);
        }

        Assert.Equal(100, pila.Cantidad);
        Assert.Equal(100, pila.VerTope());
        for (int i = 100; i >= 1; i--)
        {
            Assert.Equal(i, pila.Desapilar());
        }
        Assert.True(pila.EstaVacia);
    }

    [Fact]
    public void PilaVacia_DesapilarYVerTopeLanzan()
    {
        PilaArreglo<string> pila = new PilaArreglo<string>();

        Assert.Throws<EstructuraVaciaException>(() => pila.Desapilar());
        Assert.Throws<EstructuraVaciaException>(() => pila.VerTope());
    }

    [Fact]
    public void Enumerar_VaDelTopeAlFondo()
    {
        PilaArreglo<string> pila = new PilaArreglo<string>();
        pila.Apilar("fondo");
        pila.Apilar("medio");
        pila.Apilar("tope");

        Assert.Equal(new[] { "tope", "medio", "fondo" }, new List<string>(pila).ToArray());
    }

    [Fact]
    public void Desapilar_PoneEnNullElHueco()
    {
        PilaArreglo<object> pila = new PilaArreglo<object>();
        WeakReference referencia = ApilarYDesapilar(pila);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
        Assert.Equal(1, pila.Cantidad);
    }

    [Fact]
    public void Limpiar_VaciaYPermiteReutilizar()
    {
        PilaArreglo<int> pila = new PilaArreglo<int>();
        pila.Apilar(1);
        pila.Apilar(2);
        pila.Limpiar();
        pila.Apilar(3);

        Assert.Equal(1, pila.Cantidad);
        Assert.Equal(3, pila.VerTope());
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ApilarYDesapilar(PilaArreglo<object> pila)
    {
        object efimero = new object();
        pila.Apilar("base");
        pila.Apilar(efimero);
        pila.Desapilar();
        return new WeakReference(efimero);
    }
}
