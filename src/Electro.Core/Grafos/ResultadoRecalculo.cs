// Ruta: src/Electro.Core/Grafos/ResultadoRecalculo.cs · Responsable: A
namespace Electro.Core.Grafos;

public enum TipoCambioTramo
{
    Cierre,
    Apertura,
    CambioCosto,
    /// <summary>Tramo nuevo entre dos nodos: equivale a abrir un tramo que antes costaba ∞.</summary>
    Conexion
}

/// <summary>Efecto de un cambio en un tramo: cuántas rutas se evaluaron, cuáles se afectaron y sus versiones nuevas.</summary>
public sealed class ResultadoRecalculo
{
    internal ResultadoRecalculo(long idTramo, TipoCambioTramo tipo, double costoAnterior, double costoNuevo, int rutasEvaluadas,
        RutaPlanificada[] rutasAnteriores, RutaPlanificada[] rutasNuevas)
    {
        IdTramo = idTramo;
        Tipo = tipo;
        CostoAnterior = costoAnterior;
        CostoNuevo = costoNuevo;
        RutasEvaluadas = rutasEvaluadas;
        RutasAnteriores = rutasAnteriores;
        RutasNuevas = rutasNuevas;
    }

    public long IdTramo { get; }

    public TipoCambioTramo Tipo { get; }

    public double CostoAnterior { get; }

    public double CostoNuevo { get; }

    public int RutasEvaluadas { get; }

    public int CantidadAfectadas => RutasNuevas.Length;

    /// <summary>Rutas afectadas tal como estaban; RutasNuevas[i] es la versión recalculada de RutasAnteriores[i].</summary>
    public RutaPlanificada[] RutasAnteriores { get; }

    public RutaPlanificada[] RutasNuevas { get; }
}
