// Ruta: src/Electro.Core/Datos/Dao/RutaDao.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>Persistencia de rutas y de la tabla ruta_paradas (orden, distancia/costo estimado y estado de entrega).</summary>
public sealed class RutaDao : IRutaDao
{
    private readonly IFabricaConexiones _fabrica;

    public RutaDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public long InsertarRuta(SqliteConnection c, SqliteTransaction t, RutaPlanificada ruta, GrafoLogistico grafo, DateTime fecha, long? idRutaAnterior)
    {
        Validar.NoNulo(ruta, "ruta");
        Validar.NoNulo(grafo, "grafo");
        long idRuta = AyudanteSql.Entero(c, t,
            "INSERT INTO rutas (id_vehiculo, id_nodo_origen, fecha_planificacion, estado, costo_total, distancia_total_km, id_ruta_anterior) " +
            "VALUES (@v, @o, @f, 'PLANIFICADA', @c, @d, @a) RETURNING id_ruta;",
            ("@v", ruta.IdVehiculo), ("@o", grafo.NodoEn(ruta.Origen).Id), ("@f", ConversorValores.FechaATexto(fecha)),
            ("@c", ruta.CostoTotal), ("@d", ruta.DistanciaTotalKm), ("@a", idRutaAnterior));

        int orden = 1;
        foreach (ParadaPlanificada parada in ruta.Paradas)
        {
            InsertarParada(c, t, idRuta, orden++, grafo.NodoEn(parada.IndiceNodo).Id, parada.IdEnvio,
                parada.DistanciaKmDesdeAnterior, parada.CostoDesdeAnterior, parada.CostoAcumulado, "PENDIENTE");
        }
        foreach (DestinoEntrega destino in ruta.Inalcanzables)
        {
            InsertarParada(c, t, idRuta, orden++, grafo.NodoEn(destino.IndiceNodo).Id, destino.IdEnvio, 0, 0, ruta.CostoTotal, "INALCANZABLE");
        }
        return idRuta;
    }

    public void MarcarRecalculada(SqliteConnection c, SqliteTransaction t, long idRuta)
    {
        int filas = AyudanteSql.Ejecutar(c, t,
            "UPDATE rutas SET estado = 'RECALCULADA' WHERE id_ruta = @id AND estado IN ('PLANIFICADA', 'EN_CURSO');", ("@id", idRuta));
        if (filas == 0)
        {
            throw new DatosInvalidosException("ruta", $"la ruta {idRuta} no existe o ya no está activa.");
        }
    }

    public ArregloDinamico<RegistroRuta> ObtenerRutasActivas()
    {
        ArregloDinamico<RegistroRuta> rutas = new ArregloDinamico<RegistroRuta>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_ruta, id_vehiculo, id_nodo_origen, estado, costo_total, fecha_planificacion FROM rutas " +
            "WHERE estado IN ('PLANIFICADA', 'EN_CURSO') ORDER BY id_ruta;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            rutas.Agregar(new RegistroRuta
            {
                IdRuta = lector.GetInt64(0),
                IdVehiculo = lector.GetInt64(1),
                IdNodoOrigen = lector.GetInt64(2),
                Estado = lector.GetString(3),
                CostoTotal = lector.GetDouble(4),
                Fecha = ConversorValores.FechaDesde(lector.GetString(5))
            });
        }
        return rutas;
    }

    public ArregloDinamico<RegistroParada> ObtenerParadas(long idRuta)
    {
        ArregloDinamico<RegistroParada> paradas = new ArregloDinamico<RegistroParada>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_parada, orden, id_nodo, id_envio, distancia_km_estimada, costo_estimado, costo_acumulado, estado_entrega " +
            "FROM ruta_paradas WHERE id_ruta = @r ORDER BY orden;", ("@r", idRuta));
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            paradas.Agregar(new RegistroParada
            {
                IdParada = lector.GetInt64(0),
                Orden = lector.GetInt32(1),
                IdNodo = lector.GetInt64(2),
                IdEnvio = lector.IsDBNull(3) ? null : lector.GetInt64(3),
                DistanciaKm = lector.GetDouble(4),
                Costo = lector.GetDouble(5),
                CostoAcumulado = lector.GetDouble(6),
                EstadoEntrega = lector.GetString(7)
            });
        }
        return paradas;
    }

    public void ActualizarEstadoParada(SqliteConnection c, SqliteTransaction t, long idParada, string estadoEntrega)
    {
        int filas = AyudanteSql.Ejecutar(c, t, "UPDATE ruta_paradas SET estado_entrega = @e WHERE id_parada = @id;",
            ("@e", Validar.TextoNoVacio(estadoEntrega, "estadoEntrega")), ("@id", idParada));
        if (filas == 0)
        {
            throw new EntidadNoEncontradaException("parada", idParada.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static void InsertarParada(SqliteConnection c, SqliteTransaction t, long idRuta, int orden, long idNodo, long? idEnvio,
        double distancia, double costo, double acumulado, string estado)
    {
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO ruta_paradas (id_ruta, orden, id_nodo, id_envio, distancia_km_estimada, costo_estimado, costo_acumulado, estado_entrega) " +
            "VALUES (@r, @o, @n, @e, @d, @c, @a, @s);",
            ("@r", idRuta), ("@o", orden), ("@n", idNodo), ("@e", idEnvio), ("@d", distancia), ("@c", costo), ("@a", acumulado), ("@s", estado));
    }
}
