// Ruta: src/Electro.Core/Contratos/IColaPrioridad.cs · Responsable: A
using System.Collections.Generic;

namespace Electro.Core.Contratos;

/// <summary>
/// Cola de prioridad. El tope es el elemento mínimo según el comparador de la implementación.
/// La enumeración recorre el orden interno (no el orden de prioridad).
/// </summary>
public interface IColaPrioridad<T> : IEnumerable<T>
{
    int Cantidad { get; }

    bool EstaVacia { get; }

    /// <summary>O(log n).</summary>
    void Insertar(T elemento);

    /// <summary>Extrae el tope en O(log n). Lanza EstructuraVaciaException si está vacía.</summary>
    T Extraer();

    /// <summary>Consulta el tope en O(1). Lanza EstructuraVaciaException si está vacía.</summary>
    T VerTope();

    /// <summary>Elimina un elemento concreto en O(log n). Devuelve false si no estaba.</summary>
    bool Eliminar(T elemento);

    /// <summary>Restaura la propiedad de montículo tras cambiar la prioridad de un elemento, en O(log n).</summary>
    void Reubicar(T elemento);

    /// <summary>O(1).</summary>
    bool Contiene(T elemento);

    void Limpiar();
}
