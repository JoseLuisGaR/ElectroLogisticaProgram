// Ruta: src/Electro.Core/Datos/Dao/BitacoraDao.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Despacho;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>Persistencia de la pila de deshacer en bitacora_operaciones (regla 5).</summary>
public sealed class BitacoraDao : IBitacoraDao
{
    private readonly IFabricaConexiones _fabrica;

    public BitacoraDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public long Registrar(SqliteConnection c, SqliteTransaction t, TipoOperacion tipo, string cargaJson, DateTime fecha)
    {
        return AyudanteSql.Entero(c, t,
            "INSERT INTO bitacora_operaciones (tipo, carga_util, fecha, estado) VALUES (@t, @c, @f, 'APLICADA') RETURNING id_operacion;",
            ("@t", ConversorValores.ATexto(tipo)), ("@c", Validar.TextoNoVacio(cargaJson, "cargaJson")),
            ("@f", ConversorValores.FechaATexto(fecha)));
    }

    public void MarcarRevertida(SqliteConnection c, SqliteTransaction t, long idOperacion, DateTime fecha)
    {
        long tope = AyudanteSql.Entero(c, t, "SELECT COALESCE(MAX(id_operacion), 0) FROM bitacora_operaciones WHERE estado = 'APLICADA';");
        if (tope != idOperacion)
        {
            throw new OperacionNoReversibleException(
                $"Solo se puede deshacer la última operación aplicada (#{tope}); se pidió la #{idOperacion}.");
        }
        AyudanteSql.Ejecutar(c, t,
            "UPDATE bitacora_operaciones SET estado = 'REVERTIDA', fecha_reversion = @f WHERE id_operacion = @id AND estado = 'APLICADA';",
            ("@f", ConversorValores.FechaATexto(fecha)), ("@id", idOperacion));
    }

    public ArregloDinamico<OperacionRegistrada> ObtenerAplicadasAscendente()
    {
        ArregloDinamico<OperacionRegistrada> operaciones = new ArregloDinamico<OperacionRegistrada>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_operacion, tipo, carga_util, fecha FROM bitacora_operaciones WHERE estado = 'APLICADA' ORDER BY id_operacion;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            operaciones.Agregar(new OperacionRegistrada(lector.GetInt64(0), ConversorValores.TipoOperacionDesde(lector.GetString(1)),
                lector.GetString(2), ConversorValores.FechaDesde(lector.GetString(3))));
        }
        return operaciones;
    }
}
