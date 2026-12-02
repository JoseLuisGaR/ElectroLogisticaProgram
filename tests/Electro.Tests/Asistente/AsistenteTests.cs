// Ruta: tests/Electro.Tests/Asistente/AsistenteTests.cs · Responsable: C
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Electro.Core.Asistente;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Asistente;

/// <summary>Procesamiento de texto del asistente: normalización y tolerancia a errores de escritura.</summary>
public class NormalizadorTextoTests
{
    [Theory]
    [InlineData("¿Cuál es la RUTA del vehículo?", "cual es la ruta del vehiculo")]
    [InlineData("  Envíos   realizados!!! ", "envios realizados")]
    [InlineData("PED-000003, ¿cómo va?", "ped-000003 como va")]
    [InlineData("", "")]
    public void Normalizar_QuitaAcentosSignosYMayusculas(string entrada, string esperado) =>
        Assert.Equal(esperado, NormalizadorTexto.Normalizar(entrada));

    [Theory]
    [InlineData("envio", "envio", 0)]
    [InlineData("enbio", "envio", 1)]
    [InlineData("realisados", "realizados", 1)]
    [InlineData("kitten", "sitting", 3)]
    [InlineData("", "abc", 3)]
    public void DistanciaEdicion_Levenshtein(string a, string b, int esperada) =>
        Assert.Equal(esperada, NormalizadorTexto.DistanciaEdicion(a, b));

    [Fact]
    public void Coincidencia_RaizErrorTipograficoYNoCoincidencia()
    {
        Assert.Equal(1.0, NormalizadorTexto.Coincidencia("envios", "envio"));      // raíz
        Assert.Equal(0.75, NormalizadorTexto.Coincidencia("enbios", "envio"));     // un error
        Assert.Equal(0.0, NormalizadorTexto.Coincidencia("cola", "costo"));        // palabras distintas
        Assert.Equal(0.0, NormalizadorTexto.Coincidencia("abb", "abc"));           // claves cortas: sin tolerancia
    }
}

