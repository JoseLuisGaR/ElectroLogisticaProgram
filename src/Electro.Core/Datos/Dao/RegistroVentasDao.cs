// Ruta: src/Electro.Core/Datos/Dao/RegistroVentasDao.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>
/// DAO transaccional de ventas (Fase 3, C). Cada método público es UNA transacción completa:
/// BEGIN IMMEDIATE → validaciones y escrituras en varias tablas → bitácora → COMMIT.
/// Ante cualquier excepción, EjecutorTransaccional hace ROLLBACK y nada queda a medias.
/// </summary>
/// <remarks>
/// Operaciones inversas de la pila de deshacer (<see cref="Revertir"/>), cada una en su propia
/// transacción que además marca la fila de bitácora como REVERTIDA (LIFO verificado en la base):
/// VENTA → cancela y devuelve stock; CANCELACION → vuelve a descontar stock y restaura el estado;
/// DEVOLUCION → vuelve a ENTREGADO; REASIGNACION → reactiva la asignación anterior.
/// </remarks>
public sealed class RegistroVentasDao : IRegistroVentasDao
{
    private readonly EjecutorTransaccional _ejecutor;
    private readonly IClienteDao _clientes;
    private readonly IInventarioDao _inventario;
    private readonly IPedidoDao _pedidos;
    private readonly IEnvioDao _envios;
    private readonly IFlotaDao _flota;
    private readonly IBitacoraDao _bitacora;

    public RegistroVentasDao(IFabricaConexiones fabrica)
    {
        Validar.NoNulo(fabrica, "fabrica");
        _ejecutor = new EjecutorTransaccional(fabrica);
        _clientes = new ClienteDao(fabrica);
        _inventario = new InventarioDao(fabrica);
        _pedidos = new PedidoDao(fabrica);
        _envios = new EnvioDao(fabrica);
        _flota = new FlotaDao(fabrica);
        _bitacora = new BitacoraDao(fabrica);
    }

    // ───────────────────────────── Venta ─────────────────────────────

    public ResultadoVenta RegistrarVenta(SolicitudVenta solicitud, DateTime fecha)
    {
        Validar.NoNulo(solicitud, "solicitud");
        solicitud.Validar();
        return _ejecutor.Ejecutar((c, t) =>
        {
            Cliente cliente = _clientes.ObtenerPorId(c, t, solicitud.IdCliente)
                ?? throw new EntidadNoEncontradaException("cliente", Texto(solicitud.IdCliente));
            if (AyudanteSql.Entero(c, t, "SELECT COUNT(*) FROM almacenes WHERE id_almacen = @a;", ("@a", solicitud.IdAlmacen)) == 0)
            {
                throw new EntidadNoEncontradaException("almacén", Texto(solicitud.IdAlmacen));
            }
            long nodoDestino = solicitud.IdNodoEntrega ?? cliente.IdNodoDomicilio;
            if (AyudanteSql.Entero(c, t, "SELECT COUNT(*) FROM nodos_red WHERE id_nodo = @n;", ("@n", nodoDestino)) == 0)
            {
                throw new EntidadNoEncontradaException("nodo de entrega", Texto(nodoDestino));
            }

            long idPedido = _pedidos.Insertar(c, t, solicitud.IdCliente, solicitud.IdAlmacen, fecha,
                solicitud.Urgencia, solicitud.TipoEntrega, out _);

            LineaCarga[] lineasCarga = new LineaCarga[solicitud.CantidadRenglones];
            for (int i = 0; i < solicitud.CantidadRenglones; i++)
            {
                RenglonSolicitud renglon = solicitud.RenglonEn(i);
                LineaPedido linea = LineaConPrecioVigente(c, t, renglon);
                _inventario.Descontar(c, t, solicitud.IdAlmacen, linea.IdElectrodomestico, linea.Sku, linea.Cantidad);
                _pedidos.InsertarLinea(c, t, idPedido, linea);
                lineasCarga[i] = new LineaCarga { IdElectrodomestico = linea.IdElectrodomestico, Sku = linea.Sku, Cantidad = linea.Cantidad };
            }

            long idEnvio = _envios.Insertar(c, t, idPedido, nodoDestino, fecha, out string guia);
            string json = SerializadorCargas.Serializar(new CargaVenta
            {
                IdPedido = idPedido,
                IdEnvio = idEnvio,
                NumeroGuia = guia,
                IdAlmacen = solicitud.IdAlmacen,
                Lineas = lineasCarga
            });
            long idOperacion = _bitacora.Registrar(c, t, TipoOperacion.Venta, json, fecha);

            Pedido pedido = _pedidos.ObtenerPorId(c, t, idPedido)!;
            return new ResultadoVenta
            {
                IdOperacion = idOperacion,
                Pedido = pedido,
                Resumen = pedido.ARResumen(),
                Paquete = _envios.ObtenerPorId(c, t, idEnvio),
                Operacion = new OperacionRegistrada(idOperacion, TipoOperacion.Venta, json, fecha)
            };
        });
    }

