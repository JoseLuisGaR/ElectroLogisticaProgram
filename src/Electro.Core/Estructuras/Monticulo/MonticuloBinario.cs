// Ruta: src/Electro.Core/Estructuras/Monticulo/MonticuloBinario.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;

namespace Electro.Core.Estructuras.Monticulo;

/// <summary>
/// Montículo binario de mínimo (según el comparador) sobre un arreglo que crece a mano.
/// Para el nodo i: padre (i − 1) / 2, hijos 2i + 1 y 2i + 2.
/// </summary>
/// <remarks>
/// <para>Cada elemento guarda su índice en <see cref="IPosicionMonticulo.PosicionMonticulo"/>,
/// que se actualiza en cada intercambio. Por eso <see cref="Eliminar"/> y <see cref="Reubicar"/>
/// cuestan O(log n) en lugar de O(n): no hay que buscar el elemento. Deshacer una venta usa
/// <see cref="Eliminar"/> para sacar el pedido de la cola de despacho.</para>
/// <para>Subir y bajar son iterativos (sin recursión). Insertar, Extraer, Eliminar y Reubicar
/// cuestan O(log n); VerTope y Contiene, O(1); el espacio es O(n).</para>
/// </remarks>
public sealed class MonticuloBinario<T> : IColaPrioridad<T> where T : class, IPosicionMonticulo
{
    private readonly IComparador<T> _comparador;
    private T?[] _datos;
    private int _cantidad;
    private int _version;

    public MonticuloBinario(IComparador<T> comparador, int capacidadInicial = 16)
    {
        _comparador = Validar.NoNulo(comparador, "comparador");
        Validar.Positivo(capacidadInicial, "capacidadInicial");
        _datos = new T?[capacidadInicial];
    }

    public int Cantidad => _cantidad;

    public bool EstaVacia => _cantidad == 0;

    public void Insertar(T elemento)
    {
        Validar.NoNulo(elemento, "elemento");
        if (Contiene(elemento))
        {
            throw new DatosInvalidosException("elemento", "ya está en el montículo.");
        }
        if (_cantidad == _datos.Length)
        {
            Crecer();
        }
        _datos[_cantidad] = elemento;
        elemento.PosicionMonticulo = _cantidad;
        _cantidad++;
        Subir(_cantidad - 1);
        _version++;
    }

    public T Extraer()
    {
        T tope = VerTope();
        EliminarEn(0);
        return tope;
    }

    public T VerTope()
    {
        if (_cantidad == 0)
        {
            throw new EstructuraVaciaException("Montículo binario");
        }
        return _datos[0]!;
    }

    public bool Eliminar(T elemento)
    {
        if (elemento == null || !Contiene(elemento))
        {
            return false;
        }
        EliminarEn(elemento.PosicionMonticulo);
        return true;
    }

    public void Reubicar(T elemento)
    {
        if (elemento == null || !Contiene(elemento))
        {
            throw new DatosInvalidosException("elemento", "no está en el montículo.");
        }
        int posicion = Subir(elemento.PosicionMonticulo);
        Bajar(posicion);
        _version++;
    }

    /// <summary>O(1): la posición guardada debe apuntar exactamente a este objeto.</summary>
    public bool Contiene(T elemento)
    {
        if (elemento == null)
        {
            return false;
        }
        int posicion = elemento.PosicionMonticulo;
        return posicion >= 0 && posicion < _cantidad && ReferenceEquals(_datos[posicion], elemento);
    }

    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
        {
            _datos[i]!.PosicionMonticulo = -1;
            _datos[i] = null;
        }
        _cantidad = 0;
        _version++;
    }

    /// <summary>Recorre el orden interno del arreglo (por niveles), no el orden de prioridad.</summary>
    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (int i = 0; i < _cantidad; i++)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("El montículo se modificó durante la enumeración.");
            }
            yield return _datos[i]!;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Verifica la propiedad de montículo y las posiciones guardadas (para pruebas).</summary>
    internal bool EsValido()
    {
        for (int i = 0; i < _cantidad; i++)
        {
            if (_datos[i]!.PosicionMonticulo != i)
            {
                return false;
            }
            if (i > 0 && _comparador.Comparar(_datos[i]!, _datos[(i - 1) / 2]!) < 0)
            {
                return false;
            }
        }
        for (int i = _cantidad; i < _datos.Length; i++)
        {
            if (_datos[i] != null)
            {
                return false;
            }
        }
        return true;
    }

    private void EliminarEn(int indice)
    {
        T eliminado = _datos[indice]!;
        _cantidad--;
        T ultimo = _datos[_cantidad]!;
        _datos[_cantidad] = null;           // regla 8: liberar la casilla
        if (indice < _cantidad)
        {
            _datos[indice] = ultimo;
            ultimo.PosicionMonticulo = indice;
            int posicion = Subir(indice);
            Bajar(posicion);
        }
        eliminado.PosicionMonticulo = -1;
        _version++;
    }

    /// <summary>Sube el elemento mientras sea menor que su padre; devuelve su posición final.</summary>
    private int Subir(int indice)
    {
        T elemento = _datos[indice]!;
        while (indice > 0)
        {
            int padre = (indice - 1) / 2;
            T valorPadre = _datos[padre]!;
            if (_comparador.Comparar(elemento, valorPadre) >= 0)
            {
                break;
            }
            _datos[indice] = valorPadre;
            valorPadre.PosicionMonticulo = indice;
            indice = padre;
        }
        _datos[indice] = elemento;
        elemento.PosicionMonticulo = indice;
        return indice;
    }

    /// <summary>Baja el elemento intercambiándolo con su hijo menor mientras sea mayor que él.</summary>
    private void Bajar(int indice)
    {
        T elemento = _datos[indice]!;
        while (true)
        {
            int izquierdo = 2 * indice + 1;
            if (izquierdo >= _cantidad)
            {
                break;
            }
            int menor = izquierdo;
            int derecho = izquierdo + 1;
            if (derecho < _cantidad && _comparador.Comparar(_datos[derecho]!, _datos[izquierdo]!) < 0)
            {
                menor = derecho;
            }
            T valorHijo = _datos[menor]!;
            if (_comparador.Comparar(valorHijo, elemento) >= 0)
            {
                break;
            }
            _datos[indice] = valorHijo;
            valorHijo.PosicionMonticulo = indice;
            indice = menor;
        }
        _datos[indice] = elemento;
        elemento.PosicionMonticulo = indice;
    }

    private void Crecer()
    {
        T?[] mayor = new T?[_datos.Length * 2];
        for (int i = 0; i < _cantidad; i++)
        {
            mayor[i] = _datos[i];
        }
        _datos = mayor;
    }
}
