// Ruta: tests/Electro.Tests/Fase8/CapacidadAlmacenTests.cs · Responsable: C
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase8;

/// <summary>Capacidad volumétrica de los almacenes: ocupación, rechazo con sugerencia y migración del esquema.</summary>
public class CapacidadAlmacenTests
{
    private const long SucursalCentro = 3;
    private const string Refrigerador = "REF-HOG-003";   // 1.35 m³ por pieza

    [Fact]
    public void Ocupacion_SumaStockPorVolumenContraLaCapacidad()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        OcupacionAlmacen sucursal = sistema.Almacenes.OcupacionDe(SucursalCentro);

        Assert.Equal(20.0, sucursal.CapacidadM3);
        Assert.InRange(sucursal.OcupadoM3, 0.1, 20.0);
        Assert.Equal(sucursal.CapacidadM3 - sucursal.OcupadoM3, sucursal.LibreM3, 6);
        Assert.Equal(3, sistema.Almacenes.Ocupacion().Length);
    }

    [Fact]
    public void Reabastecer_SiNoCabe_RechazaTodoSugiereOtroAlmacenYLoAudita()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        OcupacionAlmacen antes = sistema.Almacenes.OcupacionDe(SucursalCentro);
        int caben = antes.PiezasQueCaben(1.35);
        long stockAntes = bd.Contar("SELECT COALESCE(SUM(stock), 0) FROM inventario WHERE id_almacen = 3");

        CapacidadAlmacenExcedidaException ex = Assert.Throws<CapacidadAlmacenExcedidaException>(
            () => sistema.Almacenes.Reabastecer(Refrigerador, SucursalCentro, caben + 1));

        Assert.Equal(caben, ex.PiezasQueCaben);
        Assert.Contains("ALM-", ex.Sugerencia);                                   // desborde hacia un almacén central
        Assert.Equal(stockAntes, bd.Contar("SELECT COALESCE(SUM(stock), 0) FROM inventario WHERE id_almacen = 3"));
        Assert.Equal(ResultadoAuditoria.Rechazada, sistema.Auditoria.Ultimo()!.Resultado);
    }

    [Fact]
    public void Reabastecer_SiCabe_SumaStockYOcupacion()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        OcupacionAlmacen antes = sistema.Almacenes.OcupacionDe(SucursalCentro);
        int caben = antes.PiezasQueCaben(1.35);

        OcupacionAlmacen despues = sistema.Almacenes.Reabastecer(Refrigerador, SucursalCentro, caben);

        Assert.Equal(antes.OcupadoM3 + caben * 1.35, despues.OcupadoM3, 6);
        Assert.True(despues.OcupadoM3 <= despues.CapacidadM3 + 1e-9);
        Assert.Equal(ResultadoAuditoria.Exitosa, sistema.Auditoria.Ultimo()!.Resultado);
        Assert.Throws<CapacidadAlmacenExcedidaException>(() => sistema.Almacenes.Reabastecer(Refrigerador, SucursalCentro, 1));
    }

    [Fact]
    public void Migrar_EsIdempotenteSobreElEsquemaActual()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();

        Assert.False(InicializadorBaseDatos.Migrar(bd.Fabrica));
        Assert.Equal(1, bd.Contar("SELECT COUNT(*) FROM pragma_table_info('almacenes') WHERE name = 'capacidad_m3'"));
    }
}