    // ───────────────────────────── Cancelación ───────────────────────

    public ResultadoOperacion CancelarPedido(long idPedido, string motivo, DateTime fecha)
    {
        string razon = Validar.TextoNoVacio(motivo, "motivo");
        return _ejecutor.Ejecutar((c, t) =>
        {
            Pedido pedido = PedidoExistente(c, t, idPedido);
            if (pedido.Estado != EstadoPedido.Pendiente && pedido.Estado != EstadoPedido.Asignado)
            {
                throw new DatosInvalidosException("estado",
                    $"solo se cancelan pedidos pendientes o asignados; {pedido.Folio} está {ConversorValores.ATexto(pedido.Estado)}.");
            }
            Paquete paquete = _envios.ObtenerPorPedido(c, t, idPedido)!;
            ReponerLineas(c, t, pedido);
            AsignacionVigente? asignacion = _flota.ObtenerAsignacionVigente(c, t, paquete.IdEnvio);
            if (asignacion != null)
            {
                _flota.AnularAsignacion(c, t, asignacion.IdAsignacion);
            }
            _pedidos.CambiarEstado(c, t, idPedido, pedido.Estado, EstadoPedido.Cancelado, "Cancelación: " + razon, fecha);
            _envios.CambiarEstado(c, t, paquete.IdEnvio, EstadoEnvio.Cancelado);

            string json = SerializadorCargas.Serializar(new CargaCancelacion
            {
                IdPedido = idPedido,
                IdEnvio = paquete.IdEnvio,
                NumeroGuia = paquete.NumeroGuia,
                IdAlmacen = pedido.IdAlmacenOrigen,
                EstadoAnterior = pedido.Estado,
                IdAsignacionAnulada = asignacion?.IdAsignacion,
                Lineas = LineasCarga(pedido)
            });
            long idOperacion = _bitacora.Registrar(c, t, TipoOperacion.Cancelacion, json, fecha);

            AccionMemoria acciones = AccionMemoria.QuitarGuia;
            if (pedido.Estado == EstadoPedido.Pendiente)
            {
                acciones |= AccionMemoria.QuitarDeCola;
            }
            if (asignacion != null)
            {
                acciones |= AccionMemoria.LiberarCargaVehiculo;
            }
            return new ResultadoOperacion
            {
                IdOperacion = idOperacion,
                Resumen = pedido.ARResumen(),
                Paquete = _envios.ObtenerPorId(c, t, paquete.IdEnvio),
                EstadoAnterior = pedido.Estado,
                EstadoNuevo = EstadoPedido.Cancelado,
                IdVehiculoLiberado = asignacion?.IdVehiculo,
                Acciones = acciones,
                Operacion = new OperacionRegistrada(idOperacion, TipoOperacion.Cancelacion, json, fecha)
            };
        });
    }

