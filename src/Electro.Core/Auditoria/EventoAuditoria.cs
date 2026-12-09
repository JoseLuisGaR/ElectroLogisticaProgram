// Ruta: src/Electro.Core/Auditoria/EventoAuditoria.cs · Responsable: B
using System;
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Auditoria;

/// <summary>Área del sistema que generó el evento de auditoría.</summary>
public enum CategoriaAuditoria
{
    Ventas,
    Deshacer,
    Despacho,
    Asignacion,
    Rutas,
    Almacen,
    Catalogo
}

/// <summary>Resultado de la acción auditada: se registran también los intentos rechazados.</summary>
public enum ResultadoAuditoria
{
    Exitosa,
    Rechazada
}

/// <summary>Elemento inmutable de la pila de auditoría: quién (área), qué, cuándo y con qué resultado.</summary>
public sealed class EventoAuditoria
{
    public EventoAuditoria(long secuencia, DateTime fecha, CategoriaAuditoria categoria, string accion, string detalle, ResultadoAuditoria resultado)
    {
        if (secuencia <= 0)
        {
            throw new DatosInvalidosException("secuencia", "debe ser mayor que cero.");
        }
        Secuencia = secuencia;
        Fecha = fecha;
        Categoria = categoria;
        Accion = Validar.TextoNoVacio(accion, "accion");
        Detalle = detalle ?? "";
        Resultado = resultado;
    }

    /// <summary>Número consecutivo (1 = el más antiguo); el tope de la pila tiene el mayor.</summary>
    public long Secuencia { get; }

    public DateTime Fecha { get; }

    public CategoriaAuditoria Categoria { get; }

    public string Accion { get; }

    public string Detalle { get; }

    public ResultadoAuditoria Resultado { get; }

    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "#{0} {1:yyyy-MM-dd HH:mm:ss} [{2}] {3}: {4} ({5})",
            Secuencia, Fecha, Categoria, Accion, Detalle, Resultado);
}
