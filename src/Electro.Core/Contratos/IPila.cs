// Ruta: src/Electro.Core/Contratos/IPila.cs · Responsable: A
using System.Collections.Generic;

namespace Electro.Core.Contratos;

/// <summary>Pila LIFO. La enumeración va del tope al fondo.</summary>
public interface IPila<T> : IEnumerable<T>
{
    int Cantidad { get; }

    bool EstaVacia { get; }

    /// <summary>O(1) amortizado.</summary>
    void Apilar(T elemento);

    /// <summary>O(1). Pone en default la casilla liberada. Lanza EstructuraVaciaException si está vacía.</summary>
    T Desapilar();

    /// <summary>O(1). Lanza EstructuraVaciaException si está vacía.</summary>
    T VerTope();

    void Limpiar();
}
