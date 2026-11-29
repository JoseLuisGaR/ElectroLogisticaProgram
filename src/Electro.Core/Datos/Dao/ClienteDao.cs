// Ruta: src/Electro.Core/Datos/Dao/ClienteDao.cs · Responsable: C
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public sealed class ClienteDao : IClienteDao
{
    private const string Columnas =
        "SELECT c.id_cliente, c.nombre, c.telefono, c.correo, c.id_nodo_domicilio, n.codigo_postal " +
        "FROM clientes c JOIN nodos_red n ON n.id_nodo = c.id_nodo_domicilio ";

    private readonly IFabricaConexiones _fabrica;

    public ClienteDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
    }

    public ArregloDinamico<Cliente> ObtenerTodos()
    {
        ArregloDinamico<Cliente> clientes = new ArregloDinamico<Cliente>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null, Columnas + "ORDER BY c.id_cliente;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            clientes.Agregar(Leer(lector));
        }
        return clientes;
    }

    public Cliente? ObtenerPorId(long idCliente)
    {
        using SqliteConnection conexion = _fabrica.Abrir();
        return Buscar(conexion, null, idCliente);
    }

    public Cliente? ObtenerPorId(SqliteConnection c, SqliteTransaction t, long idCliente) => Buscar(c, t, idCliente);

    private static Cliente? Buscar(SqliteConnection c, SqliteTransaction? t, long idCliente)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t, Columnas + "WHERE c.id_cliente = @id;", ("@id", idCliente));
        using SqliteDataReader lector = comando.ExecuteReader();
        return lector.Read() ? Leer(lector) : null;
    }

    private static Cliente Leer(SqliteDataReader l) =>
        new Cliente(l.GetInt64(0), l.GetString(1), l.GetString(2), l.GetString(3), l.GetInt64(4), l.GetString(5));
}
