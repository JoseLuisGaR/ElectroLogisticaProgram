// Ruta: tests/Electro.Tests/Fase5/VecinoMasCercanoTests.cs · Responsable: A
using System;
using Electro.Core.Comun;
using Electro.Core.Grafos;
using Xunit;

namespace Electro.Tests.Fase5;

public class VecinoMasCercanoTests
{
    [Fact]
    public void Planificar_EligeSiempreElDestinoPendienteMasCercano()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        // Desde A: B cuesta 3 y E cuesta 7 → primero B; desde B: E cuesta 4 (B→D→E).
        DestinoEntrega[] destinos = { new DestinoEntrega(4, 1), new DestinoEntrega(1, 2) };

        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 9, 0, destinos, 2);

        Assert.Equal(2, ruta.CantidadParadas);
        Assert.Equal(1, ruta.Paradas[0].IndiceNodo);
        Assert.Equal(3, ruta.Paradas[0].CostoDesdeAnterior);
        Assert.Equal(4, ruta.Paradas[1].IndiceNodo);
        Assert.Equal(4, ruta.Paradas[1].CostoDesdeAnterior);
        Assert.Equal(7, ruta.Paradas[1].CostoAcumulado);
        Assert.Equal(7, ruta.CostoTotal);
        Assert.Equal(2, ruta.CantidadArboles);
        Assert.Equal(0, ruta.CantidadInalcanzables);
        Assert.Equal(9, ruta.IdVehiculo);
    }

    [Fact]
    public void DestinoInalcanzable_SeReportaYNoDetieneLaRuta()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        DestinoEntrega[] destinos = { new DestinoEntrega(5, 7), new DestinoEntrega(3, 8) };

        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 1, 0, destinos, 2);

        Assert.Equal(1, ruta.CantidadParadas);
        Assert.Equal(3, ruta.Paradas[0].IndiceNodo);
        Assert.Equal(1, ruta.CantidadInalcanzables);
        Assert.Equal(7, ruta.Inalcanzables[0].IdEnvio);
    }

    [Fact]
    public void DosEnviosAlMismoNodo_LaSegundaParadaCuestaCero()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        DestinoEntrega[] destinos = { new DestinoEntrega(3, 1), new DestinoEntrega(3, 2) };

        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 1, 0, destinos, 2);

        Assert.Equal(2, ruta.CantidadParadas);
        Assert.Equal(0, ruta.Paradas[1].CostoDesdeAnterior);
        Assert.Equal(new[] { 3 }, ruta.Paradas[1].Camino.Nodos);
    }

    [Fact]
    public void ReconstruirConOrden_RespetaElOrdenGuardado()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        DestinoEntrega[] orden = { new DestinoEntrega(4, 1), new DestinoEntrega(1, 2), new DestinoEntrega(5, 3) };

        RutaPlanificada ruta = VecinoMasCercano.ReconstruirConOrden(grafo, 1, 0, orden, 3);

        Assert.Equal(1, ruta.CantidadParadas);
        Assert.Equal(4, ruta.Paradas[0].IndiceNodo);     // E primero aunque B esté más cerca
        Assert.Equal(7, ruta.Paradas[0].CostoDesdeAnterior);
        Assert.Equal(2, ruta.CantidadInalcanzables);      // E no tiene salidas: B y F quedan inalcanzables
        Assert.Equal(3, ruta.Destinos().Length);
    }

    [Fact]
    public void SinDestinos_RutaVaciaConUnArbol()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        RutaPlanificada planificada = VecinoMasCercano.Planificar(grafo, 1, 0, Array.Empty<DestinoEntrega>(), 0);
        RutaPlanificada reconstruida = VecinoMasCercano.ReconstruirConOrden(grafo, 1, 0, Array.Empty<DestinoEntrega>(), 0);

        Assert.Equal(0, planificada.CantidadParadas);
        Assert.Equal(0, planificada.CostoTotal);
        Assert.Equal(1, reconstruida.CantidadArboles);
    }

    [Fact]
    public void DestinoFueraDelGrafo_Lanza()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();

        Assert.Throws<DatosInvalidosException>(() => VecinoMasCercano.Planificar(grafo, 1, 0, new[] { new DestinoEntrega(99, null) }, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => VecinoMasCercano.Planificar(grafo, 1, 42, Array.Empty<DestinoEntrega>(), 0));
    }
}
