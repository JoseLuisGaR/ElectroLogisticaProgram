// Ruta: tests/Electro.Tests/Fase5/GrafoLogisticoTests.cs · Responsable: A
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Xunit;

namespace Electro.Tests.Fase5;

public class GrafoLogisticoTests
{
    [Fact]
    public void Crear_AsignaIndicesDensosYListaDeAdyacencia()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        Assert.Equal(6, grafo.CantidadNodos);
        Assert.Equal(7, grafo.CantidadAristas);
        Assert.Equal(0, grafo.IndiceDe(1));
        Assert.Equal(5, grafo.IndiceDe(6));
        Assert.Equal(-1, grafo.IndiceDe(99));
        Assert.Equal(2, grafo.NodoEn(0).GradoSalida);
        Assert.Equal("D", grafo.BuscarTramo(104)!.Destino.Codigo);
        Assert.Null(grafo.BuscarTramo(999));
    }

    [Fact]
    public void Aristas_SeEnumeranEnOrdenDeTramo()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        List<long> ids = new List<long>();
        foreach (AristaVial arista in grafo.Aristas())
        {
            ids.Add(arista.IdTramo);
        }

        Assert.Equal(new long[] { 101, 102, 103, 104, 105, 106, 107 }, ids.ToArray());
    }

    [Fact]
    public void CerrarAbrirYCambiarCosto()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        grafo.CerrarTramo(104);
        Assert.False(grafo.BuscarTramo(104)!.Habilitada);
        Assert.Throws<DatosInvalidosException>(() => grafo.CerrarTramo(104));
        grafo.AbrirTramo(104);
        Assert.True(grafo.BuscarTramo(104)!.Habilitada);
        grafo.CambiarCosto(104, 9.5);
        Assert.Equal(9.5, grafo.BuscarTramo(104)!.Costo);
        Assert.Throws<DatosInvalidosException>(() => grafo.CambiarCosto(104, 0));
        Assert.Throws<EntidadNoEncontradaException>(() => grafo.CerrarTramo(999));
    }

    [Fact]
    public void Duplicados_YNodosInexistentes_Lanzan()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        Assert.Throws<DatosInvalidosException>(() => grafo.AgregarNodo(new NodoDistribucion(1, "X", "X", TipoNodo.Domicilio, "25700")));
        Assert.Throws<DatosInvalidosException>(() => grafo.AgregarArista(101, 1, 3, 1, 1, true));
        Assert.Throws<EntidadNoEncontradaException>(() => grafo.AgregarArista(200, 1, 99, 1, 1, true));
        NodoDistribucion ajeno = grafo.NodoEn(0);
        Assert.Throws<DatosInvalidosException>(() => new GrafoLogistico().AgregarNodo(ajeno));
    }

    [Fact]
    public void IndexarIds_ConMilNodos_MantieneLasBusquedas()
    {
        GrafoLogistico grafo = new GrafoLogistico();
        for (int i = 1; i <= 1_000; i++)
        {
            grafo.AgregarNodo(new NodoDistribucion(i, "N" + i, "Nodo " + i, TipoNodo.Domicilio, "25700"));
        }
        grafo.IndexarIds();

        Assert.Equal(499, grafo.IndiceDe(500));
        Assert.Equal(999, grafo.IndiceDe(1_000));
    }
}
