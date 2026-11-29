// Ruta: src/Electro.Core/Contratos/IBufferPedidos.cs · Responsable: A
using System.Collections.Generic;

namespace Electro.Core.Contratos;

/// <summary>
/// Buffer FIFO de recepción de pedidos. Dos implementaciones: cola circular sobre arreglo
/// estático (capacidad fija) y lista enlazada dinámica (sin límite). La enumeración va del
/// frente al final.
/// </summary>
public interface IBufferPedidos<T> : IEnumerable<T>
{
    string Nombre { get; }

    int Cantidad { get; }

    /// <summary>Capacidad máxima; -1 si es ilimitada.</summary>
    int Capacidad { get; }

    bool EstaVacio { get; }

    bool EstaLleno { get; }

    /// <summary>Agrega al final en O(1). Devuelve false si el buffer está lleno (no sobrescribe).</summary>
    bool Encolar(T elemento);

    /// <summary>Extrae el frente en O(1). Lanza EstructuraVaciaException si está vacío.</summary>
    T Desencolar();

    /// <summary>Consulta el frente en O(1). Lanza EstructuraVaciaException si está vacío.</summary>
    T VerFrente();

    /// <summary>Estimación analítica, en bytes, de la memoria estructural (sin contar los elementos apuntados).</summary>
    long BytesEstimados();

    void Limpiar();
}