/// <summary>Clasificación de intenciones, entidades, contexto, respaldo y datos del asistente sobre la base del DML.</summary>
public class AsistenteTests
{
    [Theory]
    [InlineData("hola", Intencion.Saludo)]
    [InlineData("¿Qué puedes hacer?", Intencion.Capacidades)]
    [InlineData("¿Cómo funciona la aplicación?", Intencion.GuiaGeneral)]
    [InlineData("¿Cómo registro una venta?", Intencion.GuiaVentas)]
    [InlineData("¿Cómo asigno un lote de pedidos?", Intencion.GuiaDespacho)]
    [InlineData("como agrego un producto nuevo", Intencion.GuiaInventario)]
    [InlineData("como planifico la ruta de un vehiculo", Intencion.GuiaRutas)]
    [InlineData("me equivoque, como deshago", Intencion.GuiaDeshacer)]
    [InlineData("que atajos de teclado hay", Intencion.GuiaAtajos)]
    [InlineData("como se calcula la prioridad", Intencion.ConceptoPrioridad)]
    [InlineData("que es first fit decreasing", Intencion.ConceptoFfd)]
    [InlineData("explicame dijkstra", Intencion.ConceptoDijkstra)]
    [InlineData("para que sirve el abb", Intencion.ConceptoAbb)]
    [InlineData("donde se guardan los datos", Intencion.ConceptoSqlite)]
    [InlineData("como vamos", Intencion.ResumenGeneral)]
    [InlineData("¿Cómo va el pedido PED-000003?", Intencion.EstadoPedido)]
    [InlineData("historial del pedido 4", Intencion.HistorialPedido)]
    [InlineData("cuantos pedidos entregados hay", Intencion.PedidosPorEstado)]
    [InlineData("rastrear guia EL261105000006", Intencion.RastrearGuia)]
    [InlineData("que envios se han hecho", Intencion.EnviosRealizados)]
    [InlineData("cual es el proximo a despachar", Intencion.ColaDespacho)]
    [InlineData("ocupacion de la flota", Intencion.Vehiculos)]
    [InlineData("cual es la ruta de CLM-201", Intencion.RutaVehiculo)]
    [InlineData("que rutas estan activas", Intencion.RutasActivas)]
    [InlineData("cuanto tarda de ALM-NTE a DOM-05", Intencion.CaminoEntreNodos)]
    [InlineData("hay tramos cerrados", Intencion.TramosCerrados)]
    [InlineData("cuanto cuesta la lavadora", Intencion.Producto)]
    [InlineData("que hay que reabastecer", Intencion.StockBajo)]
    [InlineData("cuanto hemos vendido", Intencion.Ventas)]
    [InlineData("cuanto cuestan las rutas", Intencion.Costos)]
    [InlineData("pedidos del cliente Ana", Intencion.Clientes)]
    [InlineData("cual fue la ultima operacion", Intencion.UltimaOperacion)]
    [InlineData("cuantos registros tiene la base", Intencion.EstadoBaseDatos)]
    [InlineData("gracias", Intencion.Agradecimiento)]
    [InlineData("adios", Intencion.Despedida)]
    [InlineData("enbios realisados", Intencion.EnviosRealizados)]      // dos errores de escritura
    [InlineData("rutaz activas", Intencion.RutasActivas)]
    [InlineData("EL261105000006", Intencion.RastrearGuia)]           // solo la entidad
    [InlineData("asdfgh qwerty", Intencion.Desconocida)]
    public void Responder_ReconoceLaIntencion(string mensaje, Intencion esperada)
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        AsistenteElectro asistente = new AsistenteElectro(bd.AbrirSistema());
        Assert.Equal(esperada, asistente.Responder(mensaje).Intencion);
    }

    [Fact]
    public void CadaEjemploDelCatalogoSeReconoceComoSuPropiaIntencion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        List<string> fallas = new List<string>();
        foreach (DefinicionIntencion definicion in ClasificadorIntenciones.Definiciones)
        {
            AsistenteElectro asistente = new AsistenteElectro(sistema);
            Intencion obtenida = asistente.Responder(definicion.Ejemplo).Intencion;
            if (obtenida != definicion.Intencion)
            {
                fallas.Add($"«{definicion.Ejemplo}»: {obtenida} en lugar de {definicion.Intencion}");
            }
        }
        Assert.Empty(fallas);
    }

    [Fact]
    public void LasRespuestasRapidasSugeridasSiempreSeEntienden()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        List<string> fallas = new List<string>();
        foreach (DefinicionIntencion definicion in ClasificadorIntenciones.Definiciones)
        {
            RespuestaAsistente respuesta = new AsistenteElectro(sistema).Responder(definicion.Ejemplo);
            foreach (string sugerencia in respuesta.Sugerencias)
            {
                if (new AsistenteElectro(sistema).Responder(sugerencia).EsFallback)
                {
                    fallas.Add($"«{sugerencia}» (sugerida tras «{definicion.Ejemplo}»)");
                }
            }
        }
        Assert.Empty(fallas);
    }

    [Fact]
    public void Entidades_FolioGuiaSkuPlacaNodosTramoEstadoYCliente()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        EntidadesMensaje e = ExtractorEntidades.Extraer(NormalizadorTexto.Normalizar("PED-000003 guía EL261105000006 sku lav-bri-001"), sistema);
        Assert.Equal(3, e.IdPedido);
        Assert.Equal("EL261105000006", e.Guia);
        Assert.Equal("LAV-BRI-001", e.Sku);

        e = ExtractorEntidades.Extraer(NormalizadorTexto.Normalizar("de DOM-05 a ALM-NTE con CLM-201 por el tramo 41"), sistema);
        Assert.Equal(2, e.CantidadNodos);
        Assert.Equal("DOM-05", e.Nodo(0).Codigo);   // el orden de aparición distingue origen y destino
        Assert.Equal("ALM-NTE", e.Nodo(1).Codigo);
        Assert.Equal("CLM-201", e.Vehiculo!.Placa);
        Assert.Equal(41, e.IdTramo);

        e = ExtractorEntidades.Extraer(NormalizadorTexto.Normalizar("pedidos entregados del cliente Ana"), sistema);
        Assert.Equal(EstadoPedido.Entregado, e.EstadoPedido);
        Assert.Equal("Ana Martínez López", e.Cliente!.Nombre);

        e = ExtractorEntidades.Extraer(NormalizadorTexto.Normalizar("pedido 7"), sistema);
        Assert.Equal(7, e.IdPedido);
    }

    [Fact]
    public void Contexto_EntiendePreguntasDeSeguimiento()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        AsistenteElectro asistente = new AsistenteElectro(bd.AbrirSistema());

        asistente.Responder("¿Cómo va el pedido PED-000003?");
        RespuestaAsistente historial = asistente.Responder("¿y su historial?");
        Assert.Equal(Intencion.HistorialPedido, historial.Intencion);
        Assert.Contains("PED-000003", historial.Texto, StringComparison.Ordinal);

        asistente.Responder("cual es la ruta de CLM-201");
        Assert.Equal(Intencion.RutaVehiculo, asistente.Responder("¿y la de CLM-101?").Intencion);

        asistente.Contexto.Reiniciar();
        Assert.Null(asistente.Contexto.IdPedido);
    }

    [Fact]
    public void Respaldo_SugiereYTrasDosFallosMuestraElMenu()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        AsistenteElectro asistente = new AsistenteElectro(bd.AbrirSistema());

        RespuestaAsistente primera = asistente.Responder("asdfgh qwerty");
        Assert.True(primera.EsFallback);
        Assert.NotEmpty(primera.Sugerencias);

        RespuestaAsistente segunda = asistente.Responder("zzz yyy");
        Assert.True(segunda.EsFallback);
        Assert.Contains("Puedo ayudarle de dos maneras", segunda.Texto, StringComparison.Ordinal);

        Assert.False(asistente.Responder("hola").EsFallback);
        Assert.Equal(0, asistente.Contexto.FallosSeguidos);
    }

    [Fact]
    public void Datos_CaminoInalcanzablesProductoYResumenCoincidenConElDml()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        AsistenteElectro asistente = new AsistenteElectro(bd.AbrirSistema());

        string camino = asistente.Responder("cuanto tarda de ALM-NTE a DOM-05").Texto;
        Assert.Contains("ALM-NTE → ACO-CEN → ALM-SUR → DOM-05", camino, StringComparison.Ordinal);   // Tabla 48 del reporte
        Assert.Contains("26 min", camino, StringComparison.Ordinal);
        Assert.Contains("10.5 km", camino, StringComparison.Ordinal);

        Assert.Contains("inalcanzable", asistente.Responder("ruta de ALM-NTE a DOM-09").Texto, StringComparison.Ordinal);
        Assert.Contains("Tramo 41", asistente.Responder("hay tramos cerrados").Texto, StringComparison.Ordinal);
        Assert.Contains("$8,999.00", asistente.Responder("precio de LAV-BRI-001").Texto, StringComparison.Ordinal);
        Assert.Contains("Pedidos: 12", asistente.Responder("dame un resumen general").Texto, StringComparison.Ordinal);

        RespuestaAsistente lavadora = asistente.Responder("cuanto cuesta la lavadora");
        Assert.DoesNotContain("Secadora", lavadora.Texto, StringComparison.Ordinal);   // primero por nombre
        Assert.Contains("LAV-BRI-001", lavadora.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Datos_RutasPlanificadasCoincidenConLaTabla49()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Asignacion.AsignarSiguienteLote(10);
        sistema.Rutas.PlanificarRutaVehiculo(1);
        sistema.Rutas.PlanificarRutaVehiculo(3);
        AsistenteElectro asistente = new AsistenteElectro(sistema);

        string activas = asistente.Responder("que rutas estan activas").Texto;
        Assert.Contains("CLM-101: 4 parada(s), 32 min, 12.2 km", activas, StringComparison.Ordinal);
        Assert.Contains("CLM-201: 4 parada(s), 47 min, 17.7 km", activas, StringComparison.Ordinal);

        string ruta = asistente.Responder("cual es la ruta de CLM-201").Texto;
        Assert.Contains("Inalcanzables: DOM-09", ruta, StringComparison.Ordinal);

        string guia = asistente.Responder("rastrear guia EL261105000006").Texto;
        Assert.Contains("CLM-201", guia, StringComparison.Ordinal);
    }

    [Fact]
    public void EsDeSoloLectura_NoCambiaElArchivoDeLaBase()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        string antes = Huella(bd.Ruta);

        AsistenteElectro asistente = new AsistenteElectro(sistema);
        foreach (DefinicionIntencion definicion in ClasificadorIntenciones.Definiciones)
        {
            RespuestaAsistente respuesta = asistente.Responder(definicion.Ejemplo);
            foreach (string sugerencia in respuesta.Sugerencias)
            {
                asistente.Responder(sugerencia);
            }
        }

        Assert.Equal(antes, Huella(bd.Ruta));
    }

    private static string Huella(string ruta)
    {
        using FileStream archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Convert.ToHexString(SHA256.HashData(archivo));
    }
}
