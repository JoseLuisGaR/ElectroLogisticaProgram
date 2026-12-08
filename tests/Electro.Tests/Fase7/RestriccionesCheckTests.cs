// Ruta: tests/Electro.Tests/Fase7/RestriccionesCheckTests.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>Cada restricción CHECK con nombre rechaza su violación y el mensaje la identifica.</summary>
public class RestriccionesCheckTests
{
    [Theory]
    [InlineData("ck_nodos_red_tipo", "UPDATE nodos_red SET tipo = 'BODEGA' WHERE id_nodo = 1")]
    [InlineData("ck_nodos_red_cp", "UPDATE nodos_red SET codigo_postal = '25A00' WHERE id_nodo = 1")]
    [InlineData("ck_almacenes_tipo", "UPDATE almacenes SET tipo = 'TIENDA' WHERE id_almacen = 1")]
    [InlineData("ck_almacenes_capacidad", "UPDATE almacenes SET capacidad_m3 = 0 WHERE id_almacen = 1")]
    [InlineData("ck_electrodomesticos_sku", "UPDATE electrodomesticos SET sku = 'ref-nor-001' WHERE id_electrodomestico = 1")]
    [InlineData("ck_electrodomesticos_peso", "UPDATE electrodomesticos SET peso_kg = 0 WHERE id_electrodomestico = 1")]
    [InlineData("ck_electrodomesticos_volumen", "UPDATE electrodomesticos SET volumen_m3 = -1 WHERE id_electrodomestico = 1")]
    [InlineData("ck_electrodomesticos_activo", "UPDATE electrodomesticos SET activo = 2 WHERE id_electrodomestico = 1")]
    [InlineData("ck_historial_precios_precio", "UPDATE historial_precios SET precio_centavos = 0 WHERE id_historial_precio = 1")]
    [InlineData("ck_historial_precios_rango", "UPDATE historial_precios SET vigente_hasta = '2020-01-01T00:00:00' WHERE id_historial_precio = 1")]
    [InlineData("ck_inventario_stock", "UPDATE inventario SET stock = -1 WHERE id_almacen = 1 AND id_electrodomestico = 1")]
    [InlineData("ck_inventario_stock_minimo", "UPDATE inventario SET stock_minimo = -1 WHERE id_almacen = 1 AND id_electrodomestico = 1")]
    [InlineData("ck_clientes_nombre", "UPDATE clientes SET nombre = '   ' WHERE id_cliente = 1")]
    [InlineData("ck_clientes_telefono", "UPDATE clientes SET telefono = '866-100' WHERE id_cliente = 1")]
    [InlineData("ck_clientes_correo", "UPDATE clientes SET correo = 'sin-arroba' WHERE id_cliente = 1")]
    [InlineData("ck_pedidos_estado", "UPDATE pedidos SET estado = 'PERDIDO' WHERE id_pedido = 1")]
    [InlineData("ck_pedidos_urgencia", "UPDATE pedidos SET urgencia = 0 WHERE id_pedido = 1")]
    [InlineData("ck_pedidos_tipo_entrega", "UPDATE pedidos SET tipo_entrega = 'DRON' WHERE id_pedido = 1")]
    [InlineData("ck_detalle_pedido_cantidad", "UPDATE detalle_pedido SET cantidad = 0 WHERE id_pedido = 1 AND id_electrodomestico = 11")]
    [InlineData("ck_detalle_pedido_precio", "UPDATE detalle_pedido SET precio_unitario_centavos = -5 WHERE id_pedido = 1 AND id_electrodomestico = 11")]
    [InlineData("ck_historial_estados_cambio", "INSERT INTO historial_estados_pedido (id_pedido, estado_anterior, estado_nuevo, fecha, motivo) VALUES (1, 'PENDIENTE', 'PENDIENTE', '2026-11-06T00:00:00', 'x')")]
    [InlineData("ck_historial_estados_nuevo", "INSERT INTO historial_estados_pedido (id_pedido, estado_anterior, estado_nuevo, fecha, motivo) VALUES (1, NULL, 'OTRO', '2026-11-06T00:00:00', 'x')")]
    [InlineData("ck_envios_estado", "UPDATE envios SET estado = 'EXTRAVIADO' WHERE id_envio = 1")]
    [InlineData("ck_vehiculos_volumen", "UPDATE vehiculos SET capacidad_volumen_m3 = 0 WHERE id_vehiculo = 1")]
    [InlineData("ck_vehiculos_peso", "UPDATE vehiculos SET capacidad_peso_kg = 0 WHERE id_vehiculo = 1")]
    [InlineData("ck_asignaciones_vigente", "UPDATE asignaciones_envio SET vigente = 5 WHERE id_asignacion = 1")]
    [InlineData("ck_tramos_distancia", "UPDATE tramos SET distancia_km = 0 WHERE id_tramo = 1")]
    [InlineData("ck_tramos_costo", "UPDATE tramos SET costo = -3 WHERE id_tramo = 1")]
    [InlineData("ck_tramos_habilitado", "UPDATE tramos SET habilitado = 3 WHERE id_tramo = 1")]
    [InlineData("ck_tramos_sin_lazo", "UPDATE tramos SET id_nodo_destino = id_nodo_origen WHERE id_tramo = 1")]
    [InlineData("ck_rutas_estado", "INSERT INTO rutas (id_vehiculo, id_nodo_origen, fecha_planificacion, estado, costo_total, distancia_total_km) VALUES (1, 1, '2026-11-06T00:00:00', 'PERDIDA', 0, 0)")]
    [InlineData("ck_rutas_costo", "INSERT INTO rutas (id_vehiculo, id_nodo_origen, fecha_planificacion, estado, costo_total, distancia_total_km) VALUES (1, 1, '2026-11-06T00:00:00', 'PLANIFICADA', -1, 0)")]
    [InlineData("ck_bitacora_tipo", "INSERT INTO bitacora_operaciones (tipo, carga_util, fecha) VALUES ('BORRADO', '{}', '2026-11-06T00:00:00')")]
    [InlineData("ck_bitacora_json", "INSERT INTO bitacora_operaciones (tipo, carga_util, fecha) VALUES ('VENTA', '{roto', '2026-11-06T00:00:00')")]
    [InlineData("ck_bitacora_estado", "UPDATE bitacora_operaciones SET estado = 'PENDIENTE' WHERE id_operacion = 1")]
    [InlineData("ck_bitacora_reversion", "UPDATE bitacora_operaciones SET estado = 'REVERTIDA' WHERE id_operacion = 1")]
    public void CadaCheck_RechazaSuViolacion(string restriccion, string sql)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        PersistenciaException ex = Assert.Throws<PersistenciaException>(() =>
            new EjecutorTransaccional(bd.Fabrica).Ejecutar((c, t) =>
            {
                using SqliteCommand comando = c.CreateCommand();
                comando.Transaction = t;
                comando.CommandText = sql;
                comando.ExecuteNonQuery();
            }));

        Assert.Contains(restriccion, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TablasStrict_RechazanTiposIncorrectos()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Throws<PersistenciaException>(() => new EjecutorTransaccional(bd.Fabrica).Ejecutar((c, t) =>
        {
            using SqliteCommand comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "UPDATE inventario SET stock = 'diez' WHERE id_almacen = 1 AND id_electrodomestico = 1";
            comando.ExecuteNonQuery();
        }));
    }

    [Fact]
    public void EsquemaFinal_ContieneElDdlVigente()
    {
        string raiz = RutasRepositorio.Raiz();
        string ddl = File.ReadAllText(Path.Combine(raiz, "sql", "DDL.sql")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string final = File.ReadAllText(Path.Combine(raiz, "sql", "ESQUEMA_FINAL.sql")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string cuerpo = ddl.Substring(ddl.IndexOf('\n') + 1);   // sin la línea de ruta

        Assert.Contains(cuerpo.Trim(), final, StringComparison.Ordinal);
    }
}
