// Ruta: src/Electro.Core/Servicios/ServicioVentas.cs · Responsable: C
using System.Globalization;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Servicios;

/// <summary>
/// Caso de uso de ventas. Cada escritura: transacción en SQLite (DAO) → COMMIT → memoria.
/// Si el DAO lanza una excepción, la memoria no se toca.
/// </summary>
public sealed class ServicioVentas
{
    private readonly IRegistroVentasDao _ventas;
    private readonly IPedidoDao _pedidos;
    private readonly IClienteDao _clientes;
    private readonly IRedDao _red;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;
    private readonly BitacoraAuditoria _auditoria;

    public ServicioVentas(IRegistroVentasDao ventas, IPedidoDao pedidos, IClienteDao clientes, IRedDao red, EstadoMemoria memoria, IReloj reloj,
        BitacoraAuditoria? auditoria = null)
    {
        _auditoria = auditoria ?? new BitacoraAuditoria(Validar.NoNulo(reloj, "reloj"));
        _ventas = Validar.NoNulo(ventas, "ventas");
        _pedidos = Validar.NoNulo(pedidos, "pedidos");
        _clientes = Validar.NoNulo(clientes, "clientes");
        _red = Validar.NoNulo(red, "red");
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public ResultadoVenta RegistrarVenta(SolicitudVenta solicitud)
    {
        return _auditoria.Auditar(CategoriaAuditoria.Ventas, "Registrar venta", () =>
        {
            ResultadoVenta resultado = _ventas.RegistrarVenta(solicitud, _reloj.Ahora);
            _memoria.AplicarVenta(resultado);
            return resultado;
        }, r => $"Pedido {r.Pedido.Folio} · guía {r.Paquete.NumeroGuia}");
    }

    public ResultadoOperacion CancelarPedido(long idPedido, string motivo)
    {
        return _auditoria.Auditar(CategoriaAuditoria.Ventas, $"Cancelar pedido {idPedido}", () =>
        {
            ResultadoOperacion resultado = _ventas.CancelarPedido(idPedido, motivo, _reloj.Ahora);
            _memoria.AplicarOperacion(resultado);
            return resultado;
        }, r => $"{r.EstadoAnterior} → {r.EstadoNuevo} · motivo: {motivo}");
    }

    public ResultadoOperacion DevolverPedido(long idPedido, string motivo)
    {
        return _auditoria.Auditar(CategoriaAuditoria.Ventas, $"Devolver pedido {idPedido}", () =>
        {
            ResultadoOperacion resultado = _ventas.DevolverPedido(idPedido, motivo, _reloj.Ahora);
            _memoria.AplicarOperacion(resultado);
            return resultado;
        }, r => $"{r.EstadoAnterior} → {r.EstadoNuevo} · motivo: {motivo}");
    }

    public Pedido ObtenerPedido(long idPedido) =>
        _pedidos.ObtenerPorId(idPedido) ?? throw new EntidadNoEncontradaException("pedido", idPedido.ToString(CultureInfo.InvariantCulture));

    public ArregloDinamico<ResumenPedido> Pedidos(EstadoPedido? estado) => _pedidos.ObtenerResumenes(estado);

    public ArregloDinamico<HistorialEstadoPedido> Historial(long idPedido) => _pedidos.ObtenerHistorial(idPedido);

    public ArregloDinamico<Cliente> Clientes() => _clientes.ObtenerTodos();

    public ArregloDinamico<Almacen> Almacenes() => _red.ObtenerAlmacenes();
}
