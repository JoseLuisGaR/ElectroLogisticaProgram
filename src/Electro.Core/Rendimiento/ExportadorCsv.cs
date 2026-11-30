// Ruta: src/Electro.Core/Rendimiento/ExportadorCsv.cs · Responsable: A
using System;
using System.Globalization;
using System.IO;
using System.Text;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Exporta mediciones a CSV con CultureInfo.InvariantCulture (punto decimal, sin separador de
/// miles) para que scripts/graficas.py las lea en cualquier configuración regional. Agrega las
/// curvas teóricas escaladas al primer punto de cada serie (algoritmo + escenario).
/// </summary>
public static class ExportadorCsv
{
    private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

    public static void EscribirMediciones(string rutaArchivo, ArregloDinamico<MedicionBenchmark> mediciones)
    {
        Validar.NoNulo(mediciones, "mediciones");
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("algoritmo,escenario,n,corridas,promedio_ms,desviacion_ms,teorica_nlogn_ms,teorica_n2_ms,teorica_n_ms,teorica_logn_ms");
        for (int i = 0; i < mediciones.Cantidad; i++)
        {
            MedicionBenchmark m = mediciones[i];
            MedicionBenchmark primero = PrimeroDeSerie(mediciones, m);
            csv.Append(Campo(m.Algoritmo)).Append(',').Append(Campo(m.Escenario)).Append(',')
               .Append(m.N.ToString(Invariante)).Append(',').Append(m.Corridas.ToString(Invariante)).Append(',')
               .Append(Numero(m.PromedioMs)).Append(',').Append(Numero(m.DesviacionMs)).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.NLogN))).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.NCuadrada))).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.Lineal))).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.LogN))).AppendLine();
        }
        Escribir(rutaArchivo, csv);
    }

    public static void EscribirBusquedaAbb(string rutaArchivo, ArregloDinamico<MedicionBusquedaAbb> mediciones)
    {
        Validar.NoNulo(mediciones, "mediciones");
        ArregloDinamico<MedicionBenchmark> base_ = new ArregloDinamico<MedicionBenchmark>();
        foreach (MedicionBusquedaAbb m in mediciones)
        {
            base_.Agregar(m);
        }
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("algoritmo,escenario,n,corridas,promedio_ms,desviacion_ms,altura_arbol,altura_teorica,comparaciones_promedio,teorica_logn_ms,teorica_n_ms");
        for (int i = 0; i < mediciones.Cantidad; i++)
        {
            MedicionBusquedaAbb m = mediciones[i];
            MedicionBenchmark primero = PrimeroDeSerie(base_, m);
            csv.Append(Campo(m.Algoritmo)).Append(',').Append(Campo(m.Escenario)).Append(',')
               .Append(m.N.ToString(Invariante)).Append(',').Append(m.Corridas.ToString(Invariante)).Append(',')
               .Append(Numero(m.PromedioMs)).Append(',').Append(Numero(m.DesviacionMs)).Append(',')
               .Append(m.AlturaArbol.ToString(Invariante)).Append(',').Append(m.AlturaTeorica.ToString(Invariante)).Append(',')
               .Append(Numero(m.ComparacionesPromedio)).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.LogN))).Append(',')
               .Append(Numero(Escalada(primero, m.N, CurvaTeorica.Lineal))).AppendLine();
        }
        Escribir(rutaArchivo, csv);
    }

    /// <summary>Medición con el menor n de la misma serie (algoritmo + escenario).</summary>
    private static MedicionBenchmark PrimeroDeSerie(ArregloDinamico<MedicionBenchmark> mediciones, MedicionBenchmark referencia)
    {
        MedicionBenchmark primero = referencia;
        foreach (MedicionBenchmark m in mediciones)
        {
            if (m.Algoritmo == referencia.Algoritmo && m.Escenario == referencia.Escenario && m.N < primero.N)
            {
                primero = m;
            }
        }
        return primero;
    }

    private static double Escalada(MedicionBenchmark primero, int n, Func<int, double> curva) =>
        CurvaTeorica.Factor(primero.PromedioMs, curva(primero.N)) * curva(n);

    private static string Numero(double valor) => valor.ToString("0.######", Invariante);

    private static string Campo(string texto) =>
        texto.Contains(',', StringComparison.Ordinal) || texto.Contains('"', StringComparison.Ordinal)
            ? "\"" + texto.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : texto;

    private static void Escribir(string rutaArchivo, StringBuilder csv)
    {
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaArchivo, "rutaArchivo"));
        string? carpeta = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }
        File.WriteAllText(ruta, csv.ToString(), new UTF8Encoding(false));
    }
}