    // ───────────────────────────── Devolución ────────────────────────

    public ResultadoOperacion DevolverPedido(long idPedido, string motivo, DateTime fecha)
    {
        string razon = Validar.TextoNoVacio(motivo, "motivo");
        return _ejecutor.Ejecutar((c, t) =>
        {
            Pedido pedido = PedidoExistente(c, t, idPedido);
            if (pedido.Estado != EstadoPedido.Entregado)
            {
                throw new DatosInvalidosException("estado",
                    $"solo se devuelven pedidos entregados; {pedido.Folio} está {ConversorValores.ATexto(pedido.Estado)}.");
            }
            Paquete paquete = _envios.ObtenerPorPedido(c, t, idPedido)!;
            ReponerLineas(c, t, pedido);
            _pedidos.CambiarEstado(c, t, idPedido, EstadoPedido.Entregado, EstadoPedido.Devuelto, "Devolución: " + razon, fecha);
            _envios.CambiarEstado(c, t, paquete.IdEnvio, EstadoEnvio.Devuelto);

            string json = SerializadorCargas.Serializar(new CargaDevolucion
            {
                IdPedido = idPedido,
                IdEnvio = paquete.IdEnvio,
                IdAlmacen = pedido.IdAlmacenOrigen,
                Lineas = LineasCarga(pedido)
            });
            long idOperacion = _bitacora.Registrar(c, t, TipoOperacion.Devolucion, json, fecha);
            return new ResultadoOperacion
            {
                IdOperacion = idOperacion,
                Resumen = pedido.ARResumen(),
                Paquete = _envios.ObtenerPorId(c, t, paquete.IdEnvio),
                EstadoAnterior = EstadoPedido.Entregado,
                EstadoNuevo = EstadoPedido.Devuelto,
                Acciones = AccionMemoria.ActualizarEstadoGuia,
                Operacion = new OperacionRegistrada(idOperacion, TipoOperacion.Devolucion, json, fecha)
            };
        });
    }

    // ───────────────────────────── Reasignación ──────────────────────

    public ResultadoReasignacion ReasignarEnvio(long idEnvio, long idVehiculoNuevo, DateTime fecha)
    {
        return _ejecutor.Ejecutar((c, t) =>
        {
            Paquete paquete = _envios.ObtenerPorId(c, t, idEnvio);
            if (paquete.Estado != EstadoEnvio.Preparacion)
            {
                throw new DatosInvalidosException("envio", $"solo se reasignan envíos en preparación; {paquete.NumeroGuia} está {ConversorValores.ATexto(paquete.Estado)}.");
            }
            AsignacionVigente anterior = _flota.ObtenerAsignacionVigente(c, t, idEnvio)
                ?? throw new DatosInvalidosException("envio", $"el envío {paquete.NumeroGuia} no tiene vehículo asignado; use la asignación por lote.");
            if (anterior.IdVehiculo == idVehiculoNuevo)
            {
                throw new DatosInvalidosException("vehiculo", "el envío ya está asignado a ese vehículo.");
            }
            ValidarCapacidad(c, t, idVehiculoNuevo, paquete.VolumenM3, paquete.PesoKg);

            _flota.AnularAsignacion(c, t, anterior.IdAsignacion);
            long idNueva = _flota.InsertarAsignacion(c, t, idEnvio, idVehiculoNuevo, fecha);
            string json = SerializadorCargas.Serializar(new CargaReasignacion
            {
                IdEnvio = idEnvio,
                IdAsignacionAnterior = anterior.IdAsignacion,
                IdAsignacionNueva = idNueva,
                IdVehiculoAnterior = anterior.IdVehiculo,
                IdVehiculoNuevo = idVehiculoNuevo
            });
            long idOperacion = _bitacora.Registrar(c, t, TipoOperacion.Reasignacion, json, fecha);
            return new ResultadoReasignacion
            {
                IdOperacion = idOperacion,
                IdEnvio = idEnvio,
                IdVehiculoAnterior = anterior.IdVehiculo,
                IdVehiculoNuevo = idVehiculoNuevo,
                VolumenM3 = paquete.VolumenM3,
                PesoKg = paquete.PesoKg,
                Operacion = new OperacionRegistrada(idOperacion, TipoOperacion.Reasignacion, json, fecha)
            };
        });
    }

