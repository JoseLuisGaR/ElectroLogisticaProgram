// Ruta: tests/Electro.Tests/Fase2/EsquemaSqliteTests.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase2;

public class EsquemaSqliteTests
{
    private static readonly string[] IndicesContrato =
    {
        "ux_electrodomesticos_sku", "ix_electrodomesticos_categoria", "ix_electrodomesticos_marca",
        "ux_historial_precios_vigente", "ix_historial_precios_producto_fecha", "ix_inventario_electrodomestico",
        "ix_clientes_nodo", "ix_pedidos_cliente", "ix_pedidos_estado", "ix_detalle_pedido_electrodomestico",
        "ix_historial_estados_pedido", "ux_envios_numero_guia", "ux_envios_pedido", "ix_envios_estado",
        "ux_asignaciones_envio_vigente", "ix_asignaciones_vehiculo", "ux_tramos_origen_destino",
        "ix_tramos_destino", "ix_rutas_vehiculo_estado", "ux_ruta_paradas_orden", "ix_bitacora_estado_id"
    };

    [Fact]
    public void Crear_GeneraTablasIndicesYVistasDelContrato()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);

        Assert.Equal(16, bd.Contar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'"));
        foreach (string tabla in InicializadorBaseDatos.Tablas)
        {
            Assert.Equal(1, bd.Contar($"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{tabla}'"));
        }
        foreach (string indice in IndicesContrato)
        {
            Assert.Equal(1, bd.Contar($"SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = '{indice}'"));
        }
        foreach (string vista in new[] { "v_catalogo", "v_pedidos_pendientes", "v_paquetes", "v_resumen_pedidos" })
        {
            Assert.Equal(1, bd.Contar($"SELECT COUNT(*) FROM sqlite_master WHERE type = 'view' AND name = '{vista}'"));
        }
        Assert.Equal(1, bd.Contar("PRAGMA user_version"));
    }

    [Fact]
    public void Abrir_ActivaLlavesForaneas()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);

        Assert.Equal(1, bd.Contar("PRAGMA foreign_keys"));
    }

    [Fact]
    public void DatosDePrueba_CantidadesEsperadasEIntegridad()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Equal(14, bd.Contar("SELECT COUNT(*) FROM nodos_red"));
        Assert.Equal(42, bd.Contar("SELECT COUNT(*) FROM tramos"));
        Assert.Equal(24, bd.Contar("SELECT COUNT(*) FROM electrodomesticos"));
        Assert.Equal(72, bd.Contar("SELECT COUNT(*) FROM inventario"));
        Assert.Equal(10, bd.Contar("SELECT COUNT(*) FROM clientes"));
        Assert.Equal(5, bd.Contar("SELECT COUNT(*) FROM vehiculos"));
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM envios"));
        Assert.Equal(14, bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones"));
        Assert.Equal("ok", bd.Escalar("PRAGMA integrity_check"));
        Assert.Null(bd.Escalar("PRAGMA foreign_key_check"));
    }

    [Fact]
    public void DatosDePrueba_CadaPedidoTieneDetalleEnvioEHistorialCoherente()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM pedidos p WHERE NOT EXISTS (SELECT 1 FROM detalle_pedido d WHERE d.id_pedido = p.id_pedido)"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM pedidos p WHERE NOT EXISTS (SELECT 1 FROM envios e WHERE e.id_pedido = p.id_pedido)"));
        // El último estado del historial coincide con el estado actual de cada pedido.
        Assert.Equal(0, bd.Contar(
            @"SELECT COUNT(*) FROM pedidos p
               WHERE p.estado <> (SELECT h.estado_nuevo FROM historial_estados_pedido h
                                   WHERE h.id_pedido = p.id_pedido
                                   ORDER BY h.fecha DESC, h.id_historial_estado DESC LIMIT 1)"));
        // Cada carga útil de la bitácora es JSON y referencia un pedido o envío existente.
        Assert.Equal(0, bd.Contar(
            @"SELECT COUNT(*) FROM bitacora_operaciones b
               WHERE COALESCE(json_extract(b.carga_util, '$.IdPedido'), (SELECT id_pedido FROM envios WHERE id_envio = json_extract(b.carga_util, '$.IdEnvio')))
                     NOT IN (SELECT id_pedido FROM pedidos)"));
    }

    [Fact]
    public void Vistas_CatalogoConPrecioVigenteYPendientesParaLaCola()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Equal(24, bd.Contar("SELECT COUNT(*) FROM v_catalogo"));
        Assert.Equal(899900, bd.Contar("SELECT precio_centavos FROM v_catalogo WHERE sku = 'REF-NOR-001'"));
        Assert.Equal(6, bd.Contar("SELECT COUNT(*) FROM v_pedidos_pendientes"));
        Assert.Equal(1, bd.Contar("SELECT COUNT(*) FROM v_pedidos_pendientes WHERE id_nodo_destino = 14"));
        // Pedido 1: microondas $1,899.00 + licuadora $899.00.
        Assert.Equal(279800, bd.Contar("SELECT total_centavos FROM v_pedidos_pendientes WHERE id_pedido = 1"));
    }

    [Fact]
    public void TramoCerrado_DejaAlDomicilioAisladoSinEntradasHabilitadas()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM tramos WHERE id_nodo_destino = 14 AND habilitado = 1"));
        Assert.Equal(1, bd.Contar("SELECT COUNT(*) FROM tramos WHERE id_nodo_destino = 14 AND habilitado = 0"));
    }

    [Theory]
    [InlineData("UPDATE inventario SET stock = -1 WHERE id_almacen = 1 AND id_electrodomestico = 1")]
    [InlineData("UPDATE pedidos SET estado = 'PERDIDO' WHERE id_pedido = 1")]
    [InlineData("UPDATE pedidos SET urgencia = 6 WHERE id_pedido = 1")]
    [InlineData("UPDATE tramos SET costo = 0 WHERE id_tramo = 1")]
    [InlineData("INSERT INTO historial_precios (id_electrodomestico, precio_centavos, vigente_desde) VALUES (2, 100, '2026-11-06T00:00:00')")]
    [InlineData("INSERT INTO historial_precios (id_electrodomestico, precio_centavos, vigente_desde, vigente_hasta) VALUES (2, 0, '2026-01-01T00:00:00', '2026-02-01T00:00:00')")]
    [InlineData("INSERT INTO bitacora_operaciones (tipo, carga_util, fecha) VALUES ('VENTA', 'no es json', '2026-11-06T00:00:00')")]
    [InlineData("INSERT INTO pedidos (folio, id_cliente, id_almacen_origen, fecha_creacion, estado, urgencia, tipo_entrega) VALUES ('PED-X', 999, 1, '2026-11-06T00:00:00', 'PENDIENTE', 3, 'ESTANDAR')")]
    [InlineData("INSERT INTO tramos (id_nodo_origen, id_nodo_destino, distancia_km, costo, fecha_actualizacion) VALUES (1, 3, 1, 1, '2026-11-06T00:00:00')")]
    [InlineData("INSERT INTO asignaciones_envio (id_envio, id_vehiculo, fecha_asignacion, vigente) VALUES (7, 1, '2026-11-06T00:00:00', 1)")]
    public void Restricciones_RechazanDatosInvalidos(string sqlInvalido)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        EjecutorTransaccional ejecutor = new EjecutorTransaccional(bd.Fabrica);

        PersistenciaException ex = Assert.Throws<PersistenciaException>(() =>
            ejecutor.Ejecutar((c, t) => Ejecutar(c, t, sqlInvalido)));

        Assert.IsType<SqliteException>(ex.InnerException);
    }

    [Fact]
    public void Ejecutor_SiFallaUnaSentencia_RevierteTodaLaTransaccion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        EjecutorTransaccional ejecutor = new EjecutorTransaccional(bd.Fabrica);
        long stockAntes = bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 2");

        Assert.Throws<PersistenciaException>(() => ejecutor.Ejecutar((c, t) =>
        {
            Ejecutar(c, t, "UPDATE inventario SET stock = stock - 1 WHERE id_almacen = 1 AND id_electrodomestico = 2");
            Ejecutar(c, t, "UPDATE inventario SET stock = -5 WHERE id_almacen = 1 AND id_electrodomestico = 3");
        }));

        Assert.Equal(stockAntes, bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 2"));
    }

    [Fact]
    public void Ejecutor_ExcepcionDeNegocio_RevierteYSeRelanzaSinEnvolver()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        EjecutorTransaccional ejecutor = new EjecutorTransaccional(bd.Fabrica);

        Assert.Throws<StockInsuficienteException>(() => ejecutor.Ejecutar((c, t) =>
        {
            Ejecutar(c, t, "UPDATE clientes SET nombre = 'Cambiado' WHERE id_cliente = 1");
            throw new StockInsuficienteException("REF-NOR-001", 1, 99, 1);
        }));

        Assert.Equal("Ana Martínez López", bd.Escalar("SELECT nombre FROM clientes WHERE id_cliente = 1"));
    }

    [Fact]
    public void Ejecutor_Exito_ConfirmaYDevuelveResultado()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        EjecutorTransaccional ejecutor = new EjecutorTransaccional(bd.Fabrica);

        long id = ejecutor.Ejecutar((c, t) =>
        {
            using SqliteCommand comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "UPDATE tramos SET costo = 12 WHERE id_tramo = 1 RETURNING id_tramo";
            return (long)comando.ExecuteScalar()!;
        });

        Assert.Equal(1, id);
        Assert.Equal(12.0, Convert.ToDouble(bd.Escalar("SELECT costo FROM tramos WHERE id_tramo = 1"), System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Crear_SobreArchivoExistenteSinSobrescribir_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);

        Assert.Throws<ElectroException>(() => InicializadorBaseDatos.Crear(bd.Ruta));
        InicializadorBaseDatos.Crear(bd.Ruta, incluirDatosPrueba: true, sobrescribir: true);
        Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
    }

    [Fact]
    public void LeerScript_Inexistente_Lanza()
    {
        Assert.Throws<EntidadNoEncontradaException>(() => InicializadorBaseDatos.LeerScript("NO_EXISTE.sql"));
    }

    [Fact]
    public void SistemaElectro_Abrir_CreaLaBaseSiNoExiste()
    {
        string ruta = Path.Combine(Path.GetTempPath(), "electro_pruebas", $"nueva_{Guid.NewGuid():N}.db");
        try
        {
            SistemaElectro sistema = SistemaElectro.Abrir(ruta, new RelojFijo(BaseDatosTemporal.FechaPruebas));

            ParClaveValor<string, long>[] conteos = sistema.ConteoTablas();
            Assert.Equal(16, conteos.Length);
            Assert.Contains(conteos, c => c.Clave == "pedidos" && c.Valor == 12);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void SistemaElectro_Abrir_RechazaArchivoAjeno()
    {
        string ruta = Path.Combine(Path.GetTempPath(), "electro_pruebas", $"ajeno_{Guid.NewGuid():N}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "esto no es una base SQLite de ElectroLogística");
        try
        {
            Assert.ThrowsAny<Exception>(() => SistemaElectro.Abrir(ruta));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Conversor_EnumeracionesIdaYVuelta()
    {
        foreach (EstadoPedido v in Enum.GetValues<EstadoPedido>())
        {
            Assert.Equal(v, ConversorValores.EstadoPedidoDesde(ConversorValores.ATexto(v)));
        }
        foreach (EstadoEnvio v in Enum.GetValues<EstadoEnvio>())
        {
            Assert.Equal(v, ConversorValores.EstadoEnvioDesde(ConversorValores.ATexto(v)));
        }
        foreach (TipoEntrega v in Enum.GetValues<TipoEntrega>())
        {
            Assert.Equal(v, ConversorValores.TipoEntregaDesde(ConversorValores.ATexto(v)));
        }
        foreach (TipoNodo v in Enum.GetValues<TipoNodo>())
        {
            Assert.Equal(v, ConversorValores.TipoNodoDesde(ConversorValores.ATexto(v)));
        }
        foreach (TipoOperacion v in Enum.GetValues<TipoOperacion>())
        {
            Assert.Equal(v, ConversorValores.TipoOperacionDesde(ConversorValores.ATexto(v)));
        }
        Assert.Throws<DatosInvalidosException>(() => ConversorValores.EstadoPedidoDesde("PERDIDO"));
    }

    [Fact]
    public void Conversor_CentavosYFechas()
    {
        Assert.Equal(899900, ConversorValores.ACentavos(8999.00m));
        Assert.Equal(1, ConversorValores.ACentavos(0.005m));
        Assert.Equal(8999.00m, ConversorValores.DesdeCentavos(899900));

        DateTime fecha = new DateTime(2026, 11, 5, 13, 30, 0);
        Assert.Equal("2026-11-05T13:30:00", ConversorValores.FechaATexto(fecha));
        Assert.Equal(fecha, ConversorValores.FechaDesde("2026-11-05T13:30:00"));
    }

    [Fact]
    public void DdlEnDisco_CoincideConElRecursoEmbebido()
    {
        string enDisco = File.ReadAllText(Path.Combine(RutasRepositorio.Raiz(), "sql", "DDL.sql"));

        Assert.Equal(Normalizar(enDisco), Normalizar(InicializadorBaseDatos.LeerScript("DDL.sql")));
    }

    private static string Normalizar(string texto) => texto.Replace("\r\n", "\n", StringComparison.Ordinal).TrimStart('﻿');

    private static void Ejecutar(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        using SqliteCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}
