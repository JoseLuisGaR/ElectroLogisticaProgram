// Ruta: src/Electro.Core/Asistente/RespuestaAsistente.cs · Responsable: C
using System;
using Electro.Core.Dominio.Logistica;

namespace Electro.Core.Asistente;

/// <summary>
/// Respuesta del asistente: texto, respuestas rápidas sugeridas (botones) y, si aplica, la sección de la
/// aplicación donde se realiza lo explicado (enlace directo).
/// </summary>
public sealed class RespuestaAsistente
{
    /// <summary>Crea la respuesta.</summary>
    public RespuestaAsistente(Intencion intencion, string texto, string[] sugerencias, string? seccion = null)
    {
        Intencion = intencion;
        Texto = texto;
        Sugerencias = sugerencias;
        Seccion = seccion;
    }

    /// <summary>Intención que se atendió.</summary>
    public Intencion Intencion { get; }

    /// <summary>Texto de la respuesta (con saltos de línea).</summary>
    public string Texto { get; }

    /// <summary>Preguntas de seguimiento sugeridas (respuestas rápidas).</summary>
    public string[] Sugerencias { get; }

    /// <summary>Título de la sección relacionada («Ventas», «Rutas»…) o null.</summary>
    public string? Seccion { get; }

    /// <summary>La respuesta no entendió el mensaje.</summary>
    public bool EsFallback => Intencion == Intencion.Desconocida;
}

/// <summary>
/// Memoria corta de la conversación: lo último que se mencionó, para entender preguntas de seguimiento
/// como «¿y su historial?» o «¿y el CLM-201?» sin repetir el dato.
/// </summary>
public sealed class ContextoConversacion
{
    /// <summary>Última intención atendida con éxito.</summary>
    public Intencion UltimaIntencion { get; internal set; } = Intencion.Desconocida;

    /// <summary>Último pedido mencionado.</summary>
    public long? IdPedido { get; internal set; }

    /// <summary>Última guía mencionada.</summary>
    public string? Guia { get; internal set; }

    /// <summary>Último SKU mencionado.</summary>
    public string? Sku { get; internal set; }

    /// <summary>Último vehículo mencionado.</summary>
    public Vehiculo? Vehiculo { get; internal set; }

    /// <summary>Mensajes seguidos sin entender (a los dos se ofrece el menú de ayuda).</summary>
    public int FallosSeguidos { get; internal set; }

    /// <summary>Mensajes atendidos en la sesión.</summary>
    public int Mensajes { get; internal set; }

    /// <summary>Olvida todo (botón «Nueva conversación»).</summary>
    public void Reiniciar()
    {
        UltimaIntencion = Intencion.Desconocida;
        IdPedido = null;
        Guia = null;
        Sku = null;
        Vehiculo = null;
        FallosSeguidos = 0;
        Mensajes = 0;
    }

    /// <summary>Completa las entidades que faltan con las del contexto y guarda las nuevas.</summary>
    internal void Completar(EntidadesMensaje e)
    {
        if (e.IdPedido.HasValue) { IdPedido = e.IdPedido; }
        if (e.Guia != null) { Guia = e.Guia; }
        if (e.Sku != null) { Sku = e.Sku; }
        if (e.Vehiculo != null) { Vehiculo = e.Vehiculo; }
    }
}
