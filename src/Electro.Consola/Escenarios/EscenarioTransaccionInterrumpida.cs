// Ruta: src/Electro.Consola/Escenarios/EscenarioTransaccionInterrumpida.cs · Responsable: C
using System;
using System.Threading;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Ventas;
using Microsoft.Data.Sqlite;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 7 · C: modo especial para la prueba de recuperación. Abre una transacción sobre la base
/// indicada con <c>--bd</c>, escribe un pedido con su renglón y descuenta stock, imprime
/// «TRANSACCION_ABIERTA» y espera sin hacer COMMIT. La prueba mata el proceso en ese momento
/// y comprueba que, al reabrir, SQLite revirtió todo (diario de retroceso) y la memoria es coherente.
/// Uso: <c>Electro.Consola --bd ruta.db --transaccion-interrumpida</c>.
/// </summary>
public sealed class EscenarioTransaccionInterrumpida : IEscenarioConsola
{
    public const string Senal = "TRANSACCION_ABIERTA";

    public string Clave => "txi";

    public string Titulo => "Transacción interrumpida (para la prueba de recuperación)";

    public int Orden => 90;

    public string? ArgumentoCli => "--transaccion-interrumpida";

    public int Ejecutar(ContextoConsola contexto)
    {
        FabricaConexiones fabrica = new FabricaConexiones(contexto.RutaBaseDatos);
        PedidoDao pedidos = new PedidoDao(fabrica);
        InventarioDao inventario = new InventarioDao(fabrica);
        bool desdeMenu = ContextoConsola.PrimerComando(contexto.Argumentos) == null;

        using SqliteConnection conexion = fabrica.Abrir();
        using SqliteTransaction transaccion = conexion.BeginTransaction(deferred: false);
        long idPedido = pedidos.Insertar(conexion, transaccion, 1, 1, new DateTime(2026, 11, 6, 9, 0, 0), 5, TipoEntrega.Express, out string folio);
        pedidos.InsertarLinea(conexion, transaccion, idPedido, new LineaPedido(1, "REF-NOR-001", 2, 8999m, 58, 0.62));
        inventario.Descontar(conexion, transaccion, 1, 1, "REF-NOR-001", 2);

        contexto.Salida.WriteLine($"Escrito dentro de la transacción: pedido {folio} y descuento de 2 unidades de REF-NOR-001 (sin COMMIT).");
        contexto.Salida.WriteLine(Senal);
        contexto.Salida.Flush();

        if (desdeMenu)
        {
            contexto.Salida.WriteLine("Desde el menú no se espera: se hace ROLLBACK explícito para no bloquear la base.");
            transaccion.Rollback();
            return 0;
        }
        Thread.Sleep(Timeout.Infinite);   // la prueba termina el proceso aquí, antes del COMMIT
        return 0;
    }
}
