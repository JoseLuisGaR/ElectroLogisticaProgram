// Ruta: tests/Electro.Tests/Fase2/DominioLogisticaTests.cs · Responsable: A
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Xunit;

namespace Electro.Tests.Fase2;

public class DominioLogisticaTests
{
    private static Vehiculo NuevoVehiculo(long id, double volumen = 10, double peso = 1000) =>
        new Vehiculo(id, $"COA-{id:000}", "Camioneta", volumen, peso, 1);

    [Fact]
    public void Vehiculo_CargarYDescargar_ActualizaCapacidadLibre()
    {
        Vehiculo v = NuevoVehiculo(1);
        v.Cargar(4, 300);
        v.Cargar(6, 700);

        Assert.Equal(0, v.VolumenLibreM3, 9);
        Assert.Equal(0, v.PesoLibreKg, 9);
        Assert.False(v.Cabe(0.001, 1));

        v.Descargar(6, 700);
        Assert.Equal(6, v.VolumenLibreM3, 9);
        Assert.True(v.Cabe(6, 700));
    }

    [Fact]
    public void Vehiculo_ExcederVolumenOPeso_Lanza()
    {
        Vehiculo v = NuevoVehiculo(1, volumen: 2, peso: 100);

        Assert.Throws<DatosInvalidosException>(() => v.Cargar(3, 10));
        Assert.Throws<DatosInvalidosException>(() => v.Cargar(1, 101));
        Assert.Equal(0, v.VolumenUsadoM3);
    }

    [Fact]
    public void Vehiculo_DescargarMasDeLoCargado_Lanza()
    {
        Vehiculo v = NuevoVehiculo(1);
        v.Cargar(1, 10);

        Assert.Throws<DatosInvalidosException>(() => v.Descargar(2, 10));
    }

    [Fact]
    public void Flota_AgregarBuscarQuitar_MantieneEnlaces()
    {
        FlotaVehicular flota = new FlotaVehicular();
        Vehiculo a = NuevoVehiculo(1);
        Vehiculo b = NuevoVehiculo(2);
        Vehiculo c = NuevoVehiculo(3);
        flota.Agregar(a);
        flota.Agregar(b);
        flota.Agregar(c);

        Assert.Same(b, flota.Buscar(2));
        Assert.True(flota.Quitar(2));
        Assert.Null(b.Siguiente);
        Assert.Same(c, a.Siguiente);
        Assert.Equal(new long[] { 1, 3 }, Ids(flota));

        Assert.True(flota.Quitar(3));
        flota.Agregar(NuevoVehiculo(4));
        Assert.Equal(new long[] { 1, 4 }, Ids(flota));
        Assert.False(flota.Quitar(99));
    }

    [Fact]
    public void Flota_VehiculoDuplicado_Lanza()
    {
        FlotaVehicular flota = new FlotaVehicular();
        flota.Agregar(NuevoVehiculo(1));

        Assert.Throws<DatosInvalidosException>(() => flota.Agregar(NuevoVehiculo(1)));
    }

    [Fact]
    public void Flota_VaciarCargas_ReiniciaTodos()
    {
        FlotaVehicular flota = new FlotaVehicular();
        Vehiculo a = NuevoVehiculo(1);
        flota.Agregar(a);
        a.Cargar(2, 20);

        flota.VaciarCargas();

        Assert.Equal(0, a.VolumenUsadoM3);
        Assert.Equal(0, a.PesoUsadoKg);
    }

    [Fact]
    public void Nodo_Salidas_RecorreLaListaYFiltraCerradas()
    {
        NodoDistribucion origen = new NodoDistribucion(1, "ALM-1", "Almacén", TipoNodo.AlmacenCentral, "25700");
        NodoDistribucion d1 = new NodoDistribucion(2, "DOM-1", "Domicilio 1", TipoNodo.Domicilio, "25710");
        NodoDistribucion d2 = new NodoDistribucion(3, "DOM-2", "Domicilio 2", TipoNodo.Domicilio, "25720");
        origen.EnlazarSalida(new AristaVial(10, origen, d1, 2.5, 6, habilitada: true));
        origen.EnlazarSalida(new AristaVial(11, origen, d2, 4.0, 9, habilitada: false));

        Assert.Equal(2, origen.GradoSalida);
        Assert.Single(origen.Salidas());
        Assert.Equal(2, new List<AristaVial>(origen.Salidas(soloHabilitadas: false)).Count);
    }

    [Fact]
    public void Arista_CostoNoPositivoOLazo_Lanza()
    {
        NodoDistribucion a = new NodoDistribucion(1, "A", "A", TipoNodo.CentroAcopio, "25700");
        NodoDistribucion b = new NodoDistribucion(2, "B", "B", TipoNodo.CentroAcopio, "25700");

        Assert.Throws<DatosInvalidosException>(() => new AristaVial(1, a, b, 1, 0, true));
        Assert.Throws<DatosInvalidosException>(() => new AristaVial(1, a, a, 1, 1, true));
    }

    [Fact]
    public void Nodo_CodigoPostalInvalido_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() => new NodoDistribucion(1, "A", "A", TipoNodo.Domicilio, "257"));
    }

    private static long[] Ids(FlotaVehicular flota)
    {
        List<long> ids = new List<long>();
        foreach (Vehiculo v in flota)
        {
            ids.Add(v.Id);
        }
        return ids.ToArray();
    }
}
