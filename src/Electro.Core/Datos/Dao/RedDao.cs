// Ruta: src/Electro.Core/Datos/Dao/RedDao.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>Nodos, almacenes y tramos de la red logística.</summary>
public sealed class RedDao : IRedDao
{
    private readonly IFabricaConexiones _fabrica;

    public RedDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public ArregloDinamico<NodoDistribucion> ObtenerNodosOrdenadosPorId()
    {
        ArregloDinamico<NodoDistribucion> nodos = new ArregloDinamico<NodoDistribucion>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_nodo, codigo, nombre, tipo, codigo_postal FROM nodos_red ORDER BY id_nodo;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            nodos.Agregar(new NodoDistribucion(lector.GetInt64(0), lector.GetString(1), lector.GetString(2),
                ConversorValores.TipoNodoDesde(lector.GetString(3)), lector.GetString(4)));
        }
        return nodos;
    }

    public ArregloDinamico<Almacen> ObtenerAlmacenes()
    {
        ArregloDinamico<Almacen> almacenes = new ArregloDinamico<Almacen>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_almacen, codigo, nombre, tipo, id_nodo, capacidad_m3 FROM almacenes ORDER BY id_almacen;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            almacenes.Agregar(new Almacen(lector.GetInt64(0), lector.GetString(1), lector.GetString(2),
                lector.GetString(3) == "CENTRAL", lector.GetInt64(4), lector.GetDouble(5)));
        }
        return almacenes;
    }

    public ArregloDinamico<RegistroTramo> ObtenerTramos()
    {
        ArregloDinamico<RegistroTramo> tramos = new ArregloDinamico<RegistroTramo>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT id_tramo, id_nodo_origen, id_nodo_destino, distancia_km, costo, habilitado FROM tramos ORDER BY id_tramo;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            tramos.Agregar(new RegistroTramo
            {
                IdTramo = lector.GetInt64(0),
                IdNodoOrigen = lector.GetInt64(1),
                IdNodoDestino = lector.GetInt64(2),
                DistanciaKm = lector.GetDouble(3),
                Costo = lector.GetDouble(4),
                Habilitado = lector.GetInt64(5) == 1
            });
        }
        return tramos;
    }

    /// <summary>
    /// Inserta un tramo nuevo (conexión entre dos nodos) y devuelve su id. La unicidad
    /// (origen, destino) la garantiza ux_tramos_origen_destino; aquí se informa antes con un mensaje claro.
    /// </summary>
    public long InsertarTramo(SqliteConnection c, SqliteTransaction t, long idNodoOrigen, long idNodoDestino,
        double distanciaKm, double costo, DateTime fecha)
    {
        Validar.Positivo(distanciaKm, "distanciaKm");
        Validar.Positivo(costo, "costo");
        if (AyudanteSql.Entero(c, t, "SELECT COUNT(*) FROM tramos WHERE id_nodo_origen = @o AND id_nodo_destino = @d;",
                ("@o", idNodoOrigen), ("@d", idNodoDestino)) > 0)
        {
            throw new DatosInvalidosException("tramo", "ya existe un tramo con ese origen y destino; modifique su costo o ábralo.");
        }
        long id = AyudanteSql.SiguienteId(c, t, "tramos", "id_tramo");
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO tramos (id_tramo, id_nodo_origen, id_nodo_destino, distancia_km, costo, habilitado, fecha_actualizacion) " +
            "VALUES (@id, @o, @d, @km, @c, 1, @f);",
            ("@id", id), ("@o", idNodoOrigen), ("@d", idNodoDestino), ("@km", distanciaKm), ("@c", costo),
            ("@f", ConversorValores.FechaATexto(fecha)));
        return id;
    }

    /// <summary>Volumen ocupado (m³) y piezas por almacén: Σ stock × volumen_m3.</summary>
    public ArregloDinamico<RegistroOcupacion> ObtenerOcupacion()
    {
        ArregloDinamico<RegistroOcupacion> ocupacion = new ArregloDinamico<RegistroOcupacion>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT a.id_almacen, COALESCE(SUM(i.stock * e.volumen_m3), 0), COALESCE(SUM(i.stock), 0) " +
            "FROM almacenes a LEFT JOIN inventario i ON i.id_almacen = a.id_almacen " +
            "LEFT JOIN electrodomesticos e ON e.id_electrodomestico = i.id_electrodomestico " +
            "GROUP BY a.id_almacen ORDER BY a.id_almacen;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            ocupacion.Agregar(new RegistroOcupacion
            {
                IdAlmacen = lector.GetInt64(0),
                VolumenOcupadoM3 = lector.GetDouble(1),
                Piezas = lector.GetInt64(2)
            });
        }
        return ocupacion;
    }

    /// <summary>Volumen ocupado de un almacén dentro de la transacción en curso (para validar antes de reponer).</summary>
    public double VolumenOcupado(SqliteConnection c, SqliteTransaction t, long idAlmacen) =>
        AyudanteSql.Real(c, t,
            "SELECT COALESCE(SUM(i.stock * e.volumen_m3), 0) FROM inventario i " +
            "JOIN electrodomesticos e ON e.id_electrodomestico = i.id_electrodomestico WHERE i.id_almacen = @a;",
            ("@a", idAlmacen));

    public void ActualizarCosto(SqliteConnection c, SqliteTransaction t, long idTramo, double nuevoCosto, DateTime fecha)
    {
        Validar.Positivo(nuevoCosto, "nuevoCosto");
        Exigir(AyudanteSql.Ejecutar(c, t, "UPDATE tramos SET costo = @c, fecha_actualizacion = @f WHERE id_tramo = @id;",
            ("@c", nuevoCosto), ("@f", ConversorValores.FechaATexto(fecha)), ("@id", idTramo)), idTramo);
    }

    public void CambiarHabilitado(SqliteConnection c, SqliteTransaction t, long idTramo, bool habilitado, DateTime fecha)
    {
        Exigir(AyudanteSql.Ejecutar(c, t, "UPDATE tramos SET habilitado = @h, fecha_actualizacion = @f WHERE id_tramo = @id;",
            ("@h", habilitado ? 1 : 0), ("@f", ConversorValores.FechaATexto(fecha)), ("@id", idTramo)), idTramo);
    }

    private static void Exigir(int filas, long idTramo)
    {
        if (filas == 0)
        {
            throw new EntidadNoEncontradaException("tramo", idTramo.ToString(CultureInfo.InvariantCulture));
        }
    }
}
