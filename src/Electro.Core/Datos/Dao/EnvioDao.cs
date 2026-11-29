// Ruta: src/Electro.Core/Datos/Dao/EnvioDao.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public sealed class EnvioDao : IEnvioDao
{
    private const string Columnas =
        "SELECT id_envio, numero_guia, id_pedido, peso_kg, volumen_m3, id_nodo_destino, estado, urgencia FROM v_paquetes ";

    private readonly IFabricaConexiones _fabrica;

    public EnvioDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public Paquete? ObtenerPorGuia(string numeroGuia)
    {
        string guia = Validar.TextoNoVacio(numeroGuia, "numeroGuia").ToUpperInvariant();
        using SqliteConnection conexion = _fabrica.Abrir();
        return Uno(conexion, null, Columnas + "WHERE numero_guia = @g;", ("@g", guia));
    }

    public Paquete? ObtenerPorPedido(long idPedido)
    {
        using SqliteConnection conexion = _fabrica.Abrir();
        return ObtenerPorPedido(conexion, null, idPedido);
    }

    public Paquete? ObtenerPorPedido(SqliteConnection c, SqliteTransaction? t, long idPedido) =>
        Uno(c, t, Columnas + "WHERE id_pedido = @p;", ("@p", idPedido));

    public ArregloDinamico<Paquete> ObtenerActivosOrdenadosPorGuia()
    {
        ArregloDinamico<Paquete> paquetes = new ArregloDinamico<Paquete>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            Columnas + "WHERE estado <> 'CANCELADO' ORDER BY numero_guia;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            paquetes.Agregar(Leer(lector));
        }
        return paquetes;
    }

    public long Insertar(SqliteConnection c, SqliteTransaction t, long idPedido, long idNodoDestino, DateTime fecha, out string numeroGuia)
    {
        long id = AyudanteSql.SiguienteId(c, t, "envios", "id_envio");
        numeroGuia = GeneradorFolios.NumeroGuia(id, fecha);
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO envios (id_envio, id_pedido, numero_guia, id_nodo_destino, estado, fecha_creacion) " +
            "VALUES (@id, @p, @g, @n, 'PREPARACION', @f);",
            ("@id", id), ("@p", idPedido), ("@g", numeroGuia), ("@n", idNodoDestino), ("@f", ConversorValores.FechaATexto(fecha)));
        return id;
    }

    public void CambiarEstado(SqliteConnection c, SqliteTransaction t, long idEnvio, EstadoEnvio nuevo)
    {
        int filas = AyudanteSql.Ejecutar(c, t, "UPDATE envios SET estado = @e WHERE id_envio = @id;",
            ("@e", ConversorValores.ATexto(nuevo)), ("@id", idEnvio));
        if (filas == 0)
        {
            throw new EntidadNoEncontradaException("envío", idEnvio.ToString(CultureInfo.InvariantCulture));
        }
    }

    public Paquete ObtenerPorId(SqliteConnection c, SqliteTransaction? t, long idEnvio) =>
        Uno(c, t, Columnas + "WHERE id_envio = @id;", ("@id", idEnvio))
        ?? throw new EntidadNoEncontradaException("envío", idEnvio.ToString(CultureInfo.InvariantCulture));

    private static Paquete? Uno(SqliteConnection c, SqliteTransaction? t, string sql, params (string Nombre, object? Valor)[] parametros)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t, sql, parametros);
        using SqliteDataReader lector = comando.ExecuteReader();
        return lector.Read() ? Leer(lector) : null;
    }

    internal static Paquete Leer(SqliteDataReader l) =>
        new Paquete(l.GetInt64(0), l.GetString(1), l.GetInt64(2), l.GetDouble(3), l.GetDouble(4), l.GetInt64(5),
            ConversorValores.EstadoEnvioDesde(l.GetString(6)), l.GetInt32(7));
}
