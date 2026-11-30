// Ruta: tests/Electro.Tests/Fase6/ComparadoresTests.cs · Responsable: B
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Ordenamiento;
using Xunit;

namespace Electro.Tests.Fase6;

public class ComparadoresTests
{
    private static ResumenPedido P(long id, decimal total, double peso, string cp, int urgencia) =>
        new ResumenPedido(id, "PED-" + id, total, peso, 0.1, cp, urgencia, TipoEntrega.Estandar, new DateTime(2026, 11, 1), 6);

    private readonly ResumenPedido _a = P(1, 500m, 30, "25750", 2);
    private readonly ResumenPedido _b = P(2, 900m, 10, "25700", 5);

    [Theory]
    [InlineData(CriterioOrden.Precio, -1)]
    [InlineData(CriterioOrden.Peso, 1)]
    [InlineData(CriterioOrden.CodigoPostal, 1)]
    [InlineData(CriterioOrden.Urgencia, -1)]
    public void Fabrica_CreaElComparadorDelCriterio(CriterioOrden criterio, int signoEsperado)
    {
        IComparador<ResumenPedido> comparador = FabricaComparadores.Crear(criterio);

        Assert.Equal(signoEsperado, Math.Sign(comparador.Comparar(_a, _b)));
        Assert.Equal(0, comparador.Comparar(_a, _a));
    }

    [Fact]
    public void Descendente_InvierteElOrden()
    {
        IComparador<ResumenPedido> ascendente = FabricaComparadores.Crear(CriterioOrden.Urgencia);
        IComparador<ResumenPedido> descendente = FabricaComparadores.Crear(CriterioOrden.Urgencia, descendente: true);

        Assert.Equal(-Math.Sign(ascendente.Comparar(_a, _b)), Math.Sign(descendente.Comparar(_a, _b)));
    }

    [Fact]
    public void CriterioDesconocido_Lanza()
    {
        Assert.Throws<DatosInvalidosException>(() => FabricaComparadores.Crear((CriterioOrden)99));
    }
}
