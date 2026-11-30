// Ruta: tests/Electro.Tests/Fase7/RecuperacionTransaccionTests.cs · Responsable: C
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using Electro.Core.Datos.Respaldo;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>
/// Prueba de recuperación: un proceso aparte (Electro.Consola --transaccion-interrumpida) abre una
/// transacción, escribe un pedido y descuenta stock; la prueba mata el proceso antes del COMMIT y
/// verifica que SQLite revirtió todo al reabrir y que la memoria reconstruida es coherente.
/// </summary>
public class RecuperacionTransaccionTests
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(60);

    [Fact]
    public void ProcesoMuertoAntesDelCommit_NoDejaDatosAMedias()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        long pedidosAntes = bd.Contar("SELECT COUNT(*) FROM pedidos");
        long stockAntes = bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 1");

        ProcessStartInfo inicio = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        inicio.ArgumentList.Add(RutasRepositorio.DllConsola());
        inicio.ArgumentList.Add("--bd");
        inicio.ArgumentList.Add(bd.Ruta);
        inicio.ArgumentList.Add("--transaccion-interrumpida");

        using ManualResetEventSlim transaccionAbierta = new ManualResetEventSlim(false);
        StringBuilder salida = new StringBuilder();
        using Process proceso = new Process { StartInfo = inicio };
        proceso.OutputDataReceived += (_, e) =>
        {
            if (e.Data == null)
            {
                return;
            }
            lock (salida)
            {
                salida.AppendLine(e.Data);
            }
            if (e.Data.Trim().EndsWith("TRANSACCION_ABIERTA", StringComparison.Ordinal))
            {
                transaccionAbierta.Set();
            }
        };
        proceso.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
            {
                lock (salida)
                {
                    salida.AppendLine("[err] " + e.Data);
                }
            }
        };

        bool abierta;
        bool diarioPresente;
        proceso.Start();
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();
        try
        {
            abierta = transaccionAbierta.Wait(Limite);
            diarioPresente = File.Exists(bd.Ruta + "-journal");   // diario de retroceso de la transacción abierta
        }
        finally
        {
            if (!proceso.HasExited)
            {
                proceso.Kill(entireProcessTree: true);
            }
            proceso.WaitForExit((int)Limite.TotalMilliseconds);
        }

        Assert.True(abierta, "La consola no abrió la transacción a tiempo. Salida:\n" + salida);
        Assert.True(diarioPresente);
        // Al abrir de nuevo, SQLite detecta el diario «caliente» y revierte la transacción incompleta.
        Assert.Equal(pedidosAntes, bd.Contar("SELECT COUNT(*) FROM pedidos"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM detalle_pedido WHERE id_pedido = 13"));
        Assert.Equal(0, bd.Contar("SELECT COUNT(*) FROM historial_estados_pedido WHERE id_pedido = 13"));
        Assert.Equal(stockAntes, bd.Contar("SELECT stock FROM inventario WHERE id_almacen = 1 AND id_electrodomestico = 1"));

        ResultadoIntegridad integridad = new ServicioRespaldo(bd.Fabrica).VerificarIntegridad();
        Assert.True(integridad.Correcta, integridad.IntegrityCheck + " " + integridad.Detalle);

        SistemaElectro sistema = bd.AbrirSistema();
        Assert.Equal(6, sistema.Memoria.Cola.Cantidad);
        Assert.False(sistema.Memoria.Cola.Contiene(13));
        Assert.Equal(13, sistema.Memoria.Pila.Cantidad);
    }
}
