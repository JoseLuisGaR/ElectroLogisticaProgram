// Ruta: src/Electro.Core/Estructuras/Lineales/ArregloDinamico.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;

namespace Electro.Core.Estructuras.Lineales;

/// <summary>
/// Arreglo que crece a mano duplicando su capacidad. Sustituye a List&lt;T&gt; en todo
/// Electro.Core. Las casillas liberadas se ponen en default para no retener referencias.
/// </summary>
/// <remarks>
/// Complejidad: indexar O(1); Agregar O(1) amortizado (cada duplicación copia n elementos,
/// pero ocurre cada n inserciones); InsertarEn/EliminarEn O(n) por el corrimiento.
/// Espacio: O(capacidad), con capacidad ≤ 2n tras crecer.
/// </remarks>
public sealed class ArregloDinamico<T> : IEnumerable<T>
{
    private T[] _datos;
    private int _version;

    public ArregloDinamico(int capacidadInicial = 8)
    {
        Validar.Positivo(capacidadInicial, "capacidadInicial");
        _datos = new T[capacidadInicial];
    }

    public int Cantidad { get; private set; }

    public int Capacidad => _datos.Length;

    public T this[int indice]
    {
        get
        {
            VerificarIndice(indice);
            return _datos[indice];
        }
        set
        {
            VerificarIndice(indice);
            _datos[indice] = value;
            _version++;
        }
    }

    public void Agregar(T elemento)
    {
        if (Cantidad == _datos.Length)
        {
            Crecer();
        }
        _datos[Cantidad] = elemento;
        Cantidad++;
        _version++;
    }

    public void InsertarEn(int indice, T elemento)
    {
        if (indice < 0 || indice > Cantidad)
        {
            throw new ArgumentOutOfRangeException(nameof(indice));
        }
        if (Cantidad == _datos.Length)
        {
            Crecer();
        }
        for (int i = Cantidad; i > indice; i--)
        {
            _datos[i] = _datos[i - 1];
        }
        _datos[indice] = elemento;
        Cantidad++;
        _version++;
    }

    public T EliminarEn(int indice)
    {
        VerificarIndice(indice);
        T eliminado = _datos[indice];
        for (int i = indice; i < Cantidad - 1; i++)
        {
            _datos[i] = _datos[i + 1];
        }
        Cantidad--;
        _datos[Cantidad] = default!;   // regla 8: la casilla liberada no retiene la referencia
        _version++;
        return eliminado;
    }

    public void Limpiar()
    {
        for (int i = 0; i < Cantidad; i++)
        {
            _datos[i] = default!;
        }
        Cantidad = 0;
        _version++;
    }

    /// <summary>Copia exacta de los <see cref="Cantidad"/> elementos.</summary>
    public T[] ACopia()
    {
        T[] copia = new T[Cantidad];
        for (int i = 0; i < Cantidad; i++)
        {
            copia[i] = _datos[i];
        }
        return copia;
    }

    public static ArregloDinamico<T> Desde(T[] origen, int cantidad)
    {
        Validar.NoNulo(origen, "origen");
        if (cantidad < 0 || cantidad > origen.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        ArregloDinamico<T> resultado = new ArregloDinamico<T>(cantidad > 0 ? cantidad : 1);
        for (int i = 0; i < cantidad; i++)
        {
            resultado._datos[i] = origen[i];
        }
        resultado.Cantidad = cantidad;
        return resultado;
    }

    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (int i = 0; i < Cantidad; i++)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("El arreglo se modificó durante la enumeración.");
            }
            yield return _datos[i];
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private void Crecer()
    {
        T[] mayor = new T[_datos.Length * 2];
        for (int i = 0; i < Cantidad; i++)
        {
            mayor[i] = _datos[i];
        }
        _datos = mayor;
    }

    private void VerificarIndice(int indice)
    {
        if (indice < 0 || indice >= Cantidad)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de [0, {Cantidad}).");
        }
    }
}