    // ───────────────────────────── Avance de estado ─────────────────

    /// <remarks>
    /// Solo ASIGNADO → EN_RUTA y EN_RUTA → ENTREGADO (Figura 1). Pedir el estado que el pedido ya
    /// tiene (por ejemplo, entregar dos veces) no escribe nada y devuelve <c>SinCambios = true</c>
    /// sin acciones de memoria, para no descargar el vehículo dos veces. Al entregar se anula la
    /// asignación vigente en la misma transacción, igual que al cancelar.
    /// </remarks>
    public ResultadoOperacion AvanzarEstado(long idPedido, EstadoPedido nuevo, DateTime fecha)
    {
        return _ejecutor.Ejecutar((c, t) =>
        {
            Pedido pedido = PedidoExistente(c, t, idPedido);
            Paquete paquete = _envios.ObtenerPorPedido(c, t, idPedido)!;
            if (pedido.Estado == nuevo && (nuevo == EstadoPedido.EnRuta || nuevo == EstadoPedido.Entregado))
            {
                return new ResultadoOperacion
                {
                    Resumen = pedido.ARResumen(),
                    Paquete = paquete,
                    EstadoAnterior = pedido.Estado,
                    EstadoNuevo = nuevo,
                    Acciones = AccionMemoria.Ninguna,
                    SinCambios = true
                };
            }
            EstadoEnvio estadoEnvio;
            AccionMemoria acciones = AccionMemoria.ActualizarEstadoGuia;
            long? vehiculoLiberado = null;
            if (pedido.Estado == EstadoPedido.Asignado && nuevo == EstadoPedido.EnRuta)
            {
                estadoEnvio = EstadoEnvio.EnTransito;
            }
            else if (pedido.Estado == EstadoPedido.EnRuta && nuevo == EstadoPedido.Entregado)
            {
                estadoEnvio = EstadoEnvio.Entregado;
                AsignacionVigente? asignacion = _flota.ObtenerAsignacionVigente(c, t, paquete.IdEnvio);
                if (asignacion != null)
                {
                    _flota.AnularAsignacion(c, t, asignacion.IdAsignacion);
                    vehiculoLiberado = asignacion.IdVehiculo;
                    acciones |= AccionMemoria.LiberarCargaVehiculo;
                }
            }
            else
            {
                throw new DatosInvalidosException("estado",
                    $"transición no permitida: {ConversorValores.ATexto(pedido.Estado)} → {ConversorValores.ATexto(nuevo)}.");
            }
            string motivo = nuevo == EstadoPedido.EnRuta ? "Salida del vehículo" : "Entrega confirmada";
            _pedidos.CambiarEstado(c, t, idPedido, pedido.Estado, nuevo, motivo, fecha);
            _envios.CambiarEstado(c, t, paquete.IdEnvio, estadoEnvio);
            return new ResultadoOperacion
            {
                Resumen = pedido.ARResumen(),
                Paquete = _envios.ObtenerPorId(c, t, paquete.IdEnvio),
                EstadoAnterior = pedido.Estado,
                EstadoNuevo = nuevo,
                IdVehiculoLiberado = vehiculoLiberado,
                Acciones = acciones
            };
        });
    }

    // ───────────────────────────── Operaciones inversas ──────────────

