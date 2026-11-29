// Ruta: src/Electro.Core/Datos/Dao/PedidoDao.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public sealed class PedidoDao : IPedidoDao
{
    /// <summary>Columnas de v_resumen_pedidos en el orden que espera <see cref="LeerResumen"/>.</summary>
    internal const string ColumnasResumen =
        "id_pedido, folio, total_centavos, peso_kg, volumen_m3, codigo_postal, urgencia, tipo_entrega, fecha_creacion, id_nodo_destino";

    private readonly IFabricaConexiones _fabrica;

    public PedidoDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public Pedido? ObtenerPorId(long idPedido)
    {
        using SqliteConnection conexion = _fabrica.Abrir();
        return ObtenerPorId(conexion, null, idPedido);
    }

    public Pedido? ObtenerPorId(SqliteConnection c, SqliteTransaction? t, long idPedido)
    {
        Pedido pedido;
        using (SqliteCommand comando = AyudanteSql.Crear(c, t,
            "SELECT p.id_pedido, p.folio, p.id_cliente, p.id_almacen_origen, p.fecha_creacion, p.estado, p.urgencia, " +
            "p.tipo_entrega, en.id_nodo_destino, n.codigo_postal " +
            "FROM pedidos p JOIN envios en ON en.id_pedido = p.id_pedido JOIN nodos_red n ON n.id_nodo = en.id_nodo_destino " +
            "WHERE p.id_pedido = @id;", ("@id", idPedido)))
        using (SqliteDataReader lector = comando.ExecuteReader())
        {
            if (!lector.Read())
            {
                return null;
            }
            pedido = new Pedido(lector.GetInt64(0), lector.GetString(1), lector.GetInt64(2), lector.GetInt64(3),
                ConversorValores.FechaDesde(lector.GetString(4)), ConversorValores.EstadoPedidoDesde(lector.GetString(5)),
                lector.GetInt32(6), ConversorValores.TipoEntregaDesde(lector.GetString(7)), lector.GetInt64(8), lector.GetString(9));
        }

        using SqliteCommand lineas = AyudanteSql.Crear(c, t,
            "SELECT d.id_electrodomestico, e.sku, d.cantidad, d.precio_unitario_centavos, e.peso_kg, e.volumen_m3 " +
            "FROM detalle_pedido d JOIN electrodomesticos e ON e.id_electrodomestico = d.id_electrodomestico " +
            "WHERE d.id_pedido = @id ORDER BY e.sku;", ("@id", idPedido));
        using SqliteDataReader lectorLineas = lineas.ExecuteReader();
        while (lectorLineas.Read())
        {
            pedido.AgregarLinea(new LineaPedido(lectorLineas.GetInt64(0), lectorLineas.GetString(1), lectorLineas.GetInt32(2),
                ConversorValores.DesdeCentavos(lectorLineas.GetInt64(3)), lectorLineas.GetDouble(4), lectorLineas.GetDouble(5)));
        }
        return pedido;
    }

    public ResumenPedido ObtenerResumen(SqliteConnection c, SqliteTransaction? t, long idPedido)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t,
            $"SELECT {ColumnasResumen} FROM v_resumen_pedidos WHERE id_pedido = @id;", ("@id", idPedido));
        using SqliteDataReader lector = comando.ExecuteReader();
        if (!lector.Read())
        {
            throw new EntidadNoEncontradaException("pedido", idPedido.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        return LeerResumen(lector);
    }

    public ArregloDinamico<ResumenPedido> ObtenerPendientesDespacho()
    {
        return LeerResumenes($"SELECT {ColumnasResumen} FROM v_pedidos_pendientes ORDER BY id_pedido;");
    }

    public ArregloDinamico<ResumenPedido> ObtenerResumenes(EstadoPedido? estado)
    {
        return LeerResumenes(
            $"SELECT {ColumnasResumen} FROM v_resumen_pedidos WHERE @estado IS NULL OR estado = @estado ORDER BY id_pedido DESC;",
            ("@estado", estado.HasValue ? ConversorValores.ATexto(estado.Value) : null));
    }

    public ArregloDinamico<HistorialEstadoPedido> ObtenerHistorial(long idPedido)
    {
        ArregloDinamico<HistorialEstadoPedido> historial = new ArregloDinamico<HistorialEstadoPedido>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_historial_estado, estado_anterior, estado_nuevo, fecha, motivo FROM historial_estados_pedido " +
            "WHERE id_pedido = @id ORDER BY fecha, id_historial_estado;", ("@id", idPedido));
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            string? anterior = AyudanteSql.TextoONulo(lector, 1);
            historial.Agregar(new HistorialEstadoPedido
            {
                IdHistorial = lector.GetInt64(0),
                Anterior = anterior == null ? null : ConversorValores.EstadoPedidoDesde(anterior),
                Nuevo = ConversorValores.EstadoPedidoDesde(lector.GetString(2)),
                Fecha = ConversorValores.FechaDesde(lector.GetString(3)),
                Motivo = lector.GetString(4)
            });
        }
        return historial;
    }

    public EstadoPedido ObtenerEstado(SqliteConnection c, SqliteTransaction t, long idPedido)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t, "SELECT estado FROM pedidos WHERE id_pedido = @id;", ("@id", idPedido));
        object? valor = comando.ExecuteScalar();
        if (valor is not string texto)
        {
            throw new EntidadNoEncontradaException("pedido", idPedido.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        return ConversorValores.EstadoPedidoDesde(texto);
    }

    public long Insertar(SqliteConnection c, SqliteTransaction t, long idCliente, long idAlmacen, DateTime fecha,
        int urgencia, TipoEntrega tipo, out string folio)
    {
        long id = AyudanteSql.SiguienteId(c, t, "pedidos", "id_pedido");
        folio = GeneradorFolios.FolioPedido(id);
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO pedidos (id_pedido, folio, id_cliente, id_almacen_origen, fecha_creacion, estado, urgencia, tipo_entrega) " +
            "VALUES (@id, @folio, @cliente, @almacen, @fecha, 'PENDIENTE', @urgencia, @tipo);",
            ("@id", id), ("@folio", folio), ("@cliente", idCliente), ("@almacen", idAlmacen),
            ("@fecha", ConversorValores.FechaATexto(fecha)), ("@urgencia", urgencia), ("@tipo", ConversorValores.ATexto(tipo)));
        InsertarHistorial(c, t, id, null, EstadoPedido.Pendiente, "Venta registrada", fecha);
        return id;
    }

    public void InsertarLinea(SqliteConnection c, SqliteTransaction t, long idPedido, LineaPedido linea)
    {
        Validar.NoNulo(linea, "linea");
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO detalle_pedido (id_pedido, id_electrodomestico, cantidad, precio_unitario_centavos) VALUES (@p, @e, @c, @precio);",
            ("@p", idPedido), ("@e", linea.IdElectrodomestico), ("@c", linea.Cantidad),
            ("@precio", ConversorValores.ACentavos(linea.PrecioUnitario)));
    }

    public void CambiarEstado(SqliteConnection c, SqliteTransaction t, long idPedido, EstadoPedido? esperado,
        EstadoPedido nuevo, string motivo, DateTime fecha)
    {
        EstadoPedido actual = ObtenerEstado(c, t, idPedido);
        if (esperado.HasValue && actual != esperado.Value)
        {
            throw new DatosInvalidosException("estado",
                $"el pedido {idPedido} está {ConversorValores.ATexto(actual)}; se esperaba {ConversorValores.ATexto(esperado.Value)}.");
        }
        if (actual == nuevo)
        {
            throw new DatosInvalidosException("estado", $"el pedido {idPedido} ya está {ConversorValores.ATexto(nuevo)}.");
        }
        AyudanteSql.Ejecutar(c, t, "UPDATE pedidos SET estado = @nuevo WHERE id_pedido = @id AND estado = @actual;",
            ("@nuevo", ConversorValores.ATexto(nuevo)), ("@id", idPedido), ("@actual", ConversorValores.ATexto(actual)));
        InsertarHistorial(c, t, idPedido, actual, nuevo, Validar.TextoNoVacio(motivo, "motivo"), fecha);
    }

    internal static ResumenPedido LeerResumen(SqliteDataReader l) =>
        new ResumenPedido(l.GetInt64(0), l.GetString(1), ConversorValores.DesdeCentavos(l.GetInt64(2)), l.GetDouble(3), l.GetDouble(4),
            l.GetString(5), l.GetInt32(6), ConversorValores.TipoEntregaDesde(l.GetString(7)),
            ConversorValores.FechaDesde(l.GetString(8)), l.GetInt64(9));

    private ArregloDinamico<ResumenPedido> LeerResumenes(string sql, params (string Nombre, object? Valor)[] parametros)
    {
        ArregloDinamico<ResumenPedido> resumenes = new ArregloDinamico<ResumenPedido>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null, sql, parametros);
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            resumenes.Agregar(LeerResumen(lector));
        }
        return resumenes;
    }

    private static void InsertarHistorial(SqliteConnection c, SqliteTransaction t, long idPedido, EstadoPedido? anterior,
        EstadoPedido nuevo, string motivo, DateTime fecha)
    {
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO historial_estados_pedido (id_pedido, estado_anterior, estado_nuevo, fecha, motivo) VALUES (@p, @a, @n, @f, @m);",
            ("@p", idPedido), ("@a", anterior.HasValue ? ConversorValores.ATexto(anterior.Value) : null),
            ("@n", ConversorValores.ATexto(nuevo)), ("@f", ConversorValores.FechaATexto(fecha)), ("@m", motivo));
    }
}
