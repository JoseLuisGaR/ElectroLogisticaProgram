// Ruta: src/Electro.Core/Estructuras/Arboles/NodoArbol.cs · Responsable: B
namespace Electro.Core.Estructuras.Arboles;

/// <summary>Nodo del ABB: clave, valor y enlaces a sus dos hijos (memoria dinámica por referencias).</summary>
public sealed class NodoArbol<TClave, TValor>
{
    public NodoArbol(TClave clave, TValor valor)
    {
        Clave = clave;
        Valor = valor;
    }

    public TClave Clave { get; internal set; }

    public TValor Valor { get; internal set; }

    public NodoArbol<TClave, TValor>? Izquierdo { get; internal set; }

    public NodoArbol<TClave, TValor>? Derecho { get; internal set; }
}