    public ResultadoReversion Revertir(OperacionRegistrada operacion, DateTime fecha)
    {
        Validar.NoNulo(operacion, "operacion");
        return _ejecutor.Ejecutar((c, t) =>
        {
            ResultadoReversion resultado = operacion.Tipo switch
            {
                TipoOperacion.Venta => RevertirVenta(c, t, operacion, fecha),
                TipoOperacion.Cancelacion => RevertirCancelacion(c, t, operacion, fecha),
                TipoOperacion.Devolucion => RevertirDevolucion(c, t, operacion, fecha),
                TipoOperacion.Reasignacion => RevertirReasignacion(c, t, operacion),
                _ => throw new OperacionNoReversibleException($"Tipo de operación desconocido: {operacion.Tipo}.")
            };
            _bitacora.MarcarRevertida(c, t, operacion.IdOperacion, fecha);
            return resultado;
        });
    }

    private ResultadoReversion RevertirVenta(SqliteConnection c, SqliteTransaction t, OperacionRegistrada op, DateTime fecha)
    {
        CargaVenta carga = SerializadorCargas.Deserializar<CargaVenta>(op.CargaUtilJson);
        Pedido pedido = PedidoExistente(c, t, carga.IdPedido);
        if (pedido.Estado != EstadoPedido.Pendiente && pedido.Estado != EstadoPedido.Asignado)
        {
            throw new OperacionNoReversibleException(
                $"No se puede deshacer la venta de {pedido.Folio}: el pedido ya está {ConversorValores.ATexto(pedido.Estado)}.");
        }
        foreach (LineaCarga linea in carga.Lineas)
        {
            _inventario.Reponer(c, t, carga.IdAlmacen, linea.IdElectrodomestico, linea.Cantidad);
        }
        AsignacionVigente? asignacion = _flota.ObtenerAsignacionVigente(c, t, carga.IdEnvio);
        if (asignacion != null)
        {
            _flota.AnularAsignacion(c, t, asignacion.IdAsignacion);
        }
        _pedidos.CambiarEstado(c, t, carga.IdPedido, pedido.Estado, EstadoPedido.Cancelado, "Deshacer venta", fecha);
        _envios.CambiarEstado(c, t, carga.IdEnvio, EstadoEnvio.Cancelado);

        AccionMemoria acciones = AccionMemoria.QuitarGuia;
        if (pedido.Estado == EstadoPedido.Pendiente)
        {
            acciones |= AccionMemoria.QuitarDeCola;
        }
        if (asignacion != null)
        {
            acciones |= AccionMemoria.LiberarCargaVehiculo;
        }
        Paquete paquete = _envios.ObtenerPorId(c, t, carga.IdEnvio);
        return new ResultadoReversion
        {
            Operacion = op,
            Resumen = pedido.ARResumen(),
            Paquete = paquete,
            IdVehiculoOrigen = asignacion?.IdVehiculo,
            VolumenM3 = paquete.VolumenM3,
            PesoKg = paquete.PesoKg,
            Acciones = acciones,
            Descripcion = $"Se deshizo la venta {pedido.Folio}: stock devuelto y pedido cancelado."
        };
    }

