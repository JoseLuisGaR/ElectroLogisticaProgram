// Ruta: src/Electro.Core/Datos/Dao/AyudanteSql.cs · Responsable: C
using System;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>
/// Utilidades internas de los DAO. Todas las consultas son parametrizadas: los valores
/// nunca se concatenan en el texto SQL (prevención de inyección SQL).
/// </summary>
internal static class AyudanteSql
{
    /// <summary>Crea un comando con sus parámetros. Quien llama lo libera con <c>using</c>.</summary>
    internal static SqliteCommand Crear(SqliteConnection conexion, SqliteTransaction? transaccion, string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        SqliteCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        for (int i = 0; i < parametros.Length; i++)
        {
            comando.Parameters.AddWithValue(parametros[i].Nombre, parametros[i].Valor ?? DBNull.Value);
        }
        return comando;
    }

    internal static int Ejecutar(SqliteConnection conexion, SqliteTransaction? transaccion, string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        using SqliteCommand comando = Crear(conexion, transaccion, sql, parametros);
        return comando.ExecuteNonQuery();
    }

    /// <summary>Primer valor de la primera fila como entero; 0 si no hay filas o es NULL.</summary>
    internal static long Entero(SqliteConnection conexion, SqliteTransaction? transaccion, string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        using SqliteCommand comando = Crear(conexion, transaccion, sql, parametros);
        object? valor = comando.ExecuteScalar();
        return valor is null || valor is DBNull ? 0 : Convert.ToInt64(valor, CultureInfo.InvariantCulture);
    }

    /// <summary>Primer valor de la primera fila como real; 0 si no hay filas o es NULL.</summary>
    internal static double Real(SqliteConnection conexion, SqliteTransaction? transaccion, string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        using SqliteCommand comando = Crear(conexion, transaccion, sql, parametros);
        object? valor = comando.ExecuteScalar();
        return valor is null || valor is DBNull ? 0 : Convert.ToDouble(valor, CultureInfo.InvariantCulture);
    }

    /// <summary>MAX(id) + 1 dentro de la transacción IMMEDIATE en curso. Tabla y columna son constantes del código.</summary>
    internal static long SiguienteId(SqliteConnection conexion, SqliteTransaction transaccion, string tabla, string columna)
    {
        return Entero(conexion, transaccion, $"SELECT COALESCE(MAX({columna}), 0) + 1 FROM {tabla};");
    }

    internal static string? TextoONulo(SqliteDataReader lector, int columna) =>
        lector.IsDBNull(columna) ? null : lector.GetString(columna);
}
