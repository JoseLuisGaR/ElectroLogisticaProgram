// Ruta: src/Electro.Core/Estructuras/Arboles/ArbolBinarioBusqueda.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Estructuras.Arboles;

/// <summary>
/// Árbol Binario de Búsqueda con claves únicas y comparador propio (indexa SKU y números de guía).
/// </summary>
/// <remarks>
/// <para><b>Carga balanceada (regla 4).</b> SQLite devuelve las claves ya ordenadas por su índice;
/// insertarlas una por una formaría una lista de altura n. <see cref="ConstruirBalanceado"/> toma
/// recursivamente el elemento central de cada subarreglo como raíz, lo que da la altura mínima
/// ⌈log₂(n+1)⌉. Es la única operación recursiva, y su profundidad máxima es esa misma altura
/// (17 para 100,000 claves), registrada en <see cref="ProfundidadMaximaUltimaConstruccion"/>.</para>
/// <para><b>Sin desbordamiento de pila.</b> Insertar, buscar, eliminar, medir la altura y los
/// tres recorridos son iterativos (pila o cola propias), así que siguen funcionando aunque
/// inserciones posteriores degeneren el árbol.</para>
/// <para>Complejidad: buscar, insertar y eliminar O(h), con h = O(log n) tras la carga y O(n) en
/// el peor caso de inserciones ordenadas; recorridos O(n); espacio O(n).</para>
/// </remarks>
public sealed class ArbolBinarioBusqueda<TClave, TValor> : IArbolBusqueda<TClave, TValor>
{
    private readonly IComparador<TClave> _comparador;
    private NodoArbol<TClave, TValor>? _raiz;

    public ArbolBinarioBusqueda(IComparador<TClave> comparador)
    {
        _comparador = Validar.NoNulo(comparador, "comparador");
    }

    public NodoArbol<TClave, TValor>? Raiz => _raiz;

    public int Cantidad { get; private set; }

    public bool EstaVacio => _raiz == null;

    /// <summary>Profundidad de recursión alcanzada por la última construcción balanceada.</summary>
    public int ProfundidadMaximaUltimaConstruccion { get; private set; }

    /// <summary>Comparaciones de clave que hizo la última búsqueda (para el benchmark).</summary>
    public long ComparacionesUltimaBusqueda { get; private set; }

