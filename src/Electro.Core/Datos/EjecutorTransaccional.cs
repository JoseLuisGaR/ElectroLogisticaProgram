// Ruta: src/Electro.Core/Datos/EjecutorTransaccional.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos;

/// <summary>
/// Aplica la regla 2 de la guía en un solo lugar: <c>BEGIN IMMEDIATE → trabajo → COMMIT</c>.
/// Si el trabajo o el COMMIT fallan se hace ROLLBACK y la excepción sube; quien llama solo
/// actualiza la memoria cuando <see cref="Ejecutar{T}"/> regresa normalmente.
/// </summary>
/// <remarks>
/// <para>IMMEDIATE toma el candado de escritura al iniciar, de modo que leer el siguiente id
/// y escribir con él dentro de la misma transacción no puede chocar con otro escritor.</para>
/// <para>Las <see cref="ElectroException"/> (reglas de negocio) se relanzan tal cual; los
/// errores de SQLite se envuelven en <see cref="PersistenciaException"/>.</para>
/// </remarks>
public sealed class EjecutorTransaccional
{
    private const int SqliteConstraint = 19;

    private readonly IFabricaConexiones _fabrica;

    public EjecutorTransaccional(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public T Ejecutar<T>(Func<SqliteConnection, SqliteTransaction, T> trabajo)
    {
        Validar.NoNulo(trabajo, "trabajo");
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteTransaction transaccion = conexion.BeginTransaction(deferred: false);
        try
        {
            T resultado = trabajo(conexion, transaccion);
            transaccion.Commit();
            return resultado;
        }
        catch (ElectroException)
        {
            Revertir(transaccion);
            throw;
        }
        catch (SqliteException ex)
        {
            Revertir(transaccion);
            throw new PersistenciaException(Traducir(ex), ex);
        }
        catch
        {
            Revertir(transaccion);
            throw;
        }
    }

    public void Ejecutar(Action<SqliteConnection, SqliteTransaction> trabajo)
    {
        Validar.NoNulo(trabajo, "trabajo");
        Ejecutar<bool>((conexion, transaccion) =>
        {
            trabajo(conexion, transaccion);
            return true;
        });
    }

    private static void Revertir(SqliteTransaction transaccion)
    {
        try
        {
            transaccion.Rollback();
        }
        catch (SqliteException)
        {
            // La transacción ya estaba cerrada (por ejemplo, falló el COMMIT): nada que revertir.
        }
        catch (InvalidOperationException)
        {
            // Idem: la transacción ya no está activa.
        }
    }

    private static string Traducir(SqliteException ex)
    {
        return ex.SqliteErrorCode == SqliteConstraint
            ? $"Se rechazó la operación por una restricción de integridad: {ex.Message}"
            : $"Error de SQLite ({ex.SqliteErrorCode}): {ex.Message}";
    }
}
