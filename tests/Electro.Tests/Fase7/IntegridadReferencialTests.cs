// Ruta: tests/Electro.Tests/Fase7/IntegridadReferencialTests.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>Llaves foráneas activas en cada conexión, con ON DELETE RESTRICT (la historia no se borra).</summary>
public class IntegridadReferencialTests
{
    private static void EjecutarSql(BaseDatosTemporal bd, string sql)
    {
        new EjecutorTransaccional(bd.Fabrica).Ejecutar((c, t) =>
        {
            using SqliteCommand comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = sql;
            comando.ExecuteNonQuery();
        });
    }

    [Theory]
    [InlineData("INSERT INTO almacenes (codigo, nombre, tipo, id_nodo) VALUES ('X', 'X', 'SUCURSAL', 99)")]
    [InlineData("INSERT INTO historial_precios (id_electrodomestico, precio_centavos, vigente_desde, vigente_hasta) VALUES (99, 100, '2026-01-01T00:00:00', '2026-02-01T00:00:00')")]
    [InlineData("INSERT INTO inventario (id_almacen, id_electrodomestico, stock) VALUES (1, 99, 1)")]
    [InlineData("INSERT INTO clientes (nombre, telefono, correo, id_nodo_domicilio, fecha_alta) VALUES ('X', '8660000000', 'x@y.mx', 99, '2026-01-01T00:00:00')")]
    [InlineData("INSERT INTO pedidos (folio, id_cliente, id_almacen_origen, fecha_creacion, estado, urgencia, tipo_entrega) VALUES ('P-X', 1, 99, '2026-11-06T00:00:00', 'PENDIENTE', 3, 'ESTANDAR')")]
    [InlineData("INSERT INTO detalle_pedido (id_pedido, id_electrodomestico, cantidad, precio_unitario_centavos) VALUES (99, 1, 1, 100)")]
    [InlineData("INSERT INTO historial_estados_pedido (id_pedido, estado_nuevo, fecha, motivo) VALUES (99, 'PENDIENTE', '2026-11-06T00:00:00', 'x')")]
    [InlineData("INSERT INTO envios (id_pedido, numero_guia, id_nodo_destino, estado, fecha_creacion) VALUES (99, 'G-X', 6, 'PREPARACION', '2026-11-06T00:00:00')")]
    [InlineData("INSERT INTO vehiculos (placa, descripcion, capacidad_volumen_m3, capacidad_peso_kg, id_almacen_base) VALUES ('X-1', 'X', 1, 1, 99)")]
    [InlineData("INSERT INTO asignaciones_envio (id_envio, id_vehiculo, fecha_asignacion, vigente) VALUES (1, 99, '2026-11-06T00:00:00', 1)")]
    [InlineData("INSERT INTO tramos (id_nodo_origen, id_nodo_destino, distancia_km, costo, fecha_actualizacion) VALUES (1, 99, 1, 1, '2026-11-06T00:00:00')")]
    [InlineData("INSERT INTO rutas (id_vehiculo, id_nodo_origen, fecha_planificacion, estado, costo_total, distancia_total_km) VALUES (99, 1, '2026-11-06T00:00:00', 'PLANIFICADA', 0, 0)")]
    [InlineData("INSERT INTO ruta_paradas (id_ruta, orden, id_nodo, distancia_km_estimada, costo_estimado, costo_acumulado, estado_entrega) VALUES (99, 1, 1, 0, 0, 0, 'PENDIENTE')")]
    public void ReferenciaInexistente_SeRechaza(string sql)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        PersistenciaException ex = Assert.Throws<PersistenciaException>(() => EjecutarSql(bd, sql));

        Assert.Contains("FOREIGN KEY", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("DELETE FROM clientes WHERE id_cliente = 1")]
    [InlineData("DELETE FROM electrodomesticos WHERE id_electrodomestico = 1")]
    [InlineData("DELETE FROM pedidos WHERE id_pedido = 1")]
    [InlineData("DELETE FROM nodos_red WHERE id_nodo = 1")]
    [InlineData("DELETE FROM vehiculos WHERE id_vehiculo = 3")]
    public void BorrarConDependientes_SeRestringe(string sql)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Throws<PersistenciaException>(() => EjecutarSql(bd, sql));
    }

    [Fact]
    public void RelacionPedidoEnvioUnoAUno()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Throws<PersistenciaException>(() => EjecutarSql(bd,
            "INSERT INTO envios (id_pedido, numero_guia, id_nodo_destino, estado, fecha_creacion) VALUES (1, 'G-DUP', 6, 'PREPARACION', '2026-11-06T00:00:00')"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM (SELECT id_pedido FROM envios GROUP BY id_pedido HAVING COUNT(*) > 1)"));
    }

    [Fact]
    public void ForeignKeyCheck_SinViolacionesEnLosDatos()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Null(bd.Escalar("PRAGMA foreign_key_check"));
        Assert.Equal(1, bd.Contar("PRAGMA foreign_keys"));
    }
}
