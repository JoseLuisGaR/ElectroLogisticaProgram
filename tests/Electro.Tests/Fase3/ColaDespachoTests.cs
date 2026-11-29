// Ruta: tests/Electro.Tests/Fase3/ColaDespachoTests.cs · Responsable: B
using System;
using Electro.Core.Comun;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Ventas;
using Xunit;

namespace Electro.Tests.Fase3;

public class ColaDespachoTests
{
    private static readonly DateTime Base = new DateTime(2026, 11, 4, 9, 0, 0);

    private static ResumenPedido Pedido(long id, int urgencia, TipoEntrega tipo, int minutos = 0) =>
        new ResumenPedido(id, $"PED-{id:000000}", 1000m, 10, 0.1, "25700", urgencia, tipo, Base.AddMinutes(minutos), 6);

    [Fact]
    public void CalculadoraPrioridad_UrgenciaDominaYLuegoTipo()
    {
        Assert.Equal(53, CalculadoraPrioridad.Puntaje(5, TipoEntrega.Express));
        Assert.Equal(52, CalculadoraPrioridad.Puntaje(5, TipoEntrega.Estandar));
        Assert.Equal(43, CalculadoraPrioridad.Puntaje(4, TipoEntrega.Express));
        Assert.Equal(11, CalculadoraPrioridad.Puntaje(1, TipoEntrega.Programada));
        Assert.Throws<DatosInvalidosException>(() => CalculadoraPrioridad.Puntaje(0, TipoEntrega.Estandar));
    }

    [Fact]
    public void Esc05_OrdenDePrioridadDeDespacho()
    {
        ColaDespacho cola = new ColaDespacho(2);
        cola.Encolar(Pedido(1, 3, TipoEntrega.Express));
        cola.Encolar(Pedido(2, 5, TipoEntrega.Estandar));
        cola.Encolar(Pedido(3, 5, TipoEntrega.Express));
        cola.Encolar(Pedido(4, 1, TipoEntrega.Programada));
        cola.Encolar(Pedido(5, 4, TipoEntrega.Estandar));

        Assert.Equal(3, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(2, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(5, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(1, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(4, cola.ExtraerSiguiente().IdPedido);
    }

    [Fact]
    public void Empate_SaleElMasAntiguoYLuegoElDeMenorId()
    {
        ColaDespacho cola = new ColaDespacho();
        cola.Encolar(Pedido(9, 4, TipoEntrega.Express, minutos: 30));
        cola.Encolar(Pedido(7, 4, TipoEntrega.Express, minutos: 10));
        cola.Encolar(Pedido(8, 4, TipoEntrega.Express, minutos: 10));

        Assert.Equal(7, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(8, cola.ExtraerSiguiente().IdPedido);
        Assert.Equal(9, cola.ExtraerSiguiente().IdPedido);
    }

    [Fact]
    public void EliminarPedido_SacaUnoConcretoYConservaElOrden()
    {
        ColaDespacho cola = new ColaDespacho();
        for (int id = 1; id <= 50; id++)
        {
            cola.Encolar(Pedido(id, 1 + id % 5, (TipoEntrega)(id % 3), minutos: id));
        }

        Assert.True(cola.EliminarPedido(23));
        Assert.True(cola.EliminarPedido(1));
        Assert.False(cola.EliminarPedido(23));
        Assert.False(cola.EliminarPedido(999));
        Assert.False(cola.Contiene(23));
        Assert.True(cola.EsValida());
        Assert.Equal(48, cola.Cantidad);

        ResumenPedido[] orden = cola.EnOrdenDePrioridad();
        ComparadorPrioridadDespacho comparador = new ComparadorPrioridadDespacho();
        for (int i = 1; i < orden.Length; i++)
        {
            Assert.True(comparador.Comparar(new ElementoDespacho(orden[i - 1]), new ElementoDespacho(orden[i])) < 0);
        }
    }

    [Fact]
    public void EnOrdenDePrioridad_NoModificaLaCola()
    {
        ColaDespacho cola = new ColaDespacho();
        cola.Encolar(Pedido(1, 2, TipoEntrega.Estandar));
        cola.Encolar(Pedido(2, 5, TipoEntrega.Express));

        ResumenPedido[] orden = cola.EnOrdenDePrioridad();

        Assert.Equal(new long[] { 2, 1 }, new[] { orden[0].IdPedido, orden[1].IdPedido });
        Assert.Equal(2, cola.Cantidad);
        Assert.True(cola.Contiene(1));
        Assert.Equal(2, cola.VerSiguiente().IdPedido);
        Assert.True(cola.EsValida());
    }

    [Fact]
    public void EncolarDosVeces_Lanza()
    {
        ColaDespacho cola = new ColaDespacho();
        cola.Encolar(Pedido(1, 2, TipoEntrega.Estandar));

        Assert.Throws<DatosInvalidosException>(() => cola.Encolar(Pedido(1, 5, TipoEntrega.Express)));
    }

    [Fact]
    public void ExtraerYVolverAEncolar_ElMismoId_Funciona()
    {
        ColaDespacho cola = new ColaDespacho();
        cola.Encolar(Pedido(3, 2, TipoEntrega.Estandar));
        cola.ExtraerSiguiente();

        cola.Encolar(Pedido(3, 2, TipoEntrega.Estandar));

        Assert.True(cola.Contiene(3));
    }

    [Fact]
    public void ColaVacia_Lanza()
    {
        ColaDespacho cola = new ColaDespacho();

        Assert.Throws<EstructuraVaciaException>(() => cola.ExtraerSiguiente());
        Assert.Throws<EstructuraVaciaException>(() => cola.VerSiguiente());
        Assert.Empty(cola.EnOrdenDePrioridad());
    }

    [Fact]
    public void IdsGrandesYDispersos_SeIndexanDirectamente()
    {
        ColaDespacho cola = new ColaDespacho();
        cola.Encolar(Pedido(100_000, 3, TipoEntrega.Estandar));
        cola.Encolar(Pedido(5, 3, TipoEntrega.Estandar));

        Assert.True(cola.Contiene(100_000));
        Assert.True(cola.EliminarPedido(100_000));
        Assert.Equal(5, cola.VerSiguiente().IdPedido);
    }
}
