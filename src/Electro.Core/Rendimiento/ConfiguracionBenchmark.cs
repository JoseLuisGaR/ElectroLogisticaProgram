// Ruta: src/Electro.Core/Rendimiento/ConfiguracionBenchmark.cs · Responsable: A
namespace Electro.Core.Rendimiento;

/// <summary>Parámetros comunes a todos los benchmarks: tamaños, calentamiento, corridas y semilla fija.</summary>
public sealed class ConfiguracionBenchmark
{
    public int[] Tamanos { get; init; } = [10_000, 50_000, 100_000];

    public int CorridasCalentamiento { get; init; } = 1;

    public int CorridasMedidas { get; init; } = 5;

    public int Semilla { get; init; } = 2026;

    /// <summary>La configuración del reporte: 10,000, 50,000 y 100,000 elementos, 1 calentamiento y 5 corridas.</summary>
    public static ConfiguracionBenchmark PorDefecto() => new ConfiguracionBenchmark();

    /// <summary>Tamaños pequeños para pruebas unitarias y demostraciones rápidas (no para el reporte).</summary>
    public static ConfiguracionBenchmark Rapida() => new ConfiguracionBenchmark
    {
        Tamanos = [1_000, 2_000],
        CorridasCalentamiento = 1,
        CorridasMedidas = 2
    };
}
