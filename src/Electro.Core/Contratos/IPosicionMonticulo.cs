// Ruta: src/Electro.Core/Contratos/IPosicionMonticulo.cs · Responsable: A
namespace Electro.Core.Contratos;

/// <summary>
/// Elemento que guarda su propio índice dentro del arreglo del montículo.
/// Permite eliminar o reubicar un elemento concreto en O(log n) sin buscarlo en O(n).
/// El valor es -1 cuando el elemento no está en ningún montículo.
/// </summary>
public interface IPosicionMonticulo
{
    int PosicionMonticulo { get; set; }
}
