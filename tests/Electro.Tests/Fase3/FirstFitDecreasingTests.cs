// Ruta: tests/Electro.Tests/Fase3/FirstFitDecreasingTests.cs · Responsable: A
using System;
using Electro.Core.Asignacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Xunit;

namespace Electro.Tests.Fase3;

public class FirstFitDecreasingTests
{
    private static Paquete P(long id, double volumen, double peso) =>
        new Paquete(id, $"EL261106{id:000000}", id, peso, volumen, 6, EstadoEnvio.Preparacion, 3);

    private static FlotaVehicular Flota(params (double Volumen, double Peso)[] capacidades)
    {
        FlotaVehicular flota = new FlotaVehicular();
        for (int i = 0; i < capacidades.Length; i++)
        {
            flota.Agregar(new Vehiculo(i + 1, $"V-{i + 1}", "Prueba", capacidades[i].Volumen, capacidades[i].Peso, 1));
        }
        return flota;
    }

    [Fact]
    public void OrdenaPorVolumenDescendenteYUsaElPrimeroQueSirve()
    {
        FlotaVehicular flota = Flota((1.0, 1000), (1.0, 1000));
        Paquete[] paquetes = { P(1, 0.2, 10), P(2, 0.7, 10), P(3, 0.5, 10), P(4, 0.3, 10) };

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, paquetes.Length, flota);

