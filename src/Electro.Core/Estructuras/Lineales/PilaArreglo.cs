// Ruta: src/Electro.Core/Estructuras/Lineales/PilaArreglo.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Estructuras.Lineales;

/// <summary>
/// Pila LIFO sobre un arreglo que crece a mano (duplicando). El tope es la casilla
/// <c>cantidad - 1</c>. Al desapilar, la casilla liberada se pone en default: es el ejemplo
/// literal de la regla 8 de la guía («poner en null el hueco que deja Pop»).
/// </summary>
/// <remarks>Apilar O(1) amortizado; Desapilar y VerTope O(1); espacio O(capacidad).</remarks>
public sealed class PilaArreglo<T> : IPila<T>
{
    private T[] _datos;
    private int _cantidad;
    private int _version;

    public PilaArreglo(int capacidadInicial = 16)
    {
        Validar.Positivo(capacidadInicial, "capacidadInicial");
        _datos = new T[capacidadInicial];
    }

    public int Cantidad => _cantidad;

    public bool EstaVacia => _cantidad == 0;

    public void Apilar(T elemento)
    {
        if (_cantidad == _datos.Length)
        {
            T[] mayor = new T[_datos.Length * 2];
            for (int i = 0; i < _cantidad; i++)
            {
                mayor[i] = _datos[i];
            }
            _datos = mayor;
        }
        _datos[_cantidad] = elemento;
        _cantidad++;
        _version++;
    }

    public T Desapilar()
    {
        if (_cantidad == 0)
        {
            throw new EstructuraVaciaException("Pila");
        }
        _cantidad--;
        T tope = _datos[_cantidad];
        _datos[_cantidad] = default!;   // regla 8: el hueco no retiene la referencia
        _version++;
        return tope;
    }

    public T VerTope()
    {
        if (_cantidad == 0)
        {
            throw new EstructuraVaciaException("Pila");
        }
        return _datos[_cantidad - 1];
    }

    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
        {
            _datos[i] = default!;
        }
        _cantidad = 0;
        _version++;
    }

    /// <summary>Recorre del tope al fondo.</summary>
    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (int i = _cantidad - 1; i >= 0; i--)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("La pila se modificó durante la enumeración.");
            }
            yield return _datos[i];
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
