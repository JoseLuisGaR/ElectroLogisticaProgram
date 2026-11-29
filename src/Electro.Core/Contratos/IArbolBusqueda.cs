// Ruta: src/Electro.Core/Contratos/IArbolBusqueda.cs · Responsable: A
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Electro.Core.Contratos;

/// <summary>Árbol binario de búsqueda con claves únicas.</summary>
public interface IArbolBusqueda<TClave, TValor>
{
    int Cantidad { get; }

    bool EstaVacio { get; }

    /// <summary>Altura en niveles: árbol vacío = 0, un solo nodo = 1.</summary>
    int Altura();

    /// <summary>Devuelve false si la clave ya existe (no la reemplaza).</summary>
    bool Insertar(TClave clave, TValor valor);

    bool Buscar(TClave clave, [MaybeNullWhen(false)] out TValor valor);

    bool Contiene(TClave clave);

    /// <summary>Cambia el valor de una clave existente; false si no existe.</summary>
    bool Reemplazar(TClave clave, TValor valor);

    /// <summary>Elimina la clave, incluido el caso de nodo con dos hijos; false si no existe.</summary>
    bool Eliminar(TClave clave);

    /// <summary>
    /// Reemplaza el contenido construyendo el árbol desde un arreglo ya ordenado por clave,
    /// tomando recursivamente el elemento central para garantizar altura ⌈log₂(n+1)⌉.
    /// </summary>
    void ConstruirBalanceado(ParClaveValor<TClave, TValor>[] ordenados, int cantidad);

    IEnumerable<ParClaveValor<TClave, TValor>> Inorden();

    IEnumerable<ParClaveValor<TClave, TValor>> Preorden();

    IEnumerable<ParClaveValor<TClave, TValor>> Postorden();

    void Limpiar();
}
