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
            "SELECT id_almacen, codigo, nombre, tipo, id_nodo FROM almacenes ORDER BY id_almacen;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            almacenes.Agregar(new Almacen(lector.GetInt64(0), lector.GetString(1), lector.GetString(2),
                lector.GetString(3) == "CENTRAL", lector.GetInt64(4)));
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
