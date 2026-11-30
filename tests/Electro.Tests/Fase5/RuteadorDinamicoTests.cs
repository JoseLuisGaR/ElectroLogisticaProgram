// Ruta: tests/Electro.Tests/Fase5/RuteadorDinamicoTests.cs · Responsable: A
using Electro.Core.Comun;
using Electro.Core.Grafos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase5;

public class RuteadorDinamicoTests
{
    private static (GrafoLogistico Grafo, RuteadorDinamico Ruteador, RutaPlanificada Ruta) Preparar()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        RuteadorDinamico ruteador = new RuteadorDinamico(grafo);
        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 1, 0, new[] { new DestinoEntrega(3, 10) }, 1);   // A → D
        ruta.IdRuta = 1;
        ruteador.Registrar(ruta);
        return (grafo, ruteador, ruta);
    }

    [Fact]
    public void CerrarTramoDelCamino_AfectaYRecalcula()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, _) = Preparar();
        grafo.CerrarTramo(104);   // B → D, parte del camino A→C→B→D

        ResultadoRecalculo r = ruteador.CalcularRecalculo(104, 1, TipoCambioTramo.Cierre);

        Assert.Equal(1, r.CantidadAfectadas);
        Assert.Equal(4, r.RutasAnteriores[0].CostoTotal);
        Assert.Equal(6, r.RutasNuevas[0].CostoTotal);    // ahora A→C→D
    }

    [Fact]
    public void CerrarTramoFueraDelCamino_NoAfecta()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, _) = Preparar();
        grafo.CerrarTramo(106);   // D → E: no está en el camino a D

        ResultadoRecalculo r = ruteador.CalcularRecalculo(106, 3, TipoCambioTramo.Cierre);

        Assert.Equal(0, r.CantidadAfectadas);
        Assert.Equal(1, r.RutasEvaluadas);
    }

    [Fact]
    public void BajarCostoDeTramoQueMejora_Afecta()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, _) = Preparar();
        grafo.CambiarCosto(105, 1);   // C → D baja de 5 a 1: A→C→D cuesta 2 < 4

        ResultadoRecalculo r = ruteador.CalcularRecalculo(105, 5, TipoCambioTramo.CambioCosto);

        Assert.Equal(1, r.CantidadAfectadas);
        Assert.Equal(2, r.RutasNuevas[0].CostoTotal);
    }

    [Fact]
    public void BajarCostoSinMejorarDestinos_NoAfecta()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, _) = Preparar();
        grafo.CambiarCosto(105, 4);   // C → D baja de 5 a 4: A→C→D cuesta 5, no mejora 4

        ResultadoRecalculo r = ruteador.CalcularRecalculo(105, 5, TipoCambioTramo.CambioCosto);

        Assert.Equal(0, r.CantidadAfectadas);
    }

    [Fact]
    public void SubirCostoDeTramoAjeno_NoAfecta_YCostoIgualNoEsCambio()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, RutaPlanificada ruta) = Preparar();
        grafo.CambiarCosto(101, 40);   // A → B directo no está en el camino

        Assert.Equal(0, ruteador.CalcularRecalculo(101, 4, TipoCambioTramo.CambioCosto).CantidadAfectadas);
        Assert.False(ruteador.EsAfectada(ruta, grafo.BuscarTramo(101)!, 40, TipoCambioTramo.CambioCosto));
    }

    [Fact]
    public void AbrirTramoHaciaDestinoInalcanzable_Afecta()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        grafo.AgregarArista(108, 4, 6, 1, 1, habilitada: false);   // D → F cerrado
        RuteadorDinamico ruteador = new RuteadorDinamico(grafo);
        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 1, 0, new[] { new DestinoEntrega(5, 1) }, 1);
        ruta.IdRuta = 7;
        ruteador.Registrar(ruta);
        Assert.Equal(1, ruta.CantidadInalcanzables);

        grafo.AbrirTramo(108);
        ResultadoRecalculo r = ruteador.CalcularRecalculo(108, 1, TipoCambioTramo.Apertura);

        Assert.Equal(1, r.CantidadAfectadas);
        Assert.Equal(0, r.RutasNuevas[0].CantidadInalcanzables);
        Assert.Equal(5, r.RutasNuevas[0].CostoTotal);   // A→C→B→D→F
    }

    [Fact]
    public void RefrescarArboles_ActualizaRutasNoAfectadasCuyoArbolCambio()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, RutaPlanificada ruta) = Preparar();
        Assert.True(ruta.ArbolesUsados[0].TramoEnArbol(106));    // D → E está en el árbol (E no es destino)
        grafo.CerrarTramo(106);

        int refrescadas = ruteador.RefrescarArboles(106, 3, TipoCambioTramo.Cierre);

        RutaPlanificada actual = ruteador.Buscar(1)!;
        Assert.Equal(1, refrescadas);
        Assert.NotSame(ruta, actual);
        Assert.Equal(1, actual.IdRuta);
        Assert.False(actual.ArbolesUsados[0].TramoEnArbol(106));
        Assert.Equal(ruta.CostoTotal, actual.CostoTotal);
    }

    [Fact]
    public void Registro_ReemplazarQuitarYDuplicados()
    {
        (GrafoLogistico grafo, RuteadorDinamico ruteador, RutaPlanificada ruta) = Preparar();
        RutaPlanificada otra = VecinoMasCercano.Planificar(grafo, 2, 0, new[] { new DestinoEntrega(4, 11) }, 1);
        otra.IdRuta = 2;

        ruteador.Reemplazar(1, otra);
        Assert.Same(otra, ruteador.BuscarPorVehiculo(2));
        Assert.Null(ruteador.BuscarPorVehiculo(1));
        Assert.Throws<DatosInvalidosException>(() => ruteador.Registrar(otra));
        Assert.Throws<EntidadNoEncontradaException>(() => ruteador.Reemplazar(99, ruta));
        Assert.True(ruteador.Quitar(2));
        Assert.Equal(0, ruteador.CantidadRutas);
    }

    [Fact]
    public void Servicio_EscenarioCompletoSobreElDml()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        sistema.Asignacion.AsignarSiguienteLote(20);
        RutaPlanificada norte = sistema.Rutas.PlanificarRutaVehiculo(1);
        RutaPlanificada sur = sistema.Rutas.PlanificarRutaVehiculo(3);
        Assert.Equal(0, norte.CantidadInalcanzables);
        Assert.Equal(1, sur.CantidadInalcanzables);    // DOM-09: su único acceso (tramo 41) está cerrado

        ResultadoRecalculo cierre = sistema.Rutas.CerrarTramo(3);    // ALM-NTE → DOM-03, primer tramo de la ruta norte
        Assert.Equal(1, cierre.CantidadAfectadas);
        Assert.Equal(norte.IdRuta, cierre.RutasAnteriores[0].IdRuta);
        Assert.True(cierre.RutasNuevas[0].CostoTotal >= norte.CostoTotal);

        ResultadoRecalculo apertura = sistema.Rutas.AbrirTramo(41);
        Assert.Equal(1, apertura.CantidadAfectadas);
        Assert.Equal(0, apertura.RutasNuevas[0].CantidadInalcanzables);

        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.AbrirTramo(41));
        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.CambiarCostoTramo(1, sistema.Memoria.Grafo.BuscarTramo(1)!.Costo));
        Assert.Throws<EntidadNoEncontradaException>(() => sistema.Rutas.CerrarTramo(999));

        // Persistencia: al reabrir, el grafo y las rutas activas coinciden con lo confirmado.
        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.False(reabierto.Memoria.Grafo.BuscarTramo(3)!.Habilitada);
        Assert.True(reabierto.Memoria.Grafo.BuscarTramo(41)!.Habilitada);
        Assert.Equal(2, reabierto.Memoria.Ruteador.CantidadRutas);
        Assert.Equal(2, bd.Contar("SELECT COUNT(*) FROM rutas WHERE estado = 'RECALCULADA'"));
        Assert.Equal(0, reabierto.Memoria.Ruteador.BuscarPorVehiculo(3)!.CantidadInalcanzables);
    }
}
