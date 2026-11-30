// Ruta: src/Electro.Core/Datos/Dao/CatalogoDao.cs · Responsable: C
using System;
using System.Globalization;
using System.Text;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

/// <summary>
/// Catálogo sobre la vista v_catalogo (producto + precio vigente + stock total). Las consultas
/// de filtrado se construyen solo con fragmentos fijos del código y parámetros: el texto que
/// escribe el usuario nunca forma parte del SQL. Agregar solo las condiciones presentes permite
/// que SQLite use ix_electrodomesticos_marca e ix_electrodomesticos_categoria.
/// </summary>
public sealed class CatalogoDao : ICatalogoDao
{
    private const string Columnas =
        "SELECT id_electrodomestico, sku, nombre, marca, categoria, precio_centavos, peso_kg, volumen_m3, activo FROM v_catalogo ";

    private readonly IFabricaConexiones _fabrica;
    private readonly IInventarioDao _inventario;

    public CatalogoDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
        _inventario = new InventarioDao(fabrica);
    }

    public ArregloDinamico<Electrodomestico> ObtenerActivosOrdenadosPorSku() =>
        Leer(Columnas + "WHERE activo = 1 ORDER BY sku;");

    public Electrodomestico? BuscarPorSku(string sku)
    {
        ArregloDinamico<Electrodomestico> encontrados = Leer(Columnas + "WHERE sku = @sku;", ("@sku", Electrodomestico.NormalizarSku(sku)));
        return encontrados.Cantidad == 0 ? null : encontrados[0];
    }

    public ArregloDinamico<Electrodomestico> Filtrar(FiltroCatalogo filtro)
    {
        Validar.NoNulo(filtro, "filtro");
        Validar.Positivo(filtro.Limite, "limite");
        if (filtro.PrecioMinimo.HasValue && filtro.PrecioMaximo.HasValue && filtro.PrecioMinimo > filtro.PrecioMaximo)
        {
            throw new DatosInvalidosException("precio", "el precio mínimo no puede ser mayor que el máximo.");
        }
        StringBuilder sql = new StringBuilder(Columnas).Append("WHERE 1 = 1");
        (string, object?)[] parametros = new (string, object?)[6];
        int n = 0;
        if (filtro.SoloActivos)
        {
            sql.Append(" AND activo = 1");
        }
        if (filtro.PrecioMinimo.HasValue)
        {
            sql.Append(" AND precio_centavos >= @pmin");
            parametros[n++] = ("@pmin", ConversorValores.ACentavos(filtro.PrecioMinimo.Value));
        }
        if (filtro.PrecioMaximo.HasValue)
        {
            sql.Append(" AND precio_centavos <= @pmax");
            parametros[n++] = ("@pmax", ConversorValores.ACentavos(filtro.PrecioMaximo.Value));
        }
        if (!string.IsNullOrWhiteSpace(filtro.Marca))
        {
            sql.Append(" AND marca = @marca");
            parametros[n++] = ("@marca", filtro.Marca.Trim());
        }
        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            sql.Append(" AND categoria = @categoria");
            parametros[n++] = ("@categoria", filtro.Categoria.Trim());
        }
        if (!string.IsNullOrWhiteSpace(filtro.TextoNombre))
        {
            sql.Append(" AND nombre LIKE @texto ESCAPE '\\'");
            parametros[n++] = ("@texto", "%" + EscaparLike(filtro.TextoNombre.Trim()) + "%");
        }
        sql.Append(" ORDER BY sku LIMIT @limite;");
        parametros[n++] = ("@limite", filtro.Limite);

        (string, object?)[] exactos = new (string, object?)[n];
        for (int i = 0; i < n; i++)
        {
            exactos[i] = parametros[i];
        }
        return Leer(sql.ToString(), exactos);
    }

    public ArregloDinamico<string> ObtenerMarcas() => Textos("SELECT DISTINCT marca FROM electrodomesticos ORDER BY marca;");

    public ArregloDinamico<string> ObtenerCategorias() => Textos("SELECT DISTINCT categoria FROM electrodomesticos ORDER BY categoria;");

    public long Insertar(SqliteConnection c, SqliteTransaction t, Electrodomestico e, DateTime fecha)
    {
        Validar.NoNulo(e, "electrodomestico");
        if (AyudanteSql.Entero(c, t, "SELECT COUNT(*) FROM electrodomesticos WHERE sku = @sku;", ("@sku", e.Sku)) > 0)
        {
            throw new DatosInvalidosException("sku", $"ya existe un producto con SKU {e.Sku}.");
        }
        string fechaTexto = ConversorValores.FechaATexto(fecha);
        long id = AyudanteSql.Entero(c, t,
            "INSERT INTO electrodomesticos (sku, nombre, marca, categoria, peso_kg, volumen_m3, activo, fecha_alta) " +
            "VALUES (@sku, @nombre, @marca, @categoria, @peso, @volumen, 1, @fecha) RETURNING id_electrodomestico;",
            ("@sku", e.Sku), ("@nombre", e.Nombre), ("@marca", e.Marca), ("@categoria", e.Categoria),
            ("@peso", e.PesoKg), ("@volumen", e.VolumenM3), ("@fecha", fechaTexto));
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO historial_precios (id_electrodomestico, precio_centavos, vigente_desde, vigente_hasta) VALUES (@id, @precio, @fecha, NULL);",
            ("@id", id), ("@precio", ConversorValores.ACentavos(e.Precio)), ("@fecha", fechaTexto));
        return id;
    }

    public void CambiarPrecio(SqliteConnection c, SqliteTransaction t, long idElectrodomestico, decimal nuevoPrecio, DateTime fecha)
    {
        Validar.Positivo(nuevoPrecio, "nuevoPrecio");
        long centavos = ConversorValores.ACentavos(nuevoPrecio);
        long actual = AyudanteSql.Entero(c, t,
            "SELECT precio_centavos FROM historial_precios WHERE id_electrodomestico = @id AND vigente_hasta IS NULL;", ("@id", idElectrodomestico));
        if (actual == 0)
        {
            throw new EntidadNoEncontradaException("precio vigente del producto", idElectrodomestico.ToString(CultureInfo.InvariantCulture));
        }
        if (actual == centavos)
        {
            throw new DatosInvalidosException("nuevoPrecio", "es igual al precio vigente.");
        }
        string fechaTexto = ConversorValores.FechaATexto(fecha);
        AyudanteSql.Ejecutar(c, t,
            "UPDATE historial_precios SET vigente_hasta = @f WHERE id_electrodomestico = @id AND vigente_hasta IS NULL;",
            ("@f", fechaTexto), ("@id", idElectrodomestico));
        AyudanteSql.Ejecutar(c, t,
            "INSERT INTO historial_precios (id_electrodomestico, precio_centavos, vigente_desde, vigente_hasta) VALUES (@id, @p, @f, NULL);",
            ("@id", idElectrodomestico), ("@p", centavos), ("@f", fechaTexto));
    }

    public void DarDeBaja(SqliteConnection c, SqliteTransaction t, long idElectrodomestico)
    {
        int filas = AyudanteSql.Ejecutar(c, t, "UPDATE electrodomesticos SET activo = 0 WHERE id_electrodomestico = @id AND activo = 1;",
            ("@id", idElectrodomestico));
        if (filas == 0)
        {
            throw new DatosInvalidosException("producto", $"el producto {idElectrodomestico} no existe o ya estaba dado de baja.");
        }
    }

    public long RegistrarProducto(Electrodomestico e, long idAlmacen, int stockInicial, DateTime fecha)
    {
        Validar.NoNegativo(stockInicial, "stockInicial");
        return new EjecutorTransaccional(_fabrica).Ejecutar((c, t) =>
        {
            if (AyudanteSql.Entero(c, t, "SELECT COUNT(*) FROM almacenes WHERE id_almacen = @a;", ("@a", idAlmacen)) == 0)
            {
                throw new EntidadNoEncontradaException("almacén", idAlmacen.ToString(CultureInfo.InvariantCulture));
            }
            long id = Insertar(c, t, e, fecha);
            _inventario.Establecer(c, t, idAlmacen, id, stockInicial);
            return id;
        });
    }

    public void RegistrarCambioPrecio(long idElectrodomestico, decimal nuevoPrecio, DateTime fecha) =>
        new EjecutorTransaccional(_fabrica).Ejecutar((c, t) => CambiarPrecio(c, t, idElectrodomestico, nuevoPrecio, fecha));

    public void RegistrarBaja(long idElectrodomestico) =>
        new EjecutorTransaccional(_fabrica).Ejecutar((c, t) => DarDeBaja(c, t, idElectrodomestico));

    private ArregloDinamico<Electrodomestico> Leer(string sql, params (string Nombre, object? Valor)[] parametros)
    {
        ArregloDinamico<Electrodomestico> productos = new ArregloDinamico<Electrodomestico>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null, sql, parametros);
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            productos.Agregar(new Electrodomestico(lector.GetInt64(0), lector.GetString(1), lector.GetString(2), lector.GetString(3),
                lector.GetString(4), ConversorValores.DesdeCentavos(lector.GetInt64(5)), lector.GetDouble(6), lector.GetDouble(7),
                lector.GetInt64(8) == 1));
        }
        return productos;
    }

    private ArregloDinamico<string> Textos(string sql)
    {
        ArregloDinamico<string> textos = new ArregloDinamico<string>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null, sql);
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            textos.Agregar(lector.GetString(0));
        }
        return textos;
    }

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
