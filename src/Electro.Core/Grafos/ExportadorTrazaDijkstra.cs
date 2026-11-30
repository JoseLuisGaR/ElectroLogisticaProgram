// Ruta: src/Electro.Core/Grafos/ExportadorTrazaDijkstra.cs · Responsable: A
using System.Globalization;
using System.IO;
using System.Text;
using Electro.Core.Comun;

namespace Electro.Core.Grafos;

/// <summary>Exporta la traza de Dijkstra como tabla Markdown (para el reporte) y como CSV (una fila por extracción).</summary>
public static class ExportadorTrazaDijkstra
{
    public static string ATablaMarkdown(GrafoLogistico grafo, ResultadoDijkstra resultado)
    {
        Validar.NoNulo(grafo, "grafo");
        Validar.NoNulo(resultado, "resultado");
        if (resultado.Traza == null)
        {
            throw new DatosInvalidosException("resultado", "Dijkstra se ejecutó sin registrar la traza.");
        }
        StringBuilder md = new StringBuilder();
        md.AppendLine($"Origen: {grafo.NodoEn(resultado.Origen).Codigo}");
        md.AppendLine();
        md.AppendLine("| Iteración | Nodo extraído | Distancia | Estado | Relajaciones (nodo: anterior → nueva) |");
        md.AppendLine("|---:|---|---:|---|---|");
        foreach (PasoTrazaDijkstra paso in resultado.Traza)
        {
            md.Append("| ").Append(paso.Iteracion.ToString(CultureInfo.InvariantCulture)).Append(" | ").Append(paso.CodigoNodo)
              .Append(" | ").Append(Dijkstra.Formato(paso.DistanciaExtraida)).Append(" | ")
              .Append(paso.Obsoleta ? "obsoleta (descartada)" : "definitivo").Append(" | ")
              .Append(paso.Relajaciones.Length == 0 ? "—" : paso.Relajaciones).AppendLine(" |");
        }
        md.AppendLine();
        md.AppendLine("| Nodo | Distancia final | Predecesor |");
        md.AppendLine("|---|---:|---|");
        for (int i = 0; i < grafo.CantidadNodos; i++)
        {
            int predecesor = resultado.Predecesores[i];
            md.Append("| ").Append(grafo.NodoEn(i).Codigo).Append(" | ").Append(Dijkstra.Formato(resultado.Distancias[i])).Append(" | ")
              .Append(predecesor < 0 ? "—" : grafo.NodoEn(predecesor).Codigo).AppendLine(" |");
        }
        return md.ToString();
    }

    public static void ACsv(GrafoLogistico grafo, ResultadoDijkstra resultado, string rutaArchivo)
    {
        Validar.NoNulo(grafo, "grafo");
        Validar.NoNulo(resultado, "resultado");
        if (resultado.Traza == null)
        {
            throw new DatosInvalidosException("resultado", "Dijkstra se ejecutó sin registrar la traza.");
        }
        StringBuilder csv = new StringBuilder("iteracion,nodo_extraido,distancia,obsoleta");
        for (int i = 0; i < grafo.CantidadNodos; i++)
        {
            csv.Append(",d_").Append(grafo.NodoEn(i).Codigo);
        }
        for (int i = 0; i < grafo.CantidadNodos; i++)
        {
            csv.Append(",p_").Append(grafo.NodoEn(i).Codigo);
        }
        csv.Append('\n');
        foreach (PasoTrazaDijkstra paso in resultado.Traza)
        {
            csv.Append(paso.Iteracion.ToString(CultureInfo.InvariantCulture)).Append(',').Append(paso.CodigoNodo).Append(',')
               .Append(Valor(paso.DistanciaExtraida)).Append(',').Append(paso.Obsoleta ? "1" : "0");
            for (int i = 0; i < paso.Distancias.Length; i++)
            {
                csv.Append(',').Append(Valor(paso.Distancias[i]));
            }
            for (int i = 0; i < paso.Predecesores.Length; i++)
            {
                csv.Append(',').Append(paso.Predecesores[i] < 0 ? "" : grafo.NodoEn(paso.Predecesores[i]).Codigo);
            }
            csv.Append('\n');
        }
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaArchivo, "rutaArchivo"));
        string? carpeta = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }
        File.WriteAllText(ruta, csv.ToString(), new UTF8Encoding(false));
    }

    private static string Valor(double valor) =>
        double.IsPositiveInfinity(valor) ? "inf" : valor.ToString("0.######", CultureInfo.InvariantCulture);
}
