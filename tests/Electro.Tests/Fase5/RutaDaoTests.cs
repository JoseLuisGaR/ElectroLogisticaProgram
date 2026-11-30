// Ruta: tests/Electro.Tests/Fase5/RutaDaoTests.cs · Responsable: C
using System;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;
using Xunit.Abstractions;

namespace Electro.Tests.Fase5;

public class RutaDaoTests
{
    private readonly ITestOutputHelper _salida;

    public RutaDaoTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    [Fact]
    public void RedDao_TramosConEstadoYCostoActual()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        RedDao red = new RedDao(bd.Fabrica);

        ArregloDinamico<RegistroTramo> tramos = red.ObtenerTramos();
        new EjecutorTransaccional(bd.Fabrica).Ejecutar((c, t) =>
        {
            red.ActualizarCosto(c, t, 1, 12.5, BaseDatosTemporal.FechaPruebas);
            red.CambiarHabilitado(c, t, 2, false, BaseDatosTemporal.FechaPruebas);
        });

        Assert.Equal(42, tramos.Cantidad);
        Assert.False(tramos[40].Habilitado);     // tramo 41 cerrado en el DML
        Assert.Equal(12.5, red.ObtenerTramos()[0].Costo);
        Assert.False(red.ObtenerTramos()[1].Habilitado);
        Assert.Throws<EntidadNoEncontradaException>(() =>
            new EjecutorTransaccional(bd.Fabrica).Ejecutar((c, t) => red.ActualizarCosto(c, t, 999, 1, BaseDatosTemporal.FechaPruebas)));
    }

    [Fact]
    public void TrazaDijkstraSobreElDml_DesdeAlmacenNorte()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        GrafoLogistico grafo = sistema.Memoria.Grafo;

        ResultadoDijkstra r = sistema.Rutas.CalcularDesde(1, registrarTraza: true);
        _salida.WriteLine(ExportadorTrazaDijkstra.ATablaMarkdown(grafo, r));

        Assert.Equal(14, grafo.CantidadNodos);
        Assert.Equal(42, grafo.CantidadAristas);
        Assert.Equal(13, r.Iteraciones);
        Assert.Equal(26, r.Distancias[grafo.IndiceDe(10)]);                       // DOM-05
        ResultadoCamino aDom05 = r.CaminoA(grafo.IndiceDe(10));
        Assert.Equal(new[] { 0, 2, 1, 9 }, aDom05.Nodos);                         // ALM-NTE → ACO-CEN → ALM-SUR → DOM-05
        Assert.Equal(10.5, r.DistanciaKmA(grafo.IndiceDe(10), grafo), 9);
        Assert.False(r.CaminoA(grafo.IndiceDe(14)).Alcanzable);                   // DOM-09 aislado
    }

    [Fact]
    public void InsertarRuta_GuardaParadasEnOrdenEInalcanzablesAlFinal()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Asignacion.AsignarSiguienteLote(20);

        RutaPlanificada ruta = sistema.Rutas.PlanificarRutaVehiculo(3);
        ArregloDinamico<RegistroParada> paradas = new RutaDao(bd.Fabrica).ObtenerParadas(ruta.IdRuta);

        Assert.Equal(ruta.CantidadParadas + ruta.CantidadInalcanzables, paradas.Cantidad);
        for (int i = 0; i < paradas.Cantidad; i++)
        {
            Assert.Equal(i + 1, paradas[i].Orden);
        }
        Assert.Equal("INALCANZABLE", paradas[paradas.Cantidad - 1].EstadoEntrega);
        Assert.Equal(14, paradas[paradas.Cantidad - 1].IdNodo);
        Assert.Equal(ruta.CostoTotal, paradas[ruta.CantidadParadas - 1].CostoAcumulado, 9);
        Assert.Equal("PENDIENTE", paradas[0].EstadoEntrega);
        Assert.Equal(1, new RutaDao(bd.Fabrica).ObtenerRutasActivas().Cantidad);
    }

    [Fact]
    public void PlanificarDosVeces_LaAnteriorQuedaRecalculadaConTrazabilidad()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Asignacion.AsignarSiguienteLote(20);

        RutaPlanificada primera = sistema.Rutas.PlanificarRutaVehiculo(1);
        RutaPlanificada segunda = sistema.Rutas.PlanificarRutaVehiculo(1);

        Assert.Equal("RECALCULADA", bd.Escalar($"SELECT estado FROM rutas WHERE id_ruta = {primera.IdRuta}"));
        Assert.Equal(primera.IdRuta, bd.Contar($"SELECT id_ruta_anterior FROM rutas WHERE id_ruta = {segunda.IdRuta}"));
        Assert.Equal(1, sistema.Memoria.Ruteador.CantidadRutas);
    }

    [Fact]
    public void PlanificarVehiculoSinEnvios_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.PlanificarRutaVehiculo(2));
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Rutas.PlanificarRutaVehiculo(99));
    }

    [Fact]
    public void HojaDeRuta_IncluyeGuias()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Asignacion.AsignarSiguienteLote(20);
        RutaPlanificada ruta = sistema.Rutas.PlanificarRutaVehiculo(1);

        HojaDeRuta hoja = sistema.Rutas.HojaDeRuta(ruta.IdRuta);

        Assert.Equal("CLM-101", hoja.Vehiculo);
        Assert.StartsWith("EL", hoja.Tramos[0].NumeroGuia, StringComparison.Ordinal);
        Assert.Contains("ALM-NTE", hoja.Origen, StringComparison.Ordinal);
    }
}
