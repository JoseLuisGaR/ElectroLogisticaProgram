// Ruta: src/Electro.Core/Datos/Dao/InventarioDao.cs · Responsable: C
using Electro.Core.Comun;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public sealed class InventarioDao : IInventarioDao
{
    private readonly IFabricaConexiones _fabrica;

    public InventarioDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public int ObtenerStock(long idAlmacen, long idElectrodomestico)
    {
        using SqliteConnection conexion = _fabrica.Abrir();
        return (int)Stock(conexion, null, idAlmacen, idElectrodomestico);
    }

    public ArregloDinamico<ExistenciaAlmacen> ObtenerExistencias(long idElectrodomestico)
    {
        ArregloDinamico<ExistenciaAlmacen> existencias = new ArregloDinamico<ExistenciaAlmacen>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT a.id_almacen, a.nombre, COALESCE(i.stock, 0), COALESCE(i.stock_minimo, 0) " +
            "FROM almacenes a LEFT JOIN inventario i ON i.id_almacen = a.id_almacen AND i.id_electrodomestico = @e " +
            "ORDER BY a.id_almacen;", ("@e", idElectrodomestico));
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            existencias.Agregar(new ExistenciaAlmacen
            {
                IdAlmacen = lector.GetInt64(0),
                Almacen = lector.GetString(1),
                Stock = lector.GetInt32(2),
                StockMinimo = lector.GetInt32(3)
            });
        }
        return existencias;
    }

    /// <summary>
    /// RI-01 en dos niveles: el UPDATE solo afecta la fila si hay existencia suficiente y, además,
    /// ck_inventario_stock impide un stock negativo aunque alguien omitiera la condición.
    /// </summary>
    public void Descontar(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, string sku, int cantidad)
    {
        Validar.Positivo(cantidad, "cantidad");
        int filas = AyudanteSql.Ejecutar(c, t,
            "UPDATE inventario SET stock = stock - @c WHERE id_almacen = @a AND id_electrodomestico = @e AND stock >= @c;",
            ("@c", cantidad), ("@a", idAlmacen), ("@e", idElectrodomestico));
        if (filas == 0)
        {
            int disponible = (int)Stock(c, t, idAlmacen, idElectrodomestico);
            throw new StockInsuficienteException(sku, idAlmacen, cantidad, disponible);
        }
    }

    public void Reponer(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, int cantidad)
    {
        Validar.Positivo(cantidad, "cantidad");
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO inventario (id_almacen, id_electrodomestico, stock, stock_minimo) VALUES (@a, @e, @c, 0) " +
            "ON CONFLICT (id_almacen, id_electrodomestico) DO UPDATE SET stock = stock + excluded.stock;",
            ("@a", idAlmacen), ("@e", idElectrodomestico), ("@c", cantidad));
    }

    public void Establecer(SqliteConnection c, SqliteTransaction t, long idAlmacen, long idElectrodomestico, int stock)
    {
        Validar.NoNegativo(stock, "stock");
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO inventario (id_almacen, id_electrodomestico, stock, stock_minimo) VALUES (@a, @e, @s, 0) " +
            "ON CONFLICT (id_almacen, id_electrodomestico) DO UPDATE SET stock = excluded.stock;",
            ("@a", idAlmacen), ("@e", idElectrodomestico), ("@s", stock));
    }

    private static long Stock(SqliteConnection c, SqliteTransaction? t, long idAlmacen, long idElectrodomestico) =>
        AyudanteSql.Entero(c, t, "SELECT stock FROM inventario WHERE id_almacen = @a AND id_electrodomestico = @e;",
            ("@a", idAlmacen), ("@e", idElectrodomestico));
}
