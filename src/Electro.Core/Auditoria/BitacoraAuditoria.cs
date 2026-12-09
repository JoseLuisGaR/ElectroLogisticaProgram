// Ruta: src/Electro.Core/Auditoria/BitacoraAuditoria.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Auditoria;

/// <summary>
/// Auditoría del sistema implementada con una pila (<see cref="PilaArreglo{T}"/>): cada acción
/// confirmada o rechazada se apila y la consulta recorre del tope (lo más reciente) al fondo.
/// </summary>
/// <remarks>
/// <para>Diferencia con la pila de deshacer: aquella hace <c>pop</c> al revertir; esta pila es de
/// solo apilar (append-only), así que la reversión también queda registrada como un evento nuevo y
/// nunca se pierde el rastro.</para>
/// <para>Al iniciar se siembra con las operaciones de bitacora_operaciones (persistidas en SQLite),
/// de modo que la historia de ventas, cancelaciones y devoluciones sobrevive al reinicio; los demás
/// eventos (rutas, almacén, asignación) son de la sesión.</para>
/// <para>Complejidad: Registrar O(1) amortizado; Recientes(k) O(k); Filtrar O(n). Espacio O(n).</para>
/// </remarks>
public sealed class BitacoraAuditoria
{
    private readonly IPila<EventoAuditoria> _pila = new PilaArreglo<EventoAuditoria>(64);
    private readonly IReloj _reloj;
    private long _secuencia;

    public BitacoraAuditoria(IReloj reloj)
    {
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public int Cantidad => _pila.Cantidad;

    public bool EstaVacia => _pila.EstaVacia;

    /// <summary>Apila un evento con la fecha del reloj del sistema.</summary>
    public EventoAuditoria Registrar(CategoriaAuditoria categoria, string accion, string detalle,
        ResultadoAuditoria resultado = ResultadoAuditoria.Exitosa) =>
        RegistrarEn(_reloj.Ahora, categoria, accion, detalle, resultado);

    /// <summary>Apila un evento con una fecha explícita (siembra desde la bitácora persistida).</summary>
    public EventoAuditoria RegistrarEn(DateTime fecha, CategoriaAuditoria categoria, string accion, string detalle,
        ResultadoAuditoria resultado = ResultadoAuditoria.Exitosa)
    {
        EventoAuditoria evento = new EventoAuditoria(++_secuencia, fecha, categoria, accion, detalle, resultado);
        _pila.Apilar(evento);
        return evento;
    }

    /// <summary>El evento más reciente (tope), o null si no hay eventos.</summary>
    public EventoAuditoria? Ultimo() => _pila.EstaVacia ? null : _pila.VerTope();

    /// <summary>Los <paramref name="maximo"/> eventos más recientes, del tope hacia el fondo.</summary>
    public IEnumerable<EventoAuditoria> Recientes(int maximo = int.MaxValue)
    {
        Validar.Positivo(maximo, "maximo");
        int entregados = 0;
        foreach (EventoAuditoria evento in _pila)
        {
            if (entregados++ >= maximo)
            {
                yield break;
            }
            yield return evento;
        }
    }

    /// <summary>Eventos de una categoría (o rechazados), del más reciente al más antiguo.</summary>
    public ArregloDinamico<EventoAuditoria> Filtrar(CategoriaAuditoria? categoria, bool soloRechazados = false)
    {
        ArregloDinamico<EventoAuditoria> resultado = new ArregloDinamico<EventoAuditoria>();
        foreach (EventoAuditoria evento in _pila)
        {
            if ((categoria == null || evento.Categoria == categoria) && (!soloRechazados || evento.Resultado == ResultadoAuditoria.Rechazada))
            {
                resultado.Agregar(evento);
            }
        }
        return resultado;
    }

    /// <summary>Vacía la pila (solo al recargar la memoria completa desde SQLite).</summary>
    public void Limpiar()
    {
        _pila.Limpiar();
        _secuencia = 0;
    }

    /// <summary>Ejecuta la acción; si lanza una excepción de negocio, registra el rechazo y la vuelve a lanzar.</summary>
    internal T Auditar<T>(CategoriaAuditoria categoria, string accion, Func<T> trabajo, Func<T, string> detalle)
    {
        T resultado;
        try
        {
            resultado = trabajo();
        }
        catch (ElectroException ex)
        {
            Registrar(categoria, accion, ex.Message, ResultadoAuditoria.Rechazada);
            throw;
        }
        Registrar(categoria, accion, detalle(resultado));
        return resultado;
    }
}
