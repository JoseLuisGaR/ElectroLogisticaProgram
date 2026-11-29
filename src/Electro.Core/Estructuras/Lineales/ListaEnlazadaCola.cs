// Ruta: src/Electro.Core/Estructuras/Lineales/ListaEnlazadaCola.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Estructuras.Lineales;

/// <summary>
/// Buffer de recepción como lista simplemente enlazada con cabeza (frente) y cola (final).
/// Crece sin límite: cada elemento cuesta un nodo nuevo en el heap.
/// </summary>
/// <remarks>
/// Memoria: O(n) proporcional a los elementos presentes; cada nodo agrega cabecera de objeto
/// y un enlace. Al desencolar se rompen los enlaces del nodo para que el GC lo libere.
/// </remarks>
public sealed class ListaEnlazadaCola<T> : IBufferPedidos<T>
{
    private NodoSimple<T>? _frente;
    private NodoSimple<T>? _final;
    private int _cantidad;
    private int _version;

    public string Nombre => "Lista enlazada dinámica";

    public int Cantidad => _cantidad;

    public int Capacidad => -1;

    public bool EstaVacio => _cantidad == 0;

    public bool EstaLleno => false;

    public bool Encolar(T elemento)
    {
        NodoSimple<T> nodo = new NodoSimple<T>(elemento);
        if (_final == null)
        {
            _frente = nodo;
        }
        else
        {
            _final.Siguiente = nodo;
        }
        _final = nodo;
        _cantidad++;
        _version++;
        return true;
    }

    public T Desencolar()
    {
        NodoSimple<T> nodo = _frente ?? throw new EstructuraVaciaException(Nombre);
        T valor = nodo.Valor;
        _frente = nodo.Siguiente;
        if (_frente == null)
        {
            _final = null;
        }
        nodo.Siguiente = null;      // regla 8: el nodo no retiene al resto de la lista
        nodo.Valor = default!;      // ni al elemento ya entregado
        _cantidad--;
        _version++;
        return valor;
    }

    public T VerFrente()
    {
        NodoSimple<T> nodo = _frente ?? throw new EstructuraVaciaException(Nombre);
        return nodo.Valor;
    }

    public long BytesEstimados()
    {
        return MedidorMemoria.EstimarListaEnlazada(_cantidad, Unsafe.SizeOf<T>());
    }

    public void Limpiar()
    {
        NodoSimple<T>? actual = _frente;
        while (actual != null)
        {
            NodoSimple<T>? siguiente = actual.Siguiente;
            actual.Siguiente = null;
            actual.Valor = default!;
            actual = siguiente;
        }
        _frente = null;
        _final = null;
        _cantidad = 0;
        _version++;
    }

    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (NodoSimple<T>? actual = _frente; actual != null; actual = actual.Siguiente)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("La lista se modificó durante la enumeración.");
            }
            yield return actual.Valor;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
