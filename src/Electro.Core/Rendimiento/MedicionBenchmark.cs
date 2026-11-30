// Ruta: src/Electro.Core/Rendimiento/MedicionBenchmark.cs · Responsable: A
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Rendimiento;

/// <summary>Resultado de medir un algoritmo en un escenario y tamaño: promedio y desviación de N corridas.</summary>
public class MedicionBenchmark
{
    public MedicionBenchmark(string algoritmo, string escenario, int n, int corridas, double promedioMs, double desviacionMs)
    {
        Algoritmo = Validar.TextoNoVacio(algoritmo, "algoritmo");
        Escenario = Validar.TextoNoVacio(escenario, "escenario");
        N = Validar.Positivo(n, "n");
        Corridas = Validar.Positivo(corridas, "corridas");
        PromedioMs = promedioMs;
        DesviacionMs = desviacionMs;
    }

    public string Algoritmo { get; }

    public string Escenario { get; }

    public int N { get; }

    public int Corridas { get; }

    public double PromedioMs { get; }

    public double DesviacionMs { get; }

    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "{0} · {1} · n={2:N0} · {3:F3} ± {4:F3} ms", Algoritmo, Escenario, N, PromedioMs, DesviacionMs);
}

/// <summary>Medición de búsqueda que además registra la altura del árbol y las comparaciones promedio.</summary>
public sealed class MedicionBusquedaAbb : MedicionBenchmark
{
    public MedicionBusquedaAbb(string algoritmo, string escenario, int n, int corridas, double promedioMs, double desviacionMs,
        int alturaArbol, int alturaTeorica, double comparacionesPromedio)
        : base(algoritmo, escenario, n, corridas, promedioMs, desviacionMs)
    {
        AlturaArbol = alturaArbol;
        AlturaTeorica = alturaTeorica;
        ComparacionesPromedio = comparacionesPromedio;
    }

    /// <summary>0 para la búsqueda secuencial.</summary>
    public int AlturaArbol { get; }

    /// <summary>⌈log₂(n + 1)⌉.</summary>
    public int AlturaTeorica { get; }

    public double ComparacionesPromedio { get; }
}