        // Orden: 0.7, 0.5, 0.3, 0.2 → V1 = 0.7 + 0.3; V2 = 0.5 + 0.2.
        Assert.Equal(new long[] { 2, 3, 4, 1 }, Ids(r));
        Assert.Equal(1.0, r.VolumenAsignadoA(1), 9);
        Assert.Equal(0.7, r.VolumenAsignadoA(2), 9);
        Assert.Equal(2, r.VehiculosUsados);
        Assert.Equal(0, r.CantidadNoAsignados);
    }

    [Fact]
    public void Esc06_RespetaVolumenYPesoALaVez()
    {
        // V1 tiene volumen de sobra pero poco peso: el paquete pesado debe ir a V2.
        FlotaVehicular flota = Flota((10.0, 100), (2.0, 2000));
        Paquete[] paquetes = { P(1, 1.5, 900), P(2, 1.0, 50), P(3, 0.4, 60) };

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, paquetes.Length, flota);

        foreach (AsignacionPaquete a in r.Asignaciones)
        {
            Assert.True(r.VolumenAsignadoA(a.Vehiculo.Id) <= a.Vehiculo.CapacidadVolumenM3 + 1e-9);
            Assert.True(r.PesoAsignadoA(a.Vehiculo.Id) <= a.Vehiculo.CapacidadPesoKg + 1e-9);
        }
        Assert.Equal(2, Asignado(r, 1).Id);
        Assert.Equal(1, Asignado(r, 2).Id);
        Assert.Equal(2, Asignado(r, 3).Id);
    }

    [Fact]
    public void PaqueteQueNoCabeEnNinguno_QuedaSinAsignar()
    {
        FlotaVehicular flota = Flota((1.0, 100), (1.0, 100));
        Paquete[] paquetes = { P(1, 1.5, 10), P(2, 0.9, 10), P(3, 0.9, 10), P(4, 0.9, 10) };

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, paquetes.Length, flota);

        Assert.Equal(2, r.CantidadAsignados);
        Assert.Equal(2, r.CantidadNoAsignados);
        Assert.Contains(r.NoAsignados, p => p.IdEnvio == 1);
    }

    [Fact]
    public void ConsideraLaCargaActualYNoModificaLaFlota()
    {
        FlotaVehicular flota = Flota((1.0, 100), (1.0, 100));
        Vehiculo v1 = flota.Buscar(1)!;
        v1.Cargar(0.8, 50);
        Paquete[] paquetes = { P(1, 0.5, 10) };

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, 1, flota);

        Assert.Equal(2, r.Asignaciones[0].Vehiculo.Id);
        Assert.Equal(0.8, v1.VolumenUsadoM3, 9);
        Assert.Equal(0, flota.Buscar(2)!.VolumenUsadoM3);
    }

    [Fact]
    public void NoModificaElArregloDeEntrada()
    {
        Paquete[] paquetes = { P(1, 0.1, 1), P(2, 0.9, 1), P(3, 0.5, 1) };

        FirstFitDecreasing.Asignar(paquetes, paquetes.Length, Flota((5, 100)));

        Assert.Equal(new long[] { 1, 2, 3 }, new[] { paquetes[0].IdEnvio, paquetes[1].IdEnvio, paquetes[2].IdEnvio });
    }

    [Fact]
    public void SinPaquetesOSinVehiculos()
    {
        ResultadoAsignacion vacio = FirstFitDecreasing.Asignar(Array.Empty<Paquete>(), 0, Flota((1, 1)));
        ResultadoAsignacion sinFlota = FirstFitDecreasing.Asignar(new[] { P(1, 0.1, 1) }, 1, new FlotaVehicular());

        Assert.Equal(0, vacio.CantidadAsignados);
        Assert.Equal(0, vacio.VehiculosUsados);
        Assert.Equal(1, sinFlota.CantidadNoAsignados);
    }

    [Fact]
    public void CantidadFueraDeRango_Lanza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstFitDecreasing.Asignar(new[] { P(1, 0.1, 1) }, 2, Flota((1, 1))));
    }

    [Fact]
    public void InstanciaClasica_FfdUsaElOptimoCuandoElOrdenAyuda()
    {
        // Volúmenes {0.5, 0.7, 0.5, 0.2, 0.4, 0.2, 0.5, 0.1, 0.6} con capacidad 1.0:
        // la suma es 3.7, así que el óptimo usa al menos 4 vehículos; FFD obtiene 4.
        FlotaVehicular flota = Flota((1, 999), (1, 999), (1, 999), (1, 999), (1, 999), (1, 999));
        double[] volumenes = { 0.5, 0.7, 0.5, 0.2, 0.4, 0.2, 0.5, 0.1, 0.6 };
        Paquete[] paquetes = new Paquete[volumenes.Length];
        for (int i = 0; i < volumenes.Length; i++)
        {
            paquetes[i] = P(i + 1, volumenes[i], 1);
        }

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, paquetes.Length, flota);

        Assert.Equal(4, r.VehiculosUsados);
        Assert.Equal(0, r.CantidadNoAsignados);
    }

    [Fact]
    public void FiltroPorAlmacen_SoloUsaVehiculosDeEseAlmacen()
    {
        FlotaVehicular flota = new FlotaVehicular();
        flota.Agregar(new Vehiculo(1, "NTE-1", "Norte", 10, 1000, idAlmacenBase: 1));
        flota.Agregar(new Vehiculo(2, "SUR-1", "Sur", 10, 1000, idAlmacenBase: 2));
        Paquete[] paquetes = { P(1, 0.5, 10), P(2, 0.4, 10) };

        ResultadoAsignacion r = FirstFitDecreasing.Asignar(paquetes, paquetes.Length, flota, idAlmacenBase: 2);

        Assert.Equal(2, r.CantidadAsignados);
        Assert.All(r.Asignaciones, a => Assert.Equal(2, a.Vehiculo.Id));
    }

    private static long[] Ids(ResultadoAsignacion r)
    {
        long[] ids = new long[r.CantidadAsignados];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = r.Asignaciones[i].Paquete.IdEnvio;
        }
        return ids;
    }

    private static Vehiculo Asignado(ResultadoAsignacion r, long idEnvio)
    {
        foreach (AsignacionPaquete a in r.Asignaciones)
        {
            if (a.Paquete.IdEnvio == idEnvio)
            {
                return a.Vehiculo;
            }
        }
        throw new InvalidOperationException($"El envío {idEnvio} no se asignó.");
    }
}
