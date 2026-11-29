// Ruta: tests/Electro.Tests/Fase4/ArbolBinarioBusquedaTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Contratos;
using Electro.Core.Estructuras.Arboles;
using Xunit;

namespace Electro.Tests.Fase4;

public class ArbolBinarioBusquedaTests
{
    private static ArbolBinarioBusqueda<long, string> ArbolClasico()
    {
        //          50
        //       30     70
        //     20  40  60  80
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());
        foreach (long clave in new long[] { 50, 30, 70, 20, 40, 60, 80 })
        {
            Assert.True(arbol.Insertar(clave, "v" + clave));
        }
        return arbol;
    }

    private static long[] Claves(IEnumerable<ParClaveValor<long, string>> recorrido)
    {
        List<long> claves = new List<long>();
        foreach (ParClaveValor<long, string> par in recorrido)
        {
            claves.Add(par.Clave);
        }
        return claves.ToArray();
    }

    [Fact]
    public void Recorridos_InordenPreordenPostorden()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.Equal(new long[] { 20, 30, 40, 50, 60, 70, 80 }, Claves(arbol.Inorden()));
        Assert.Equal(new long[] { 50, 30, 20, 40, 70, 60, 80 }, Claves(arbol.Preorden()));
        Assert.Equal(new long[] { 20, 40, 30, 60, 80, 70, 50 }, Claves(arbol.Postorden()));
        Assert.Equal(3, arbol.Altura());
    }

    [Fact]
    public void InsertarDuplicado_DevuelveFalseYBuscarEncuentra()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.False(arbol.Insertar(40, "otro"));
        Assert.True(arbol.Buscar(40, out string? valor));
        Assert.Equal("v40", valor);
        Assert.False(arbol.Buscar(45, out _));
        Assert.Equal(7, arbol.Cantidad);
    }

    [Fact]
    public void EliminarHoja()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.True(arbol.Eliminar(20));

        Assert.Equal(new long[] { 30, 40, 50, 60, 70, 80 }, Claves(arbol.Inorden()));
        Assert.True(arbol.EsValido());
    }

    [Fact]
    public void EliminarNodoConUnHijo_ElHijoSube()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();
        arbol.Eliminar(20);

        Assert.True(arbol.Eliminar(30));   // ahora solo tiene el hijo 40

        Assert.Equal(new long[] { 50, 40, 70, 60, 80 }, Claves(arbol.Preorden()));
        Assert.True(arbol.EsValido());
    }

    [Fact]
    public void EliminarNodoConDosHijos_LaRaizSeReemplazaPorElSucesor()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.True(arbol.Eliminar(50));

        Assert.Equal(60, arbol.Raiz!.Clave);
        Assert.Equal("v60", arbol.Raiz.Valor);
        Assert.Equal(new long[] { 20, 30, 40, 60, 70, 80 }, Claves(arbol.Inorden()));
        Assert.Equal(new long[] { 60, 30, 20, 40, 70, 80 }, Claves(arbol.Preorden()));
        Assert.Equal(6, arbol.Cantidad);
        Assert.True(arbol.EsValido());
    }

    [Fact]
    public void EliminarDosHijos_SucesorEsElHijoDerechoDirecto()
    {
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());
        foreach (long clave in new long[] { 10, 5, 20, 25 })
        {
            arbol.Insertar(clave, "v");
        }

        Assert.True(arbol.Eliminar(10));

        Assert.Equal(new long[] { 20, 5, 25 }, Claves(arbol.Preorden()));
    }

    [Fact]
    public void EliminarInexistente_DevuelveFalse()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.False(arbol.Eliminar(99));
        Assert.Equal(7, arbol.Cantidad);
    }

    [Fact]
    public void ArbolVacio_YDeUnNodo()
    {
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());

        Assert.True(arbol.EstaVacio);
        Assert.Equal(0, arbol.Altura());
        Assert.Empty(Claves(arbol.Inorden()));
        Assert.Empty(Claves(arbol.Preorden()));
        Assert.Empty(Claves(arbol.Postorden()));
        Assert.False(arbol.Buscar(1, out _));
        Assert.False(arbol.Eliminar(1));

        arbol.Insertar(1, "uno");
        Assert.Equal(1, arbol.Altura());
        Assert.True(arbol.Eliminar(1));
        Assert.True(arbol.EstaVacio);
        Assert.Null(arbol.Raiz);
    }

    [Fact]
    public void Reemplazar_CambiaElValor()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        Assert.True(arbol.Reemplazar(60, "nuevo"));
        Assert.False(arbol.Reemplazar(61, "x"));
        arbol.Buscar(60, out string? valor);
        Assert.Equal("nuevo", valor);
    }

    [Fact]
    public void ComparacionesUltimaBusqueda_IgualALaProfundidad()
    {
        ArbolBinarioBusqueda<long, string> arbol = ArbolClasico();

        arbol.Contiene(50);
        Assert.Equal(1, arbol.ComparacionesUltimaBusqueda);
        arbol.Contiene(60);
        Assert.Equal(3, arbol.ComparacionesUltimaBusqueda);
        arbol.Contiene(65);
        Assert.Equal(3, arbol.ComparacionesUltimaBusqueda);
    }

    [Fact]
    public void InsercionesOrdenadas_ArbolDegenerado_SinDesbordarLaPila()
    {
        // 20,000 inserciones ascendentes forman una lista de altura 20,000: todo es iterativo.
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());
        for (long i = 1; i <= 20_000; i++)
        {
            arbol.Insertar(i, "");
        }

        Assert.Equal(20_000, arbol.Altura());
        Assert.Equal(20_000, Claves(arbol.Inorden()).Length);
        Assert.Equal(20_000, Claves(arbol.Postorden()).Length);
        Assert.True(arbol.Eliminar(1));
        Assert.True(arbol.Contiene(20_000));
    }

    [Fact]
    public void EliminarNodo_NoRetieneElValor()
    {
        ArbolBinarioBusqueda<long, object> arbol = new ArbolBinarioBusqueda<long, object>(new ComparadorEntero64());
        WeakReference referencia = InsertarYEliminar(arbol);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(referencia.IsAlive);
    }

    [Fact]
    public void ComparadorTextoOrdinal_OrdenaComoSqlite()
    {
        ComparadorTextoOrdinal comparador = new ComparadorTextoOrdinal();

        Assert.True(comparador.Comparar("CLI-BRI-001", "COC-CUL-001") < 0);
        Assert.True(comparador.Comparar("Z", "a") < 0);   // ordinal: mayúsculas antes que minúsculas
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference InsertarYEliminar(ArbolBinarioBusqueda<long, object> arbol)
    {
        object efimero = new object();
        arbol.Insertar(10, "raiz");
        arbol.Insertar(5, efimero);
        arbol.Insertar(15, "otro");
        arbol.Eliminar(5);
        return new WeakReference(efimero);
    }
}
