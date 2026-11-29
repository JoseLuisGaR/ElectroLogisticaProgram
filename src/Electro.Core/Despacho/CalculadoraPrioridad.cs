// Ruta: src/Electro.Core/Despacho/CalculadoraPrioridad.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Despacho;

/// <summary>
/// Prioridad de despacho = urgencia × 10 + peso del tipo de entrega (rango 12–53).
/// La urgencia domina: un pedido de urgencia 5 siempre sale antes que uno de urgencia 4,
/// sea cual sea su tipo; dentro de la misma urgencia, Express &gt; Estándar &gt; Programada.
/// </summary>
public static class CalculadoraPrioridad
{
    public const int UrgenciaMinima = Pedido.UrgenciaMinima;
    public const int UrgenciaMaxima = Pedido.UrgenciaMaxima;

    public static int PesoTipoEntrega(TipoEntrega tipo) => tipo switch
    {
        TipoEntrega.Express => 3,
        TipoEntrega.Estandar => 2,
        TipoEntrega.Programada => 1,
        _ => throw new DatosInvalidosException("tipoEntrega", $"valor desconocido: {tipo}.")
    };

    public static int Puntaje(int urgencia, TipoEntrega tipo)
    {
        Validar.EnRango(urgencia, UrgenciaMinima, UrgenciaMaxima, "urgencia");
        return urgencia * 10 + PesoTipoEntrega(tipo);
    }
}
