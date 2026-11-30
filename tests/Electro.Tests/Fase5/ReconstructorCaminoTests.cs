// Ruta: tests/Electro.Tests/Fase5/ReconstructorCaminoTests.cs · Responsable: B
using System;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Grafos;
using Xunit;

namespace Electro.Tests.Fase5;

public class ReconstructorCaminoTests
{
    [Fact]
    public void Reconstruir_DevuelveElCaminoDeOrigenADestino()
    {
        int[] predecesores = { -1, 2, 0, 1, 3, -1 };
        double[] distancias = { 0, 3, 1, 4, 7, double.PositiveInfinity };

        ResultadoCamino camino = ReconstructorCamino.Reconstruir(predecesores, distancias, 0, 4);

        Assert.True(camino.Alcanzable);
        Assert.Equal(new[] { 0, 2, 1, 3, 4 }, camino.Nodos);
        Assert.Equal(7, camino.CostoTotal);
        Assert.Equal(5, camino.ProfundidadRecursion);
    }

    [Fact]
    public void DestinoIgualAlOrigen_CaminoDeUnNodo()
    {
        ResultadoCamino camino = ReconstructorCamino.Reconstruir(new[] { -1, 0 }, new double[] { 0, 2 }, 0, 0);

        Assert.Equal(new[] { 0 }, camino.Nodos);
        Assert.Equal(0, camino.CostoTotal);
    }

    [Fact]
    public void Inalcanzable_ResultadoExplicito()
    {
        ResultadoCamino camino = ReconstructorCamino.Reconstruir(new[] { -1, -1 }, new[] { 0, double.PositiveInfinity }, 0, 1);

        Assert.False(camino.Alcanzable);
        Assert.Equal(0, camino.Longitud);
        Assert.Contains("No existe un camino", camino.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void PredecesoresCorruptos_SeDetectanSinDesbordarLaPila()
    {
        int[] ciclo = { -1, 2, 1 };                       // 1 ↔ 2 sin llegar al origen
        double[] distancias = { 0, 5, 5 };

        Assert.Throws<ElectroException>(() => ReconstructorCamino.Reconstruir(ciclo, distancias, 0, 1));
        Assert.Throws<ElectroException>(() => ReconstructorCamino.Reconstruir(new[] { -1, -1 }, new double[] { 0, 3 }, 0, 1));
    }

    [Fact]
    public void Argumentos_Invalidos_Lanzan()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReconstructorCamino.Reconstruir(new[] { -1 }, new double[] { 0 }, 0, 3));
        Assert.Throws<DatosInvalidosException>(() => ReconstructorCamino.Reconstruir(new[] { -1, 0 }, new double[] { 0 }, 0, 0));
    }

    [Fact]
    public void HojaDeRuta_IncluyeRecorridoGuiasEInalcanzables()
    {
        GrafoLogistico grafo = GrafoPrueba.Crear();
        DestinoEntrega[] destinos = { new DestinoEntrega(4, 50), new DestinoEntrega(3, 51), new DestinoEntrega(5, 52) };
        RutaPlanificada ruta = VecinoMasCercano.Planificar(grafo, 1, 0, destinos, destinos.Length);

        HojaDeRuta hoja = GeneradorHojaDeRuta.Generar(grafo, ruta, "CLM-101", new DateTime(2026, 11, 6, 8, 0, 0), id => "G" + id);
        string texto = hoja.ATexto();

        Assert.Equal(2, hoja.CantidadTramos);
        Assert.Equal("A → C → B → D", hoja.Tramos[0].Recorrido);
        Assert.Equal("G51", hoja.Tramos[0].NumeroGuia);
        Assert.Equal("D → E", hoja.Tramos[1].Recorrido);
        Assert.Equal(1, hoja.CantidadInalcanzables);
        Assert.Contains("[guía G52]", hoja.Inalcanzables[0], StringComparison.Ordinal);
        Assert.Contains("INALCANZABLES", texto, StringComparison.Ordinal);
        Assert.Contains("Total: 7 min", texto, StringComparison.Ordinal);
    }
}
