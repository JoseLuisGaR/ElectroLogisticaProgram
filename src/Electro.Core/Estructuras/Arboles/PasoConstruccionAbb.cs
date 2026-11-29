// Ruta: src/Electro.Core/Estructuras/Arboles/PasoConstruccionAbb.cs · Responsable: B
namespace Electro.Core.Estructuras.Arboles;

/// <summary>
/// Un paso de la construcción balanceada: el subarreglo [Inicio, Fin] que se procesó, el índice
/// central elegido como raíz del subárbol y su profundidad. Sirve para la traza del reporte.
/// </summary>
public sealed class PasoConstruccionAbb<TClave>
{
    internal PasoConstruccionAbb(int paso, int profundidad, int inicio, int fin, int medio, TClave clave, string lado, string clavePadre)
    {
        Paso = paso;
        Profundidad = profundidad;
        Inicio = inicio;
        Fin = fin;
        Medio = medio;
        Clave = clave;
        Lado = lado;
        ClavePadre = clavePadre;
    }

    public int Paso { get; }

    /// <summary>1 para la raíz.</summary>
    public int Profundidad { get; }

    public int Inicio { get; }

    public int Fin { get; }

    public int Medio { get; }

    public TClave Clave { get; }

    /// <summary>«raíz», «izquierdo» o «derecho».</summary>
    public string Lado { get; }

    /// <summary>Clave del padre como texto; «—» para la raíz.</summary>
    public string ClavePadre { get; }
}
