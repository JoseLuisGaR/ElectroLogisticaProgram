// Ruta: src/Electro.Core/Dominio/Logistica/NodoDistribucion.cs · Responsable: A
using System.Collections.Generic;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>
/// TDA nodo de distribución (almacén central, centro de acopio o domicilio).
/// Es a la vez el vértice del grafo: su lista de adyacencia es una lista simplemente
/// enlazada de <see cref="AristaVial"/> que empieza en <see cref="PrimeraSalida"/>.
/// </summary>
public sealed class NodoDistribucion
{
    public NodoDistribucion(long id, string codigo, string nombre, TipoNodo tipo, string codigoPostal)
    {
        if (id <= 0)
        {
            throw new DatosInvalidosException("id", "debe ser mayor que cero.");
        }
        Id = id;
        Codigo = Validar.TextoNoVacio(codigo, "codigo");
        Nombre = Validar.TextoNoVacio(nombre, "nombre");
        Tipo = tipo;
        CodigoPostal = Validar.CodigoPostal(codigoPostal, "codigoPostal");
        Indice = -1;
    }

    public long Id { get; }

    public string Codigo { get; }

    public string Nombre { get; }

    public TipoNodo Tipo { get; }

    public string CodigoPostal { get; }

    /// <summary>Índice denso asignado por el grafo; -1 si el nodo no pertenece a ninguno.</summary>
    public int Indice { get; internal set; }

    /// <summary>Cabeza de la lista enlazada de salidas (aristas cuyo origen es este nodo).</summary>
    public AristaVial? PrimeraSalida { get; internal set; }

    public int GradoSalida { get; internal set; }

    /// <summary>Recorre la lista de adyacencia en O(grado).</summary>
    public IEnumerable<AristaVial> Salidas(bool soloHabilitadas = true)
    {
        for (AristaVial? arista = PrimeraSalida; arista != null; arista = arista.Siguiente)
        {
            if (!soloHabilitadas || arista.Habilitada)
            {
                yield return arista;
            }
        }
    }

    /// <summary>Inserta una salida al inicio de la lista de adyacencia en O(1).</summary>
    internal void EnlazarSalida(AristaVial arista)
    {
        arista.Siguiente = PrimeraSalida;
        PrimeraSalida = arista;
        GradoSalida++;
    }

    public override string ToString() => $"{Codigo} · {Nombre}";
}
