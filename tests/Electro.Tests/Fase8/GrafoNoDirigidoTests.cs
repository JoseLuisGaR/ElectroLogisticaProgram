// Ruta: tests/Electro.Tests/Fase8/GrafoNoDirigidoTests.cs · Responsable: A
using System;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase8;

/// <summary>Vista no dirigida y ponderada (km) de la red y su árbol de expansión mínima (Kruskal).</summary>
public class GrafoNoDirigidoTests
{
    /// <summary>
    /// 1 —1— 2, 2 —2— 3, 1 —3— 3, 3 —4— 4 (solo 3 → 4), 2 —5— 4. Árbol mínimo: 1 + 2 + 4 = 7 km.
    /// </summary>
    private static GrafoLogistico GrafoDePrueba()
    {
        GrafoLogistico grafo = new GrafoLogistico();
        for (int id = 1; id <= 4; id++)
        {
            grafo.AgregarNodo(new NodoDistribucion(id, $"N{id}", $"Nodo {id}", TipoNodo.Domicilio, "25700"));
        }
        long tramo = 1;
        void Doble(long a, long b, double km, double costoIda, double costoVuelta)
        {
            grafo.AgregarArista(tramo++, a, b, km, costoIda, true);
            grafo.AgregarArista(tramo++, b, a, km, costoVuelta, true);
        }
        Doble(1, 2, 1, 10, 12);
        Doble(2, 3, 2, 20, 20);
        Doble(1, 3, 3, 30, 30);
        grafo.AgregarArista(tramo++, 3, 4, 4, 40, true);
        Doble(2, 4, 5, 50, 50);
        grafo.IndexarIds();
        return grafo;
    }

    [Fact]
    public void Desde_FundeLosDosSentidosEnUnaSolaArista()
    {
        GrafoNoDirigido red = GrafoNoDirigido.Desde(GrafoDePrueba());

        Assert.Equal(4, red.CantidadNodos);
        Assert.Equal(5, red.CantidadAristas);                 // 9 tramos dirigidos → 5 aristas
        AristaNoDirigida unoDos = red.Entre(0, 1)!;
        Assert.Same(unoDos, red.Entre(1, 0));                 // simétrica: {A, B} = {B, A}
        Assert.True(unoDos.DobleSentido);
        Assert.Equal(10.0, unoDos.CostoIda);
        Assert.Equal(12.0, unoDos.CostoVuelta);
        Assert.Equal(10.0, unoDos.CostoMinimo);

        AristaNoDirigida tresCuatro = red.Entre(2, 3)!;
        Assert.False(tresCuatro.DobleSentido);
        Assert.Null(tresCuatro.CostoVuelta);
        Assert.Null(red.Entre(0, 3));                         // no hay calle 1 — 4
        Assert.Equal(2, red.Grado(0));
        Assert.Equal(15, red.PesoTotalKm);
        Assert.Equal(2.0 * 5 / (4 * 3), red.Densidad, 10);
    }

    [Fact]
    public void ArbolMinimo_KruskalEligeLasAristasMasLigerasSinCiclos()
    {
        ArbolExpansionMinima arbol = GrafoNoDirigido.Desde(GrafoDePrueba()).ArbolMinimo();

        Assert.True(arbol.EsArbol);
        Assert.Equal(3, arbol.Aristas.Length);                // V − 1
        Assert.Equal(7, arbol.PesoTotalKm);
        Assert.Equal(new[] { 1.0, 2.0, 4.0 }, new[] { arbol.Aristas[0].DistanciaKm, arbol.Aristas[1].DistanciaKm, arbol.Aristas[2].DistanciaKm });
    }

    [Fact]
    public void ArbolMinimo_IgnoraTramosCerradosYReportaElBosque()
    {
        GrafoLogistico grafo = GrafoDePrueba();
        grafo.CerrarTramo(1);
        grafo.CerrarTramo(2);                                 // calle 1 — 2 cerrada en ambos sentidos
        grafo.CerrarTramo(7);                                 // 3 → 4 (único sentido)
        grafo.CerrarTramo(8);
        grafo.CerrarTramo(9);                                 // calle 2 — 4: el nodo 4 queda aislado

        GrafoNoDirigido red = GrafoNoDirigido.Desde(grafo);
        ArbolExpansionMinima arbol = red.ArbolMinimo();

        Assert.False(red.Entre(0, 1)!.Abierta);
        Assert.Equal(double.PositiveInfinity, red.Entre(0, 1)!.CostoMinimo);
        Assert.False(arbol.EsArbol);
        Assert.Equal(2, arbol.Componentes);                   // {1, 2, 3} y {4}
        Assert.Equal(5, arbol.PesoTotalKm);                   // 2 + 3
        Assert.False(arbol.Contiene(red.Entre(0, 1)!));
    }

    [Fact]
    public void AristasDeRecorrido_TraduceUnCaminoANodosAristas()
    {
        GrafoNoDirigido red = GrafoNoDirigido.Desde(GrafoDePrueba());

        AristaNoDirigida[] usadas = red.AristasDeRecorrido(new[] { 0, 1, 1, 2, 3 }, 5);

        Assert.Equal(3, usadas.Length);                       // el paso repetido 1 → 1 se omite
        Assert.Same(red.Entre(2, 3), usadas[2]);
        Assert.Throws<ArgumentOutOfRangeException>(() => red.Entre(0, 9));
    }

    [Fact]
    public void RedDelDml_TieneVeintiunCallesYUnArbolConsistente()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        GrafoNoDirigido red = sistema.Rutas.RedNoDirigida();
        ArbolExpansionMinima arbol = red.ArbolMinimo();

        Assert.Equal(14, red.CantidadNodos);
        Assert.Equal(21, red.CantidadAristas);                // 42 tramos, todos con su sentido contrario
        foreach (AristaNoDirigida arista in red.Aristas())
        {
            Assert.True(arista.DobleSentido);
            Assert.True(arista.A.Indice < arista.B.Indice);
        }
        Assert.Equal(red.CantidadNodos - arbol.Componentes, arbol.Aristas.Length);
        Assert.True(arbol.PesoTotalKm <= red.PesoTotalKm);
    }
}
