// Ruta: src/Electro.Core/Datos/FiltroCatalogo.cs · Responsable: C
namespace Electro.Core.Datos;

/// <summary>Criterios opcionales de la consulta parametrizada del catálogo (null = sin filtro).</summary>
public sealed class FiltroCatalogo
{
    public decimal? PrecioMinimo { get; init; }

    public decimal? PrecioMaximo { get; init; }

    public string? Marca { get; init; }

    public string? Categoria { get; init; }

    /// <summary>Subcadena del nombre (LIKE %texto%).</summary>
    public string? TextoNombre { get; init; }

    public bool SoloActivos { get; init; } = true;

    public int Limite { get; init; } = 500;
}
