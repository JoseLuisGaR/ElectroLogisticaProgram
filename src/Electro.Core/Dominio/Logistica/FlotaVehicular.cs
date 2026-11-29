// Ruta: src/Electro.Core/Dominio/Logistica/FlotaVehicular.cs · Responsable: A
using System.Collections.Generic;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>
/// TDA flota vehicular: lista simplemente enlazada con referencias a cabeza y cola.
/// Agregar al final es O(1); buscar y quitar son O(n). El orden de inserción es el orden
/// que usa First-Fit Decreasing para elegir el «primer» vehículo con capacidad.
/// </summary>
public sealed class FlotaVehicular : IEnumerable<Vehiculo>
{
    private Vehiculo? _primero;
    private Vehiculo? _ultimo;
    private int _version;

    public int Cantidad { get; private set; }

    public Vehiculo? Primero => _primero;

    public void Agregar(Vehiculo vehiculo)
    {
        Validar.NoNulo(vehiculo, "vehiculo");
        if (vehiculo.Siguiente != null || vehiculo == _ultimo || Buscar(vehiculo.Id) != null)
        {
            throw new DatosInvalidosException("vehiculo", $"el vehículo {vehiculo.Id} ya pertenece a una flota.");
        }
        if (_ultimo == null)
        {
            _primero = vehiculo;
        }
        else
        {
            _ultimo.Siguiente = vehiculo;
        }
        _ultimo = vehiculo;
        Cantidad++;
        _version++;
    }

    public Vehiculo? Buscar(long idVehiculo)
    {
        for (Vehiculo? actual = _primero; actual != null; actual = actual.Siguiente)
        {
            if (actual.Id == idVehiculo)
            {
                return actual;
            }
        }
        return null;
    }

    /// <summary>Quita el vehículo y rompe su enlace para que la flota no lo retenga ni él a la flota.</summary>
    public bool Quitar(long idVehiculo)
    {
        Vehiculo? anterior = null;
        for (Vehiculo? actual = _primero; actual != null; anterior = actual, actual = actual.Siguiente)
        {
            if (actual.Id != idVehiculo)
            {
                continue;
            }
            if (anterior == null)
            {
                _primero = actual.Siguiente;
            }
            else
            {
                anterior.Siguiente = actual.Siguiente;
            }
            if (actual == _ultimo)
            {
                _ultimo = anterior;
            }
            actual.Siguiente = null;
            Cantidad--;
            _version++;
            return true;
        }
        return false;
    }

    public void VaciarCargas()
    {
        for (Vehiculo? actual = _primero; actual != null; actual = actual.Siguiente)
        {
            actual.VaciarCarga();
        }
    }

    public IEnumerator<Vehiculo> GetEnumerator()
    {
        int version = _version;
        for (Vehiculo? actual = _primero; actual != null; actual = actual.Siguiente)
        {
            if (version != _version)
            {
                throw new System.InvalidOperationException("La flota se modificó durante la enumeración.");
            }
            yield return actual;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