    private ResultadoReversion RevertirCancelacion(SqliteConnection c, SqliteTransaction t, OperacionRegistrada op, DateTime fecha)
    {
        CargaCancelacion carga = SerializadorCargas.Deserializar<CargaCancelacion>(op.CargaUtilJson);
        Pedido pedido = PedidoExistente(c, t, carga.IdPedido);
        if (pedido.Estado != EstadoPedido.Cancelado)
        {
            throw new OperacionNoReversibleException($"El pedido {pedido.Folio} ya no está cancelado.");
        }
        foreach (LineaCarga linea in carga.Lineas)
        {
            _inventario.Descontar(c, t, carga.IdAlmacen, linea.IdElectrodomestico, linea.Sku, linea.Cantidad);
        }
        long? vehiculo = null;
        if (carga.IdAsignacionAnulada.HasValue)
        {
            _flota.ReactivarAsignacion(c, t, carga.IdAsignacionAnulada.Value);
            vehiculo = AyudanteSql.Entero(c, t, "SELECT id_vehiculo FROM asignaciones_envio WHERE id_asignacion = @a;",
                ("@a", carga.IdAsignacionAnulada.Value));
        }
        _envios.CambiarEstado(c, t, carga.IdEnvio, EstadoEnvio.Preparacion);
        _pedidos.CambiarEstado(c, t, carga.IdPedido, EstadoPedido.Cancelado, carga.EstadoAnterior, "Deshacer cancelación", fecha);

        AccionMemoria acciones = AccionMemoria.ReinsertarGuia;
        if (carga.EstadoAnterior == EstadoPedido.Pendiente)
        {
            acciones |= AccionMemoria.ReinsertarEnCola;
        }
        if (vehiculo.HasValue)
        {
            acciones |= AccionMemoria.RestaurarCargaVehiculo;
        }
        Paquete paquete = _envios.ObtenerPorId(c, t, carga.IdEnvio);
        return new ResultadoReversion
        {
            Operacion = op,
            Resumen = _pedidos.ObtenerResumen(c, t, carga.IdPedido),
            Paquete = paquete,
            IdVehiculoDestino = vehiculo,
            VolumenM3 = paquete.VolumenM3,
            PesoKg = paquete.PesoKg,
            Acciones = acciones,
            Descripcion = $"Se deshizo la cancelación de {pedido.Folio}: el pedido vuelve a {ConversorValores.ATexto(carga.EstadoAnterior)}."
        };
    }

    private ResultadoReversion RevertirDevolucion(SqliteConnection c, SqliteTransaction t, OperacionRegistrada op, DateTime fecha)
    {
        CargaDevolucion carga = SerializadorCargas.Deserializar<CargaDevolucion>(op.CargaUtilJson);
        Pedido pedido = PedidoExistente(c, t, carga.IdPedido);
        if (pedido.Estado != EstadoPedido.Devuelto)
        {
            throw new OperacionNoReversibleException($"El pedido {pedido.Folio} ya no está devuelto.");
        }
        foreach (LineaCarga linea in carga.Lineas)
        {
            _inventario.Descontar(c, t, carga.IdAlmacen, linea.IdElectrodomestico, linea.Sku, linea.Cantidad);
        }
        _pedidos.CambiarEstado(c, t, carga.IdPedido, EstadoPedido.Devuelto, EstadoPedido.Entregado, "Deshacer devolución", fecha);
        _envios.CambiarEstado(c, t, carga.IdEnvio, EstadoEnvio.Entregado);
        Paquete paquete = _envios.ObtenerPorId(c, t, carga.IdEnvio);
        return new ResultadoReversion
        {
            Operacion = op,
            Resumen = pedido.ARResumen(),
            Paquete = paquete,
            Acciones = AccionMemoria.ActualizarEstadoGuia,
            Descripcion = $"Se deshizo la devolución de {pedido.Folio}: el pedido vuelve a ENTREGADO."
        };
    }

    private ResultadoReversion RevertirReasignacion(SqliteConnection c, SqliteTransaction t, OperacionRegistrada op)
    {
        CargaReasignacion carga = SerializadorCargas.Deserializar<CargaReasignacion>(op.CargaUtilJson);
        Paquete paquete = _envios.ObtenerPorId(c, t, carga.IdEnvio);
        AsignacionVigente? vigente = _flota.ObtenerAsignacionVigente(c, t, carga.IdEnvio);
        if (paquete.Estado != EstadoEnvio.Preparacion || vigente == null || vigente.IdAsignacion != carga.IdAsignacionNueva)
        {
            throw new OperacionNoReversibleException(
                $"No se puede deshacer la reasignación del envío {paquete.NumeroGuia}: su asignación cambió o ya salió.");
        }
        _flota.AnularAsignacion(c, t, carga.IdAsignacionNueva);
        ValidarCapacidad(c, t, carga.IdVehiculoAnterior, paquete.VolumenM3, paquete.PesoKg);
        _flota.ReactivarAsignacion(c, t, carga.IdAsignacionAnterior);
        return new ResultadoReversion
        {
            Operacion = op,
            Paquete = paquete,
            IdVehiculoOrigen = carga.IdVehiculoNuevo,
            IdVehiculoDestino = carga.IdVehiculoAnterior,
            VolumenM3 = paquete.VolumenM3,
            PesoKg = paquete.PesoKg,
            Acciones = AccionMemoria.MoverCargaVehiculo,
            Descripcion = $"Se deshizo la reasignación del envío {paquete.NumeroGuia}: vuelve al vehículo {carga.IdVehiculoAnterior}."
        };
    }

