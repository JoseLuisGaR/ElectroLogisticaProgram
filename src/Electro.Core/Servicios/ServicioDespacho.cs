// Ruta: src/Electro.Core/Servicios/ServicioDespacho.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Servicios;

/// <summary>Consulta de la cola priorizada, reasignación de envíos y avance de entregas.</summary>
public sealed class ServicioDespacho
{
    private readonly IRegistroVentasDao _ventas;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;
    private readonly BitacoraAuditoria _auditoria;

    public ServicioDespacho(IRegistroVentasDao ventas, EstadoMemoria memoria, IReloj reloj, BitacoraAuditoria? auditoria = null)
    {
        _auditoria = auditoria ?? new BitacoraAuditoria(Validar.NoNulo(reloj, "reloj"));
        _ventas = Validar.NoNulo(ventas, "ventas");
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public int Pendientes => _memoria.Cola.Cantidad;

    public ResumenPedido? VerSiguiente() => _memoria.Cola.EstaVacia ? null : _memoria.Cola.VerSiguiente();

    /// <summary>Copia ordenada; la cola no cambia. O(n log n).</summary>
    public ResumenPedido[] PendientesPorPrioridad() => _memoria.Cola.EnOrdenDePrioridad();

    public ResultadoReasignacion ReasignarEnvio(long idEnvio, long idVehiculoNuevo)
    {
        return _auditoria.Auditar(CategoriaAuditoria.Despacho, $"Reasignar envío {idEnvio} al vehículo {idVehiculoNuevo}", () =>
        {
            ResultadoReasignacion resultado = _ventas.ReasignarEnvio(idEnvio, idVehiculoNuevo, _reloj.Ahora);
            _memoria.AplicarReasignacion(resultado);
            return resultado;
        }, r => $"vehículo {r.IdVehiculoAnterior} → {r.IdVehiculoNuevo}");
    }

    public ResultadoOperacion MarcarEnRuta(long idPedido) => Avanzar(idPedido, EstadoPedido.EnRuta);

    public ResultadoOperacion MarcarEntregado(long idPedido) => Avanzar(idPedido, EstadoPedido.Entregado);

    public IEnumerable<Vehiculo> Vehiculos() => _memoria.Flota;

    private ResultadoOperacion Avanzar(long idPedido, EstadoPedido nuevo)
    {
        return _auditoria.Auditar(CategoriaAuditoria.Despacho, $"Pedido {idPedido} a {nuevo}", () =>
        {
            ResultadoOperacion resultado = _ventas.AvanzarEstado(idPedido, nuevo, _reloj.Ahora);
            if (!resultado.SinCambios)
            {
                _memoria.AplicarOperacion(resultado);
            }
            return resultado;
        }, r => r.SinCambios ? "sin cambios" : $"{r.EstadoAnterior} → {r.EstadoNuevo}");
    }
}
