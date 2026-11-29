// Ruta: src/Electro.Core/Dominio/Logistica/AristaVial.cs · Responsable: A
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>
/// TDA arista vial dirigida (fila de la tabla tramos). Cada arista es además un nodo de la
/// lista de adyacencia de su origen, enlazado por <see cref="Siguiente"/>.
/// </summary>
public sealed class AristaVial
{
    public AristaVial(long idTramo, NodoDistribucion origen, NodoDistribucion destino, double distanciaKm, double costo, bool habilitada)
    {
        if (idTramo <= 0)
        {
            throw new DatosInvalidosException("idTramo", "debe ser mayor que cero.");
        }
        Origen = Validar.NoNulo(origen, "origen");
        Destino = Validar.NoNulo(destino, "destino");
        if (origen.Id == destino.Id)
        {
            throw new DatosInvalidosException("destino", "un tramo no puede iniciar y terminar en el mismo nodo.");
        }
        IdTramo = idTramo;
        DistanciaKm = Validar.Positivo(distanciaKm, "distanciaKm");
        Costo = Validar.Positivo(costo, "costo");
        Habilitada = habilitada;
    }

    public long IdTramo { get; }

    public NodoDistribucion Origen { get; }

    public NodoDistribucion Destino { get; }

    public double DistanciaKm { get; }

    /// <summary>Costo actual (minutos estimados); lo cambia el ruteo dinámico.</summary>
    public double Costo { get; internal set; }

    /// <summary>false = tramo cerrado; Dijkstra lo ignora.</summary>
    public bool Habilitada { get; internal set; }

    /// <summary>Siguiente salida del mismo nodo origen.</summary>
    public AristaVial? Siguiente { get; internal set; }

    public override string ToString() => $"T{IdTramo}: {Origen.Codigo} → {Destino.Codigo} ({Costo} min{(Habilitada ? "" : ", cerrado")})";
}
