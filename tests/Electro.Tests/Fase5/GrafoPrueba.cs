// Ruta: tests/Electro.Tests/Fase5/GrafoPrueba.cs · Responsable: A
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;

namespace Electro.Tests.Fase5;

/// <summary>
/// Grafo pequeño de referencia para las pruebas de la Fase 5 (ids 1–6):
/// <code>
///   A(1) →4→ B(2) →1→ D(4)
///   A(1) →1→ C(3) →2→ B(2)
///   C(3) →5→ D(4) →3→ E(5)        F(6) aislado (sin entradas)
/// </code>
/// Camino mínimo A→D = A→C→B→D con costo 4; A→E = 7.
/// </summary>
internal static class GrafoPrueba
{
    internal static GrafoLogistico Crear()
    {
        GrafoLogistico grafo = new GrafoLogistico(2);
        grafo.AgregarNodo(new NodoDistribucion(1, "A", "Almacén A", TipoNodo.AlmacenCentral, "25700"));
        grafo.AgregarNodo(new NodoDistribucion(2, "B", "Acopio B", TipoNodo.CentroAcopio, "25710"));
        grafo.AgregarNodo(new NodoDistribucion(3, "C", "Acopio C", TipoNodo.CentroAcopio, "25720"));
        grafo.AgregarNodo(new NodoDistribucion(4, "D", "Domicilio D", TipoNodo.Domicilio, "25730"));
        grafo.AgregarNodo(new NodoDistribucion(5, "E", "Domicilio E", TipoNodo.Domicilio, "25740"));
        grafo.AgregarNodo(new NodoDistribucion(6, "F", "Domicilio F", TipoNodo.Domicilio, "25750"));
        grafo.AgregarArista(101, 1, 2, 4.0, 4, true);
        grafo.AgregarArista(102, 1, 3, 1.0, 1, true);
        grafo.AgregarArista(103, 3, 2, 2.0, 2, true);
        grafo.AgregarArista(104, 2, 4, 1.0, 1, true);
        grafo.AgregarArista(105, 3, 4, 5.0, 5, true);
        grafo.AgregarArista(106, 4, 5, 3.0, 3, true);
        grafo.AgregarArista(107, 6, 1, 2.0, 2, true);
        grafo.IndexarIds();
        return grafo;
    }
}
