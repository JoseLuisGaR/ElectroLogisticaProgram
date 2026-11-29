// Ruta: src/Electro.Core/Estructuras/Lineales/ColaCircular.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Estructuras.Lineales;

/// <summary>
/// Buffer de recepción como cola circular sobre un arreglo estático de capacidad fija.
/// El final se calcula como (frente + cantidad) mod capacidad, así que no se mueve ningún
/// elemento al desencolar.
/// </summary>
/// <remarks>
/// <para><b>Comportamiento con el buffer lleno:</b> <see cref="Encolar"/> devuelve false,
/// incrementa <see cref="Rechazados"/> y no sobrescribe nada. Una solicitud de venta no puede
/// perderse en silencio; el llamador decide si reintenta o avisa al usuario.</para>
/// <para><b>Memoria:</b> reserva toda la capacidad al construirse (una sola asignación) y no
/// vuelve a pedir memoria: O(capacidad) constante, independiente de los elementos encolados.</para>
/// </remarks>
public sealed class ColaCircular<T> : IBufferPedidos<T>
{
    private readonly T[] _datos;
    private int _frente;
    private int _cantidad;
    private int _version;

    public ColaCircular(int capacidad)
    {
        Validar.Positivo(capacidad, "capacidad");
        _datos = new T[capacidad];
    }

    public string Nombre => "Cola circular (arreglo estático)";

    public int Cantidad => _cantidad;

    public int Capacidad => _datos.Length;

    public bool EstaVacio => _cantidad == 0;

    public bool EstaLleno => _cantidad == _datos.Length;

    /// <summary>Número de intentos de encolar con el buffer lleno.</summary>
    public long Rechazados { get; private set; }

    public bool Encolar(T elemento)
    {
        if (EstaLleno)
        {
            Rechazados++;
            return false;
        }
        int final = (_frente + _cantidad) % _datos.Length;
        _datos[final] = elemento;
        _cantidad++;
        _version++;
        return true;
    }

    public T Desencolar()
    {
        if (EstaVacio)
        {
            throw new EstructuraVaciaException(Nombre);
        }
        T valor = _datos[_frente];
        _datos[_frente] = default!;   // regla 8: liberar la casilla
        _frente = (_frente + 1) % _datos.Length;
        _cantidad--;
        _version++;
        return valor;
    }

    public T VerFrente()
    {
        if (EstaVacio)
        {
            throw new EstructuraVaciaException(Nombre);
        }
        return _datos[_frente];
    }

    public long BytesEstimados()
    {
        return MedidorMemoria.EstimarColaCircular(_datos.Length, Unsafe.SizeOf<T>());
    }

    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
        {
            _datos[(_frente + i) % _datos.Length] = default!;
        }
        _frente = 0;
        _cantidad = 0;
        _version++;
    }

    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (int i = 0; i < _cantidad; i++)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("La cola se modificó durante la enumeración.");
            }
            yield return _datos[(_frente + i) % _datos.Length];
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
