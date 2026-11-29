// Ruta: tests/Electro.Tests/Fase3/PilaDeshacerTests.cs · Responsable: B
using System;
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Xunit;

namespace Electro.Tests.Fase3;

public class PilaDeshacerTests
{
    private static readonly DateTime Fecha = new DateTime(2026, 11, 5, 10, 0, 0);

    private static OperacionRegistrada Venta(long id, long idPedido) =>
        new OperacionRegistrada(id, TipoOperacion.Venta,
            SerializadorCargas.Serializar(new CargaVenta { IdPedido = idPedido, IdEnvio = idPedido, NumeroGuia = $"EL261105{idPedido:000000}", IdAlmacen = 1 }),
            Fecha.AddMinutes(id));

    [Fact]
    public void ApilarDesapilar_LifoPorId()
    {
        PilaDeshacer pila = new PilaDeshacer();
        pila.Apilar(Venta(1, 10));
        pila.Apilar(Venta(2, 11));
        pila.Apilar(Venta(5, 12));

        Assert.Equal(5, pila.VerTope().IdOperacion);
        Assert.Equal(5, pila.Desapilar().IdOperacion);
        Assert.Equal(2, pila.Desapilar().IdOperacion);
        Assert.Equal(1, pila.Cantidad);
    }

    [Fact]
    public void Apilar_IdNoCreciente_Lanza()
    {
        PilaDeshacer pila = new PilaDeshacer();
        pila.Apilar(Venta(4, 10));

        Assert.Throws<DatosInvalidosException>(() => pila.Apilar(Venta(4, 11)));
        Assert.Throws<DatosInvalidosException>(() => pila.Apilar(Venta(3, 11)));
    }

    [Fact]
    public void CargarDesdeBitacora_ReconstruyeConElUltimoEnElTope()
    {
        ArregloDinamico<OperacionRegistrada> aplicadas = new ArregloDinamico<OperacionRegistrada>();
        aplicadas.Agregar(Venta(1, 10));
        aplicadas.Agregar(Venta(3, 11));
        aplicadas.Agregar(Venta(8, 12));
        PilaDeshacer pila = new PilaDeshacer();
        pila.Apilar(Venta(20, 99));

        pila.CargarDesdeBitacora(aplicadas);

        List<long> ids = new List<long>();
        foreach (OperacionRegistrada op in pila)
        {
            ids.Add(op.IdOperacion);
        }
        Assert.Equal(new long[] { 8, 3, 1 }, ids.ToArray());
    }

    [Fact]
    public void PilaVacia_Lanza()
    {
        PilaDeshacer pila = new PilaDeshacer();

        Assert.True(pila.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => pila.VerTope());
        Assert.Throws<EstructuraVaciaException>(() => pila.Desapilar());
    }

    [Fact]
    public void Serializador_CargaVentaIdaYVuelta()
    {
        CargaVenta original = new CargaVenta
        {
            IdPedido = 7,
            IdEnvio = 7,
            NumeroGuia = "EL261103000007",
            IdAlmacen = 2,
            Lineas = new[]
            {
                new LineaCarga { IdElectrodomestico = 9, Sku = "COC-CUL-001", Cantidad = 1 },
                new LineaCarga { IdElectrodomestico = 22, Sku = "PEQ-CUL-002", Cantidad = 2 }
            }
        };

        CargaVenta copia = SerializadorCargas.Deserializar<CargaVenta>(SerializadorCargas.Serializar(original));

        Assert.Equal(7, copia.IdPedido);
        Assert.Equal("EL261103000007", copia.NumeroGuia);
        Assert.Equal(2, copia.Lineas.Length);
        Assert.Equal(2, copia.Lineas[1].Cantidad);
    }

    [Fact]
    public void Serializador_EnumComoTextoYAsignacionOpcional()
    {
        CargaCancelacion carga = new CargaCancelacion { IdPedido = 3, EstadoAnterior = EstadoPedido.Asignado, IdAsignacionAnulada = 4 };

        string json = SerializadorCargas.Serializar(carga);
        CargaCancelacion copia = SerializadorCargas.Deserializar<CargaCancelacion>(json);

        Assert.Contains("\"Asignado\"", json, StringComparison.Ordinal);
        Assert.Equal(EstadoPedido.Asignado, copia.EstadoAnterior);
        Assert.Equal(4, copia.IdAsignacionAnulada);
    }

    [Fact]
    public void Serializador_LeeElFormatoDelDml()
    {
        const string json = "{\"IdEnvio\":8,\"IdAsignacionAnterior\":5,\"IdAsignacionNueva\":6,\"IdVehiculoAnterior\":4,\"IdVehiculoNuevo\":3}";

        CargaReasignacion carga = SerializadorCargas.Deserializar<CargaReasignacion>(json);

        Assert.Equal(5, carga.IdAsignacionAnterior);
        Assert.Equal(3, carga.IdVehiculoNuevo);
    }

    [Fact]
    public void Serializador_JsonInvalido_LanzaDatosInvalidos()
    {
        Assert.Throws<DatosInvalidosException>(() => SerializadorCargas.Deserializar<CargaVenta>("{no es json"));
        Assert.Throws<DatosInvalidosException>(() => SerializadorCargas.Deserializar<CargaVenta>("null"));
    }

    [Fact]
    public void Descripcion_MencionaPedidoYGuia()
    {
        string descripcion = Venta(8, 1).Descripcion();

        Assert.Contains("#8", descripcion, StringComparison.Ordinal);
        Assert.Contains("pedido 1", descripcion, StringComparison.Ordinal);
        Assert.Contains("EL261105000001", descripcion, StringComparison.Ordinal);
    }
}
