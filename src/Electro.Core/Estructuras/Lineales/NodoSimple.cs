// Ruta: src/Electro.Core/Estructuras/Lineales/NodoSimple.cs · Responsable: B
namespace Electro.Core.Estructuras.Lineales;

/// <summary>Nodo de lista simplemente enlazada (memoria dinámica: un objeto por elemento).</summary>
public sealed class NodoSimple<T>
{
    public NodoSimple(T valor)
    {
        Valor = valor;
    }

    public T Valor { get; set; }

    public NodoSimple<T>? Siguiente { get; set; }
}