    // ───────────────────────────── Auxiliares ────────────────────────

    private LineaPedido LineaConPrecioVigente(SqliteConnection c, SqliteTransaction t, RenglonSolicitud renglon)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t,
            "SELECT id_electrodomestico, sku, precio_centavos, peso_kg, volumen_m3, activo FROM v_catalogo WHERE sku = @sku;",
            ("@sku", renglon.Sku));
        using SqliteDataReader lector = comando.ExecuteReader();
        if (!lector.Read())
        {
            throw new EntidadNoEncontradaException("electrodoméstico", renglon.Sku);
        }
        if (lector.GetInt64(5) == 0)
        {
            throw new DatosInvalidosException("sku", $"el producto {renglon.Sku} está dado de baja.");
        }
        return new LineaPedido(lector.GetInt64(0), lector.GetString(1), renglon.Cantidad,
            ConversorValores.DesdeCentavos(lector.GetInt64(2)), lector.GetDouble(3), lector.GetDouble(4));
    }

    private Pedido PedidoExistente(SqliteConnection c, SqliteTransaction t, long idPedido) =>
        _pedidos.ObtenerPorId(c, t, idPedido) ?? throw new EntidadNoEncontradaException("pedido", Texto(idPedido));

    private void ReponerLineas(SqliteConnection c, SqliteTransaction t, Pedido pedido)
    {
        foreach (LineaPedido linea in pedido.Lineas())
        {
            _inventario.Reponer(c, t, pedido.IdAlmacenOrigen, linea.IdElectrodomestico, linea.Cantidad);
        }
    }

    private void ValidarCapacidad(SqliteConnection c, SqliteTransaction t, long idVehiculo, double volumen, double peso)
    {
        Vehiculo vehiculo = _flota.ObtenerVehiculo(c, t, idVehiculo)
            ?? throw new EntidadNoEncontradaException("vehículo activo", Texto(idVehiculo));
        (double volumenUsado, double pesoUsado) = _flota.CargaActual(c, t, idVehiculo);
        double volumenLibre = vehiculo.CapacidadVolumenM3 - volumenUsado;
        double pesoLibre = vehiculo.CapacidadPesoKg - pesoUsado;
        if (volumen > volumenLibre + Vehiculo.Tolerancia || peso > pesoLibre + Vehiculo.Tolerancia)
        {
            throw new DatosInvalidosException("vehiculo",
                string.Format(CultureInfo.InvariantCulture, "{0} no tiene capacidad: libre {1:F3} m³ / {2:F1} kg; se requieren {3:F3} m³ / {4:F1} kg.",
                    vehiculo.Placa, volumenLibre, pesoLibre, volumen, peso));
        }
    }

    private static LineaCarga[] LineasCarga(Pedido pedido)
    {
        LineaCarga[] lineas = new LineaCarga[pedido.CantidadLineas];
        for (int i = 0; i < lineas.Length; i++)
        {
            LineaPedido linea = pedido.LineaEn(i);
            lineas[i] = new LineaCarga { IdElectrodomestico = linea.IdElectrodomestico, Sku = linea.Sku, Cantidad = linea.Cantidad };
        }
        return lineas;
    }

    private static string Texto(long valor) => valor.ToString(CultureInfo.InvariantCulture);
}
