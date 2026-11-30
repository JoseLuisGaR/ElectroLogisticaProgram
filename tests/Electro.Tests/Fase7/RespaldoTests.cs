// Ruta: tests/Electro.Tests/Fase7/RespaldoTests.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Respaldo;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase7;

public class RespaldoTests
{
    private static string RutaRespaldo() => Path.Combine(Path.GetTempPath(), "electro_pruebas", $"respaldo_{Guid.NewGuid():N}.db");

    [Fact]
    public void Respaldar_CopiaCompletaEIntegra()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        string ruta = RutaRespaldo();
        try
        {
            new ServicioRespaldo(bd.Fabrica).Respaldar(ruta);
            ServicioRespaldo copia = new ServicioRespaldo(new FabricaConexiones(ruta));

            Assert.True(copia.VerificarIntegridad().Correcta);
            using SqliteConnection conexion = new FabricaConexiones(ruta).Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT COUNT(*) FROM pedidos";
            Assert.Equal(12L, (long)comando.ExecuteScalar()!);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Restaurar_DevuelveLaBaseAlEstadoDelRespaldoYRecargaLaMemoria()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        string ruta = RutaRespaldo();
        try
        {
            sistema.Respaldo.Respaldar(ruta);
            SolicitudVenta solicitud = new SolicitudVenta(1, 1, 3, TipoEntrega.Estandar);
            solicitud.AgregarRenglon("PEQ-BRI-004", 1);
            sistema.Ventas.RegistrarVenta(solicitud);
            Assert.Equal(13, bd.Contar("SELECT COUNT(*) FROM pedidos"));

            sistema.RestaurarDesde(ruta);

            Assert.Equal(12, bd.Contar("SELECT COUNT(*) FROM pedidos"));
            Assert.Equal(6, sistema.Memoria.Cola.Cantidad);
            Assert.Equal(13, sistema.Memoria.Pila.Cantidad);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Respaldar_SobreLaBaseEnUsoORestaurarInexistente_Lanza()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        ServicioRespaldo servicio = new ServicioRespaldo(bd.Fabrica);

        Assert.Throws<DatosInvalidosException>(() => servicio.Respaldar(bd.Ruta));
        Assert.Throws<EntidadNoEncontradaException>(() => servicio.Restaurar(RutaRespaldo()));
    }

    [Fact]
    public void VerificarIntegridad_DetectaLlavesForaneasHuerfanas()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        using (SqliteConnection conexion = new SqliteConnection($"Data Source={bd.Ruta};Pooling=False"))
        {
            conexion.Open();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA foreign_keys = OFF; INSERT INTO inventario (id_almacen, id_electrodomestico, stock) VALUES (99, 1, 5);";
            comando.ExecuteNonQuery();
        }

        ResultadoIntegridad r = new ServicioRespaldo(bd.Fabrica).VerificarIntegridad();

        Assert.False(r.Correcta);
        Assert.Equal("ok", r.IntegrityCheck);
        Assert.Equal(1, r.ViolacionesLlaveForanea);
        Assert.Contains("inventario", r.Detalle, StringComparison.Ordinal);
    }
}
