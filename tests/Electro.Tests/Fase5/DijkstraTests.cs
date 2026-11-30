// Ruta: tests/Electro.Tests/Fase5/DijkstraTests.cs · Responsable: A
using System;
using System.IO;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Xunit;

namespace Electro.Tests.Fase5;

public class DijkstraTests
{
    [Fact]
    public void DistanciasYPredecesoresCorrectos()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, grafo.IndiceDe(1));

        Assert.Equal(new double[] { 0, 3, 1, 4, 7, double.PositiveInfinity }, r.Distancias);
        Assert.Equal(new[] { -1, 2, 0, 1, 3, -1 }, r.Predecesores);
        Assert.Equal(103, r.TramoPredecesor[1]);
        Assert.True(r.TramoEnArbol(104));
        Assert.False(r.TramoEnArbol(101));   // A→B directo (4) pierde contra A→C→B (3)
        Assert.Equal(5, r.Iteraciones);
    }

    [Fact]
    public void InsercionPerezosa_DescartaEntradasObsoletas()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, grafo.IndiceDe(1), registrarTraza: true);

        // B entra primero con 4 (por A) y luego mejora a 3 (por C): la entrada (B, 4) queda obsoleta.
        // D entra con 6 (por C) y mejora a 4 (por B): la entrada (D, 6) también queda obsoleta.
        Assert.Equal(2, r.EntradasObsoletas);
        Assert.NotNull(r.Traza);
        Assert.Equal(r.Iteraciones + r.EntradasObsoletas, r.Traza!.Cantidad);
        int obsoletas = 0;
        foreach (PasoTrazaDijkstra paso in r.Traza)
        {
            if (paso.Obsoleta)
            {
                obsoletas++;
                Assert.Equal("", paso.Relajaciones);
            }
        }
        Assert.Equal(2, obsoletas);
        Assert.Equal("A", r.Traza[0].CodigoNodo);
        Assert.Contains("C: ∞→1", r.Traza[0].Relajaciones, StringComparison.Ordinal);
    }

    [Fact]
    public void TramoCerrado_SeIgnora()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        grafo.CerrarTramo(103);

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, 0);

        Assert.Equal(4, r.Distancias[1]);    // B ahora solo por el tramo directo
        Assert.Equal(5, r.Distancias[3]);    // D = min(4 + 1, 1 + 5)
    }

    [Fact]
    public void GrafoNoConexo_DestinoInalcanzableExplicito()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, 0);
        ResultadoCamino camino = r.CaminoA(grafo.IndiceDe(6));

        Assert.False(r.EsAlcanzable(5));
        Assert.False(camino.Alcanzable);
        Assert.Empty(camino.Nodos);
        Assert.True(double.IsPositiveInfinity(camino.CostoTotal));
        Assert.False(string.IsNullOrEmpty(camino.Motivo));
        Assert.True(double.IsPositiveInfinity(r.DistanciaKmA(5, grafo)));
    }

    [Fact]
    public void OrigenFueraDeRango_Lanza()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        Assert.Throws<ArgumentOutOfRangeException>(() => Dijkstra.Ejecutar(grafo, 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => Dijkstra.Ejecutar(new GrafoLogistico(), 0));
    }

    [Fact]
    public void DistanciaKm_SumaLosTramosDelCamino()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, 0);

        Assert.Equal(1.0 + 2.0 + 1.0 + 3.0, r.DistanciaKmA(4, grafo), 9);
        Assert.Equal(0, r.DistanciaKmA(0, grafo));
    }

    [Fact]
    public void Exportador_GeneraTablaYCsv()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, 0, registrarTraza: true);
        string ruta = Path.Combine(Path.GetTempPath(), "electro_pruebas", $"traza_{Guid.NewGuid():N}.csv");
        try
        {
            string tabla = ExportadorTrazaDijkstra.ATablaMarkdown(grafo, r);
            ExportadorTrazaDijkstra.ACsv(grafo, r, ruta);
            string[] lineas = File.ReadAllLines(ruta);

            Assert.Contains("| Iteración | Nodo extraído |", tabla, StringComparison.Ordinal);
            Assert.Contains("obsoleta", tabla, StringComparison.Ordinal);
            Assert.Contains("| F | ∞ | — |", tabla, StringComparison.Ordinal);
            Assert.Equal(r.Traza!.Cantidad + 1, lineas.Length);
            Assert.StartsWith("iteracion,nodo_extraido,distancia,obsoleta,d_A", lineas[0], StringComparison.Ordinal);
            Assert.Contains("inf", lineas[1], StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void SinTraza_ElExportadorLanza()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        Assert.Throws<DatosInvalidosException>(() => ExportadorTrazaDijkstra.ATablaMarkdown(grafo, Dijkstra.Ejecutar(grafo, 0)));
    }

    [Fact]
    public void GrafoGrande_EnRejilla_DistanciaManhattan()
    {
        // Rejilla de 60 × 60 con tramos de costo 1 en ambos sentidos: d(0,0)→(i,j) = i + j.
        const int lado = 60;
        GrafoLogistico grafo = new GrafoLogistico(lado * lado);
        for (int i = 0; i < lado * lado; i++)
        {
            grafo.AgregarNodo(new NodoDistribucion(i + 1, "N" + i, "Nodo " + i, TipoNodo.Domicilio, "25700"));
        }
        long tramo = 1;
        for (int f = 0; f < lado; f++)
        {
            for (int c = 0; c < lado; c++)
            {
                long id = f * lado + c + 1;
                if (c + 1 < lado)
                {
                    grafo.AgregarArista(tramo++, id, id + 1, 1, 1, true);
                    grafo.AgregarArista(tramo++, id + 1, id, 1, 1, true);
                }
                if (f + 1 < lado)
                {
                    grafo.AgregarArista(tramo++, id, id + lado, 1, 1, true);
                    grafo.AgregarArista(tramo++, id + lado, id, 1, 1, true);
                }
            }
        }
        grafo.IndexarIds();

        ResultadoDijkstra r = Dijkstra.Ejecutar(grafo, 0);

        Assert.Equal(2 * (lado - 1), r.Distancias[lado * lado - 1]);
        Assert.Equal(2 * lado - 1, r.CaminoA(lado * lado - 1).Longitud);
    }
}
