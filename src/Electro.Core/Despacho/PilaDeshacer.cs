// Ruta: src/Electro.Core/Despacho/PilaDeshacer.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Despacho;

/// <summary>
/// Pila de auditoría y deshacer (regla 5). En memoria es una <see cref="PilaArreglo{T}"/>; en
/// SQLite, las filas APLICADA de bitacora_operaciones ordenadas por id. Al iniciar se
/// reconstruye con <see cref="CargarDesdeBitacora"/>, así que el historial sobrevive al cierre.
/// </summary>
/// <remarks>
/// Invariante: los ids crecen del fondo al tope, igual que en la bitácora. Apilar un id menor o
/// igual que el del tope se rechaza, porque rompería la correspondencia LIFO con la base.
/// El servicio de deshacer solo llama a <see cref="Desapilar"/> después del COMMIT de la inversa.
/// </remarks>
public sealed class PilaDeshacer : IEnumerable<OperacionRegistrada>
{
    private readonly PilaArreglo<OperacionRegistrada> _pila = new PilaArreglo<OperacionRegistrada>();

    public int Cantidad => _pila.Cantidad;

    public bool EstaVacia => _pila.EstaVacia;

    public void Apilar(OperacionRegistrada operacion)
    {
        Validar.NoNulo(operacion, "operacion");
        if (!_pila.EstaVacia && operacion.IdOperacion <= _pila.VerTope().IdOperacion)
        {
            throw new DatosInvalidosException("operacion",
                $"el id {operacion.IdOperacion} no es mayor que el del tope ({_pila.VerTope().IdOperacion}).");
        }
        _pila.Apilar(operacion);
    }

    public OperacionRegistrada VerTope() => _pila.VerTope();

    public OperacionRegistrada Desapilar() => _pila.Desapilar();

    /// <summary>Reemplaza el contenido con las operaciones aplicadas, en orden ascendente de id.</summary>
    public void CargarDesdeBitacora(ArregloDinamico<OperacionRegistrada> aplicadasAscendente)
    {
        Validar.NoNulo(aplicadasAscendente, "aplicadasAscendente");
        _pila.Limpiar();
        foreach (OperacionRegistrada operacion in aplicadasAscendente)
        {
            Apilar(operacion);
        }
    }

    public void Limpiar() => _pila.Limpiar();

    /// <summary>Recorre del tope (la más reciente) al fondo.</summary>
    public IEnumerator<OperacionRegistrada> GetEnumerator() => _pila.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
