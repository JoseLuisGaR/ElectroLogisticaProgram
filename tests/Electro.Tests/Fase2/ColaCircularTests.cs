// Ruta: tests/Electro.Tests/Fase2/ColaCircularTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Xunit;

namespace Electro.Tests.Fase2;

public class ColaCircularTests
{
    [Fact]
    public void Encolar_Desencolar_RespetaFifo()
    {
        ColaCircular<int> cola = new ColaCircular<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Encolar(3);

        Assert.Equal(1, cola.Desencolar());
        Assert.Equal(2, cola.Desencolar());
        Assert.Equal(3, cola.Desencolar());
        Assert.True(cola.EstaVacio);
    }

    [Fact]
    public void Lleno_RechazaSinSobrescribirYCuenta()
    {
        ColaCircular<string> cola = new ColaCircular<string>(2);

        Assert.True(cola.Encolar("a"));
        Assert.True(cola.Encolar("b"));
        Assert.False(cola.Encolar("c"));
        Assert.False(cola.Encolar("d"));

        Assert.True(cola.EstaLleno);
        Assert.Equal(2, cola.Rechazados);
        Assert.Equal(new[] { "a", "b" }, new List<string>(cola).ToArray());
    }

    [Fact]
    public void DarLaVuelta_ConservaElOrden()
    {
        ColaCircular<int> cola = new ColaCircular<int>(3);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Encolar(3);
        cola.Desencolar();
        cola.Desencolar();
        cola.Encolar(4);
        cola.Encolar(5);

        Assert.Equal(new[] { 3, 4, 5 }, new List<int>(cola).ToArray());
        Assert.Equal(3, cola.VerFrente());
    }

    [Fact]
    public void Vacia_DesencolarYVerFrenteLanzan()
    {
        ColaCircular<int> cola = new ColaCircular<int>(1);

        Assert.Throws<EstructuraVaciaException>(() => cola.Desencolar());
        Assert.Throws<EstructuraVaciaException>(() => cola.VerFrente());
    }

    [Fact]
    public void CapacidadNoPositiva_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() => new ColaCircular<int>(0));
    }

    [Fact]
    public void BytesEstimados_NoDependenDeLosElementos()
    {
        ColaCircular<object> cola = new ColaCircular<object>(100);
        long vacia = cola.BytesEstimados();
        for (int i = 0; i < 100; i++)
        {
            cola.Encolar(new object());
        }

        Assert.Equal(vacia, cola.BytesEstimados());
        Assert.Equal(MedidorMemoria.EstimarBytesColaCircular(100), vacia);
    }

    [Fact]
    public void Limpiar_PermiteReutilizar()
    {
        ColaCircular<int> cola = new ColaCircular<int>(2);
        cola.Encolar(1);
        cola.Encolar(2);
        cola.Limpiar();
        cola.Encolar(7);

        Assert.Equal(1, cola.Cantidad);
        Assert.Equal(7, cola.Desencolar());
    }

    [Fact]
    public void Desencolar_LiberaLaCasilla()
    {
        ColaCircular<object> cola = new ColaCircular<object>(4);
        WeakReference referencia = EncolarYDesencolar(cola);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
    }

    [Fact]
    public void CompararBuffers_LlenoFavoreceCircular_CasiVacioFavoreceLista()
    {
        ComparacionBuffers lleno = MedidorMemoria.CompararBuffers(1_000, 1_000);
        ComparacionBuffers casiVacio = MedidorMemoria.CompararBuffers(1_000, 10);

        Assert.True(lleno.BytesMedidosEnlazada > lleno.BytesMedidosCircular);
        Assert.True(casiVacio.BytesMedidosCircular > casiVacio.BytesMedidosEnlazada);
        Assert.True(lleno.BytesMedidosCircular >= lleno.BytesEstimadosCircular * 0.9);
        Assert.True(lleno.BytesMedidosEnlazada >= lleno.BytesEstimadosEnlazada * 0.9);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference EncolarYDesencolar(ColaCircular<object> cola)
    {
        object efimero = new object();
        cola.Encolar(efimero);
        cola.Encolar("otro");
        cola.Desencolar();
        return new WeakReference(efimero);
    }
}
