// Ruta: src/Electro.Core/Servicios/ServicioDespacho.cs · Responsable: B
using System.Collections.Generic;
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

    public ServicioDespacho(IRegistroVentasDao ventas, EstadoMemoria memoria, IReloj reloj)
    {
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
        ResultadoReasignacion resultado = _ventas.ReasignarEnvio(idEnvio, idVehiculoNuevo, _reloj.Ahora);
        _memoria.AplicarReasignacion(resultado);
        return resultado;
    }

    public ResultadoOperacion MarcarEnRuta(long idPedido) => Avanzar(idPedido, EstadoPedido.EnRuta);

    public ResultadoOperacion MarcarEntregado(long idPedido) => Avanzar(idPedido, EstadoPedido.Entregado);

    public IEnumerable<Vehiculo> Vehiculos() => _memoria.Flota;

    private ResultadoOperacion Avanzar(long idPedido, EstadoPedido nuevo)
    {
        ResultadoOperacion resultado = _ventas.AvanzarEstado(idPedido, nuevo, _reloj.Ahora);
        if (!resultado.SinCambios)
        {
            _memoria.AplicarOperacion(resultado);
        }
        return resultado;
    }
}
