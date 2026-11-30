// Ruta: src/Electro.Consola/Escenarios/EscenarioTrazaDijkstra.cs · Responsable: A
using System.IO;
using System.Text;
using Electro.Core.Caminos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 5 · A: traza de Dijkstra sobre la red del DML (tabla Markdown y CSV en resultados/) y
/// reconstrucción recursiva de caminos, incluido un destino inalcanzable.
/// Uso: <c>--traza-dijkstra [código de nodo origen]</c> (por omisión ALM-NTE).
/// </summary>
public sealed class EscenarioTrazaDijkstra : IEscenarioConsola
{
    public string Clave => "dij";

    public string Titulo => "Traza de Dijkstra y reconstrucción de caminos";

    public int Orden => 50;

    public string? ArgumentoCli => "--traza-dijkstra";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        SistemaElectro sistema = SistemaElectro.Abrir(contexto.CrearCopiaDeTrabajo("escenario_dijkstra"));
        GrafoLogistico grafo = sistema.Memoria.Grafo;
        string codigoOrigen = contexto.ArgumentoPosicional(0) ?? "ALM-NTE";
        NodoDistribucion? origen = null;
        foreach (NodoDistribucion nodo in grafo.Nodos())
        {
            if (nodo.Codigo == codigoOrigen)
            {
                origen = nodo;
            }
        }
        if (origen == null)
        {
            o.WriteLine($"No existe el nodo {codigoOrigen}.");
            return 1;
        }

        ResultadoDijkstra r = sistema.Rutas.CalcularDesde(origen.Id, registrarTraza: true);
        string tabla = ExportadorTrazaDijkstra.ATablaMarkdown(grafo, r);
        o.WriteLine(tabla);
        string rutaMd = Path.Combine(contexto.CarpetaResultados, $"traza_dijkstra_{origen.Codigo}.md");
        string rutaCsv = Path.Combine(contexto.CarpetaResultados, $"traza_dijkstra_{origen.Codigo}.csv");
        File.WriteAllText(rutaMd, tabla, new UTF8Encoding(false));
        ExportadorTrazaDijkstra.ACsv(grafo, r, rutaCsv);
        o.WriteLine($"Iteraciones válidas: {r.Iteraciones} · entradas obsoletas: {r.EntradasObsoletas}");
        o.WriteLine($"Exportado: {rutaMd}");
        o.WriteLine($"Exportado: {rutaCsv}");

        o.WriteLine();
        o.WriteLine("Reconstrucción recursiva desde el arreglo de predecesores:");
        foreach (NodoDistribucion destino in grafo.Nodos())
        {
            if (destino.Tipo != TipoNodo.Domicilio)
            {
                continue;
            }
            ResultadoCamino camino = r.CaminoA(destino.Indice);
            if (!camino.Alcanzable)
            {
                o.WriteLine($"   {destino.Codigo,-7} INALCANZABLE · {camino.Motivo}");
                continue;
            }
            StringBuilder recorrido = new StringBuilder();
            foreach (int indice in camino.Nodos)
            {
                recorrido.Append(recorrido.Length == 0 ? "" : " → ").Append(grafo.NodoEn(indice).Codigo);
            }
            o.WriteLine($"   {destino.Codigo,-7} {camino.CostoTotal,5:0.##} min  {recorrido} (profundidad {camino.ProfundidadRecursion})");
        }
        return 0;
    }
}