    /// <summary>⌈log₂(n + 1)⌉: altura mínima posible de un árbol binario con n nodos.</summary>
    public static int AlturaTeoricaMinima(int n)
    {
        if (n < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(n));
        }
        int altura = 0;
        while ((1L << altura) - 1 < n)
        {
            altura++;
        }
        return altura;
    }

    public bool Insertar(TClave clave, TValor valor)
    {
        if (_raiz == null)
        {
            _raiz = new NodoArbol<TClave, TValor>(clave, valor);
            Cantidad = 1;
            return true;
        }
        NodoArbol<TClave, TValor> actual = _raiz;
        while (true)
        {
            int comparacion = _comparador.Comparar(clave, actual.Clave);
            if (comparacion == 0)
            {
                return false;
            }
            if (comparacion < 0)
            {
                if (actual.Izquierdo == null)
                {
                    actual.Izquierdo = new NodoArbol<TClave, TValor>(clave, valor);
                    break;
                }
                actual = actual.Izquierdo;
            }
            else
            {
                if (actual.Derecho == null)
                {
                    actual.Derecho = new NodoArbol<TClave, TValor>(clave, valor);
                    break;
                }
                actual = actual.Derecho;
            }
        }
        Cantidad++;
        return true;
    }

    public bool Buscar(TClave clave, [MaybeNullWhen(false)] out TValor valor)
    {
        NodoArbol<TClave, TValor>? nodo = BuscarNodo(clave);
        if (nodo == null)
        {
            valor = default;
            return false;
        }
        valor = nodo.Valor;
        return true;
    }

    public bool Contiene(TClave clave) => BuscarNodo(clave) != null;

    public bool Reemplazar(TClave clave, TValor valor)
    {
        NodoArbol<TClave, TValor>? nodo = BuscarNodo(clave);
        if (nodo == null)
        {
            return false;
        }
        nodo.Valor = valor;
        return true;
    }

    /// <summary>
    /// Elimina en tres casos: hoja; un hijo (el hijo sube); dos hijos (se copia el sucesor
    /// inorden, el mínimo del subárbol derecho, y se elimina ese sucesor, que tiene a lo más un
    /// hijo derecho). El nodo retirado queda sin enlaces para que el GC lo libere (regla 8).
    /// </summary>
    public bool Eliminar(TClave clave)
    {
        NodoArbol<TClave, TValor>? padre = null;
        NodoArbol<TClave, TValor>? actual = _raiz;
        while (actual != null)
        {
            int comparacion = _comparador.Comparar(clave, actual.Clave);
            if (comparacion == 0)
            {
                break;
            }
            padre = actual;
            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }
        if (actual == null)
        {
            return false;
        }

        if (actual.Izquierdo != null && actual.Derecho != null)
        {
            NodoArbol<TClave, TValor> padreSucesor = actual;
            NodoArbol<TClave, TValor> sucesor = actual.Derecho;
            while (sucesor.Izquierdo != null)
            {
                padreSucesor = sucesor;
                sucesor = sucesor.Izquierdo;
            }
            actual.Clave = sucesor.Clave;
            actual.Valor = sucesor.Valor;
            if (padreSucesor == actual)
            {
                padreSucesor.Derecho = sucesor.Derecho;
            }
            else
            {
                padreSucesor.Izquierdo = sucesor.Derecho;
            }
            Desligar(sucesor);
        }
        else
        {
            NodoArbol<TClave, TValor>? hijo = actual.Izquierdo ?? actual.Derecho;
            if (padre == null)
            {
                _raiz = hijo;
            }
            else if (padre.Izquierdo == actual)
            {
                padre.Izquierdo = hijo;
            }
            else
            {
                padre.Derecho = hijo;
            }
            Desligar(actual);
        }
        Cantidad--;
        return true;
    }

    public void ConstruirBalanceado(ParClaveValor<TClave, TValor>[] ordenados, int cantidad)
    {
        Construir(ordenados, cantidad, null);
    }

    /// <summary>Construcción balanceada que además registra cada paso (para el reporte).</summary>
    public ArregloDinamico<PasoConstruccionAbb<TClave>> ConstruirBalanceadoConTraza(ParClaveValor<TClave, TValor>[] ordenados, int cantidad)
    {
        ArregloDinamico<PasoConstruccionAbb<TClave>> traza = new ArregloDinamico<PasoConstruccionAbb<TClave>>(cantidad > 0 ? cantidad : 1);
        Construir(ordenados, cantidad, traza);
        return traza;
    }

    /// <summary>Altura por niveles con una cola propia (sin recursión): vacío = 0, un nodo = 1.</summary>
    public int Altura()
    {
        if (_raiz == null)
        {
            return 0;
        }
        ListaEnlazadaCola<NodoArbol<TClave, TValor>> cola = new ListaEnlazadaCola<NodoArbol<TClave, TValor>>();
        cola.Encolar(_raiz);
        int altura = 0;
        while (!cola.EstaVacio)
        {
            altura++;
            int enNivel = cola.Cantidad;
            for (int i = 0; i < enNivel; i++)
            {
                NodoArbol<TClave, TValor> nodo = cola.Desencolar();
                if (nodo.Izquierdo != null)
                {
                    cola.Encolar(nodo.Izquierdo);
                }
                if (nodo.Derecho != null)
                {
                    cola.Encolar(nodo.Derecho);
                }
            }
        }
        return altura;
    }

    /// <summary>Izquierdo, raíz, derecho: claves en orden ascendente.</summary>
    public IEnumerable<ParClaveValor<TClave, TValor>> Inorden()
    {
        PilaArreglo<NodoArbol<TClave, TValor>> pila = new PilaArreglo<NodoArbol<TClave, TValor>>();
        NodoArbol<TClave, TValor>? actual = _raiz;
        while (actual != null || !pila.EstaVacia)
        {
            while (actual != null)
            {
                pila.Apilar(actual);
                actual = actual.Izquierdo;
            }
            NodoArbol<TClave, TValor> nodo = pila.Desapilar();
            yield return new ParClaveValor<TClave, TValor>(nodo.Clave, nodo.Valor);
            actual = nodo.Derecho;
        }
    }

    /// <summary>Raíz, izquierdo, derecho.</summary>
    public IEnumerable<ParClaveValor<TClave, TValor>> Preorden()
    {
        if (_raiz == null)
        {
            yield break;
        }
        PilaArreglo<NodoArbol<TClave, TValor>> pila = new PilaArreglo<NodoArbol<TClave, TValor>>();
        pila.Apilar(_raiz);
        while (!pila.EstaVacia)
        {
            NodoArbol<TClave, TValor> nodo = pila.Desapilar();
            yield return new ParClaveValor<TClave, TValor>(nodo.Clave, nodo.Valor);
            if (nodo.Derecho != null)
            {
                pila.Apilar(nodo.Derecho);
            }
            if (nodo.Izquierdo != null)
            {
                pila.Apilar(nodo.Izquierdo);
            }
        }
    }

    /// <summary>Izquierdo, derecho, raíz (con dos pilas).</summary>
    public IEnumerable<ParClaveValor<TClave, TValor>> Postorden()
    {
        if (_raiz == null)
        {
            yield break;
        }
        PilaArreglo<NodoArbol<TClave, TValor>> entrada = new PilaArreglo<NodoArbol<TClave, TValor>>();
        PilaArreglo<NodoArbol<TClave, TValor>> salida = new PilaArreglo<NodoArbol<TClave, TValor>>();
        entrada.Apilar(_raiz);
        while (!entrada.EstaVacia)
        {
            NodoArbol<TClave, TValor> nodo = entrada.Desapilar();
            salida.Apilar(nodo);
            if (nodo.Izquierdo != null)
            {
                entrada.Apilar(nodo.Izquierdo);
            }
            if (nodo.Derecho != null)
            {
                entrada.Apilar(nodo.Derecho);
            }
        }
        while (!salida.EstaVacia)
        {
            NodoArbol<TClave, TValor> nodo = salida.Desapilar();
            yield return new ParClaveValor<TClave, TValor>(nodo.Clave, nodo.Valor);
        }
    }

    public void Limpiar()
    {
        _raiz = null;
        Cantidad = 0;
    }

    /// <summary>Comprueba que el inorden sea estrictamente creciente y que Cantidad coincida (pruebas).</summary>
    internal bool EsValido()
    {
        bool primero = true;
        TClave anterior = default!;
        int contados = 0;
        foreach (ParClaveValor<TClave, TValor> par in Inorden())
        {
            if (!primero && _comparador.Comparar(anterior, par.Clave) >= 0)
            {
                return false;
            }
            anterior = par.Clave;
            primero = false;
            contados++;
        }
        return contados == Cantidad;
    }

    private NodoArbol<TClave, TValor>? BuscarNodo(TClave clave)
    {
        long comparaciones = 0;
        NodoArbol<TClave, TValor>? actual = _raiz;
        while (actual != null)
        {
            comparaciones++;
            int comparacion = _comparador.Comparar(clave, actual.Clave);
            if (comparacion == 0)
            {
                break;
            }
            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }
        ComparacionesUltimaBusqueda = comparaciones;
        return actual;
    }

    private void Construir(ParClaveValor<TClave, TValor>[] ordenados, int cantidad, ArregloDinamico<PasoConstruccionAbb<TClave>>? traza)
    {
        Validar.NoNulo(ordenados, "ordenados");
        if (cantidad < 0 || cantidad > ordenados.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }
        for (int i = 1; i < cantidad; i++)
        {
            if (_comparador.Comparar(ordenados[i - 1].Clave, ordenados[i].Clave) >= 0)
            {
                throw new DatosInvalidosException("ordenados",
                    $"las claves deben venir en orden estrictamente ascendente (posición {i}: {ordenados[i].Clave}).");
            }
        }
        Limpiar();
        ProfundidadMaximaUltimaConstruccion = 0;
        int paso = 0;
        _raiz = ConstruirRango(ordenados, 0, cantidad - 1, 1, "raíz", "—", traza, ref paso);
        Cantidad = cantidad;
    }

    /// <summary>Recursión sobre la mitad izquierda y la derecha; profundidad ⌈log₂(n+1)⌉.</summary>
    private NodoArbol<TClave, TValor>? ConstruirRango(ParClaveValor<TClave, TValor>[] ordenados, int inicio, int fin, int profundidad,
        string lado, string clavePadre, ArregloDinamico<PasoConstruccionAbb<TClave>>? traza, ref int paso)
    {
        if (inicio > fin)
        {
            return null;
        }
        if (profundidad > ProfundidadMaximaUltimaConstruccion)
        {
            ProfundidadMaximaUltimaConstruccion = profundidad;
        }
        int medio = inicio + (fin - inicio) / 2;
        ParClaveValor<TClave, TValor> central = ordenados[medio];
        NodoArbol<TClave, TValor> nodo = new NodoArbol<TClave, TValor>(central.Clave, central.Valor);
        paso++;
        traza?.Agregar(new PasoConstruccionAbb<TClave>(paso, profundidad, inicio, fin, medio, central.Clave, lado, clavePadre));
        string claveTexto = Convert.ToString(central.Clave, CultureInfo.InvariantCulture) ?? "";
        nodo.Izquierdo = ConstruirRango(ordenados, inicio, medio - 1, profundidad + 1, "izquierdo", claveTexto, traza, ref paso);
        nodo.Derecho = ConstruirRango(ordenados, medio + 1, fin, profundidad + 1, "derecho", claveTexto, traza, ref paso);
        return nodo;
    }

    private static void Desligar(NodoArbol<TClave, TValor> nodo)
    {
        nodo.Izquierdo = null;
        nodo.Derecho = null;
        nodo.Valor = default!;
    }
}
