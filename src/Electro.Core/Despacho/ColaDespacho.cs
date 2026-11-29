// Ruta: src/Electro.Core/Despacho/ColaDespacho.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Estructuras.Monticulo;

namespace Electro.Core.Despacho;

/// <summary>
/// Cola de prioridad de pedidos pendientes de despacho: un <see cref="MonticuloBinario{T}"/>
/// más un índice de dirección directa (arreglo indexado por id de pedido) que localiza el
/// elemento de un pedido en O(1). Con ambos, sacar un pedido concreto cuesta O(log n).
/// </summary>
/// <remarks>
/// El índice no es una tabla hash: no hay función de dispersión ni colisiones; el id del
/// pedido (entero denso asignado por SQLite) es directamente la posición en el arreglo.
/// Su espacio es O(id máximo), aceptable porque los ids son consecutivos.
/// </remarks>
public sealed class ColaDespacho : IEnumerable<ResumenPedido>
{
    private readonly MonticuloBinario<ElementoDespacho> _monticulo;
    private readonly ArregloDinamico<ElementoDespacho?> _indicePorId;

    public ColaDespacho(int capacidadInicial = 64)
    {
        _monticulo = new MonticuloBinario<ElementoDespacho>(new ComparadorPrioridadDespacho(), capacidadInicial);
        _indicePorId = new ArregloDinamico<ElementoDespacho?>(capacidadInicial);
    }

    public int Cantidad => _monticulo.Cantidad;

    public bool EstaVacia => _monticulo.EstaVacia;

    /// <summary>O(log n). Lanza DatosInvalidosException si el pedido ya está en la cola.</summary>
    public void Encolar(ResumenPedido pedido)
    {
        Validar.NoNulo(pedido, "pedido");
        int posicion = PosicionEnIndice(pedido.IdPedido);
        AsegurarIndice(posicion);
        if (_indicePorId[posicion] != null)
        {
            throw new DatosInvalidosException("pedido", $"el pedido {pedido.Folio} ya está en la cola de despacho.");
        }
        ElementoDespacho elemento = new ElementoDespacho(pedido);
        _monticulo.Insertar(elemento);
        _indicePorId[posicion] = elemento;
    }

    /// <summary>Extrae el pedido más prioritario en O(log n).</summary>
    public ResumenPedido ExtraerSiguiente()
    {
        if (_monticulo.EstaVacia)
        {
            throw new EstructuraVaciaException("Cola de despacho");
        }
        ElementoDespacho elemento = _monticulo.Extraer();
        _indicePorId[PosicionEnIndice(elemento.Pedido.IdPedido)] = null;
        return elemento.Pedido;
    }

    public ResumenPedido VerSiguiente()
    {
        if (_monticulo.EstaVacia)
        {
            throw new EstructuraVaciaException("Cola de despacho");
        }
        return _monticulo.VerTope().Pedido;
    }

    /// <summary>Saca un pedido concreto en O(log n); false si no estaba en la cola.</summary>
    public bool EliminarPedido(long idPedido)
    {
        ElementoDespacho? elemento = Buscar(idPedido);
        if (elemento == null)
        {
            return false;
        }
        _monticulo.Eliminar(elemento);
        _indicePorId[PosicionEnIndice(idPedido)] = null;
        return true;
    }

    /// <summary>O(1).</summary>
    public bool Contiene(long idPedido) => Buscar(idPedido) != null;

    /// <summary>
    /// Pedidos en orden de despacho, calculados sobre una copia: la cola no cambia.
    /// O(n log n) tiempo y O(n) espacio.
    /// </summary>
    public ResumenPedido[] EnOrdenDePrioridad()
    {
        MonticuloBinario<ElementoDespacho> copia =
            new MonticuloBinario<ElementoDespacho>(new ComparadorPrioridadDespacho(), _monticulo.Cantidad > 0 ? _monticulo.Cantidad : 1);
        foreach (ElementoDespacho elemento in _monticulo)
        {
            copia.Insertar(new ElementoDespacho(elemento.Pedido));
        }
        ResumenPedido[] resultado = new ResumenPedido[copia.Cantidad];
        for (int i = 0; i < resultado.Length; i++)
        {
            resultado[i] = copia.Extraer().Pedido;
        }
        return resultado;
    }

    public void Limpiar()
    {
        _monticulo.Limpiar();
        _indicePorId.Limpiar();
    }

    /// <summary>Recorre el orden interno del montículo (no el orden de prioridad).</summary>
    public IEnumerator<ResumenPedido> GetEnumerator()
    {
        foreach (ElementoDespacho elemento in _monticulo)
        {
            yield return elemento.Pedido;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    internal bool EsValida() => _monticulo.EsValido();

    private ElementoDespacho? Buscar(long idPedido)
    {
        if (idPedido <= 0 || idPedido > int.MaxValue)
        {
            return null;
        }
        int posicion = (int)idPedido;
        return posicion < _indicePorId.Cantidad ? _indicePorId[posicion] : null;
    }

    private static int PosicionEnIndice(long idPedido)
    {
        if (idPedido <= 0 || idPedido >= int.MaxValue)
        {
            throw new DatosInvalidosException("idPedido", "fuera del rango admitido por el índice directo.");
        }
        return (int)idPedido;
    }

    private void AsegurarIndice(int posicion)
    {
        while (_indicePorId.Cantidad <= posicion)
        {
            _indicePorId.Agregar(null);
        }
    }
}
