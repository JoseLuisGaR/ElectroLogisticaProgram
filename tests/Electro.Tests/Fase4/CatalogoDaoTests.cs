// Ruta: tests/Electro.Tests/Fase4/CatalogoDaoTests.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase4;

public class CatalogoDaoTests
{
    [Fact]
    public void ActivosOrdenadosPorSku_ListaCompletaEnOrdenOrdinal()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        ArregloDinamico<Electrodomestico> productos = new CatalogoDao(bd.Fabrica).ObtenerActivosOrdenadosPorSku();

        Assert.Equal(24, productos.Cantidad);
        for (int i = 1; i < productos.Cantidad; i++)
        {
            Assert.True(string.CompareOrdinal(productos[i - 1].Sku, productos[i].Sku) < 0);
        }
        Assert.Equal(8999m, new CatalogoDao(bd.Fabrica).BuscarPorSku("ref-nor-001")!.Precio);
    }

    [Fact]
    public void Filtrar_PorPrecioMarcaCategoriaYTexto()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        CatalogoDao dao = new CatalogoDao(bd.Fabrica);

        ArregloDinamico<Electrodomestico> brisaRango = dao.Filtrar(new FiltroCatalogo { PrecioMinimo = 5_000m, PrecioMaximo = 15_000m, Marca = "Brisa" });
        ArregloDinamico<Electrodomestico> pantallas = dao.Filtrar(new FiltroCatalogo { Categoria = "Pantallas" });
        ArregloDinamico<Electrodomestico> lavadoras = dao.Filtrar(new FiltroCatalogo { TextoNombre = "lavadora" });
        ArregloDinamico<Electrodomestico> limitado = dao.Filtrar(new FiltroCatalogo { Limite = 3 });

        Assert.Equal(new[] { "CLI-BRI-001", "CLI-BRI-002", "LAV-BRI-001", "LAV-BRI-003" }, Skus(brisaRango));
        Assert.Equal(4, pantallas.Cantidad);
        Assert.Equal(2, lavadoras.Cantidad);
        Assert.Equal(3, limitado.Cantidad);
    }

    [Fact]
    public void Filtrar_TextoMaliciosoNoAlteraLaConsulta()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        CatalogoDao dao = new CatalogoDao(bd.Fabrica);

        ArregloDinamico<Electrodomestico> r1 = dao.Filtrar(new FiltroCatalogo { Marca = "x' OR '1'='1" });
        ArregloDinamico<Electrodomestico> r2 = dao.Filtrar(new FiltroCatalogo { TextoNombre = "%'; DROP TABLE electrodomesticos; --" });
        ArregloDinamico<Electrodomestico> r3 = dao.Filtrar(new FiltroCatalogo { TextoNombre = "%" });

        Assert.Equal(0, r1.Cantidad);
        Assert.Equal(0, r2.Cantidad);
        Assert.Equal(0, r3.Cantidad);   // el % del usuario se escapa: no es comodín
        Assert.Equal(24, bd.Contar("SELECT COUNT(*) FROM electrodomesticos"));
    }

    [Fact]
    public void Filtrar_PrecioMinimoMayorQueMaximo_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.Throws<DatosInvalidosException>(() =>
            new CatalogoDao(bd.Fabrica).Filtrar(new FiltroCatalogo { PrecioMinimo = 10m, PrecioMaximo = 5m }));
    }

    [Theory]
    [InlineData("SELECT * FROM electrodomesticos WHERE marca = 'Brisa'", "ix_electrodomesticos_marca")]
    [InlineData("SELECT * FROM electrodomesticos WHERE categoria = 'Lavado'", "ix_electrodomesticos_categoria")]
    [InlineData("SELECT * FROM electrodomesticos WHERE sku = 'REF-NOR-001'", "ux_electrodomesticos_sku")]
    [InlineData("SELECT * FROM pedidos WHERE id_cliente = 1", "ix_pedidos_cliente")]
    [InlineData("SELECT * FROM envios WHERE numero_guia = 'EL261104000001'", "ux_envios_numero_guia")]
    public void PlanDeConsulta_UsaElIndice(string consulta, string indice)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        using SqliteConnection conexion = bd.Fabrica.Abrir();
        using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = "EXPLAIN QUERY PLAN " + consulta;
        string plan = "";
        using (SqliteDataReader lector = comando.ExecuteReader())
        {
            while (lector.Read())
            {
                plan += lector.GetString(3) + " ";
            }
        }

        Assert.Contains(indice, plan, StringComparison.Ordinal);
    }

    [Fact]
    public void CambiarPrecio_ConservaElHistorialYActualizaElAbb()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        sistema.Catalogo.CambiarPrecio("LAV-HOG-002", 9_999.50m);

        Assert.Equal(9_999.50m, sistema.Catalogo.BuscarPorSku("LAV-HOG-002")!.Precio);
        Assert.Equal(2, bd.Contar("SELECT COUNT(*) FROM historial_precios WHERE id_electrodomestico = 6"));
        Assert.Equal(999950, bd.Contar("SELECT precio_centavos FROM historial_precios WHERE id_electrodomestico = 6 AND vigente_hasta IS NULL"));
        Assert.Throws<PersistenciaException>(() => sistema.Catalogo.CambiarPrecio("LAV-HOG-002", 0.001m));   // redondea a 0 → CHECK
        Assert.Throws<DatosInvalidosException>(() => sistema.Catalogo.CambiarPrecio("LAV-HOG-002", 9_999.50m));
    }

    [Fact]
    public void DarDeBaja_EliminaDelAbbYDelCatalogoActivo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        string raiz = sistema.Memoria.IndiceSku.Raiz!.Clave;

        sistema.Catalogo.DarDeBaja(raiz);

        Assert.Null(sistema.Catalogo.BuscarPorSku(raiz));
        Assert.Equal(23, sistema.Catalogo.CantidadSku);
        Assert.True(sistema.Memoria.IndiceSku.EsValido());
        Assert.Equal(23, new CatalogoDao(bd.Fabrica).ObtenerActivosOrdenadosPorSku().Cantidad);
        Assert.Equal(23, bd.AbrirSistema().Catalogo.CantidadSku);
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Catalogo.DarDeBaja(raiz));
    }

    [Fact]
    public void AgregarProducto_InsertaEnSqliteYEnElAbb()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        Electrodomestico nuevo = new Electrodomestico(0, "PEQ-TEC-005", "Freidora de aire", "Tecnovía", "Pequeños electrodomésticos", 1_499m, 5, 0.04);

        sistema.Catalogo.AgregarProducto(nuevo, 2, 8);

        Assert.True(nuevo.Id > 24);
        Assert.Same(nuevo, sistema.Catalogo.BuscarPorSku("PEQ-TEC-005"));
        Assert.Equal(8, sistema.Catalogo.Existencias("PEQ-TEC-005")[1].Stock);
        Assert.Throws<DatosInvalidosException>(() =>
            sistema.Catalogo.AgregarProducto(new Electrodomestico(0, "PEQ-TEC-005", "Otra", "X", "Y", 1m, 1, 0.01), 1, 1));
        Assert.Equal(25, sistema.Catalogo.CantidadSku);
    }

    [Fact]
    public void Guias_VentaInsertaCancelacionEliminaDeshacerReinserta()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        Assert.Equal(11, sistema.Memoria.IndiceGuias.Cantidad);   // 12 envíos menos el cancelado
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("PEQ-BRI-004", 1);

        string guia = sistema.Ventas.RegistrarVenta(solicitud).Paquete.NumeroGuia;
        Assert.NotNull(sistema.Catalogo.BuscarGuia(guia));

        long idPedido = sistema.Catalogo.BuscarGuia(guia)!.IdPedido;
        sistema.Ventas.CancelarPedido(idPedido, "Prueba");
        Assert.Null(sistema.Catalogo.BuscarGuia(guia));

        sistema.Deshacer.Deshacer();
        Assert.Equal(EstadoEnvio.Preparacion, sistema.Catalogo.BuscarGuia(guia)!.Estado);
        Assert.True(sistema.Memoria.IndiceGuias.EsValido());
    }

    [Fact]
    public void Guias_DevolucionActualizaElEstadoEnElAbb()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        sistema.Ventas.DevolverPedido(10, "Prueba");

        Assert.Equal(EstadoEnvio.Devuelto, sistema.Catalogo.BuscarGuia("el261101000010")!.Estado);
    }

    private static string[] Skus(ArregloDinamico<Electrodomestico> productos)
    {
        string[] skus = new string[productos.Cantidad];
        for (int i = 0; i < skus.Length; i++)
        {
            skus[i] = productos[i].Sku;
        }
        return skus;
    }
}
