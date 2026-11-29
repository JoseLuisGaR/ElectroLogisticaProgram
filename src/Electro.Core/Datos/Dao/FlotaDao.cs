// Ruta: src/Electro.Core/Datos/Dao/FlotaDao.cs · Responsable: C
using System;
using Electro.Core.Asignacion;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Microsoft.Data.Sqlite;

namespace Electro.Core.Datos.Dao;

public sealed class FlotaDao : IFlotaDao
{
    private const string ColumnasVehiculo =
        "SELECT id_vehiculo, placa, descripcion, capacidad_volumen_m3, capacidad_peso_kg, id_almacen_base FROM vehiculos ";

    private const string FiltroEnviosActivos = "p.estado IN ('PREPARACION', 'EN_TRANSITO')";

    private readonly IFabricaConexiones _fabrica;
    private readonly IPedidoDao _pedidos;
    private readonly IEnvioDao _envios;

    public FlotaDao(IFabricaConexiones fabrica)
    {
        _fabrica = Validar.NoNulo(fabrica, "fabrica");
        _pedidos = new PedidoDao(fabrica);
        _envios = new EnvioDao(fabrica);
    }

    public ArregloDinamico<Vehiculo> ObtenerVehiculosActivos()
    {
        ArregloDinamico<Vehiculo> vehiculos = new ArregloDinamico<Vehiculo>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null, ColumnasVehiculo + "WHERE activo = 1 ORDER BY id_vehiculo;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            vehiculos.Agregar(LeerVehiculo(lector));
        }
        return vehiculos;
    }

    public Vehiculo? ObtenerVehiculo(SqliteConnection c, SqliteTransaction? t, long idVehiculo)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t, ColumnasVehiculo + "WHERE id_vehiculo = @id AND activo = 1;", ("@id", idVehiculo));
        using SqliteDataReader lector = comando.ExecuteReader();
        return lector.Read() ? LeerVehiculo(lector) : null;
    }

    public ArregloDinamico<AsignacionVigente> ObtenerAsignacionesVigentes()
    {
        ArregloDinamico<AsignacionVigente> asignaciones = new ArregloDinamico<AsignacionVigente>();
        using SqliteConnection conexion = _fabrica.Abrir();
        using SqliteCommand comando = AyudanteSql.Crear(conexion, null,
            "SELECT a.id_asignacion, a.id_envio, a.id_vehiculo, p.id_nodo_destino, p.volumen_m3, p.peso_kg, a.fecha_asignacion " +
            "FROM asignaciones_envio a JOIN v_paquetes p ON p.id_envio = a.id_envio " +
            $"WHERE a.vigente = 1 AND {FiltroEnviosActivos} ORDER BY a.id_asignacion;");
        using SqliteDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            asignaciones.Agregar(LeerAsignacion(lector));
        }
        return asignaciones;
    }

    public AsignacionVigente? ObtenerAsignacionVigente(SqliteConnection c, SqliteTransaction t, long idEnvio)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t,
            "SELECT a.id_asignacion, a.id_envio, a.id_vehiculo, p.id_nodo_destino, p.volumen_m3, p.peso_kg, a.fecha_asignacion " +
            "FROM asignaciones_envio a JOIN v_paquetes p ON p.id_envio = a.id_envio " +
            "WHERE a.vigente = 1 AND a.id_envio = @e;", ("@e", idEnvio));
        using SqliteDataReader lector = comando.ExecuteReader();
        return lector.Read() ? LeerAsignacion(lector) : null;
    }

    public (double VolumenM3, double PesoKg) CargaActual(SqliteConnection c, SqliteTransaction t, long idVehiculo)
    {
        using SqliteCommand comando = AyudanteSql.Crear(c, t,
            "SELECT COALESCE(SUM(p.volumen_m3), 0), COALESCE(SUM(p.peso_kg), 0) " +
            "FROM asignaciones_envio a JOIN v_paquetes p ON p.id_envio = a.id_envio " +
            $"WHERE a.vigente = 1 AND a.id_vehiculo = @v AND {FiltroEnviosActivos};", ("@v", idVehiculo));
        using SqliteDataReader lector = comando.ExecuteReader();
        lector.Read();
        return (lector.GetDouble(0), lector.GetDouble(1));
    }

    public long InsertarAsignacion(SqliteConnection c, SqliteTransaction t, long idEnvio, long idVehiculo, DateTime fecha)
    {
        return AyudanteSql.Entero(c, t,
            "INSERT INTO asignaciones_envio (id_envio, id_vehiculo, fecha_asignacion, vigente) VALUES (@e, @v, @f, 1) RETURNING id_asignacion;",
            ("@e", idEnvio), ("@v", idVehiculo), ("@f", ConversorValores.FechaATexto(fecha)));
    }

    public void AnularAsignacion(SqliteConnection c, SqliteTransaction t, long idAsignacion)
    {
        int filas = AyudanteSql.Ejecutar(c, t, "UPDATE asignaciones_envio SET vigente = 0 WHERE id_asignacion = @id AND vigente = 1;",
            ("@id", idAsignacion));
        if (filas == 0)
        {
            throw new DatosInvalidosException("asignacion", $"la asignación {idAsignacion} no existe o ya no está vigente.");
        }
    }

    public void ReactivarAsignacion(SqliteConnection c, SqliteTransaction t, long idAsignacion)
    {
        int filas = AyudanteSql.Ejecutar(c, t, "UPDATE asignaciones_envio SET vigente = 1 WHERE id_asignacion = @id AND vigente = 0;",
            ("@id", idAsignacion));
        if (filas == 0)
        {
            throw new DatosInvalidosException("asignacion", $"la asignación {idAsignacion} no existe o ya está vigente.");
        }
    }

    public long[] RegistrarAsignaciones(ResultadoAsignacion resultado, DateTime fecha)
    {
        Validar.NoNulo(resultado, "resultado");
        return new EjecutorTransaccional(_fabrica).Ejecutar((c, t) =>
        {
            long[] ids = new long[resultado.CantidadAsignados];
            for (int i = 0; i < resultado.CantidadAsignados; i++)
            {
                AsignacionPaquete asignacion = resultado.Asignaciones[i];
                Paquete actual = _envios.ObtenerPorId(c, t, asignacion.Paquete.IdEnvio);
                if (actual.Estado != EstadoEnvio.Preparacion || ObtenerAsignacionVigente(c, t, actual.IdEnvio) != null)
                {
                    throw new DatosInvalidosException("asignacion", $"el envío {actual.NumeroGuia} ya no está disponible para asignar.");
                }
                _pedidos.CambiarEstado(c, t, actual.IdPedido, EstadoPedido.Pendiente, EstadoPedido.Asignado,
                    $"Asignación First-Fit Decreasing a {asignacion.Vehiculo.Placa}", fecha);
                ids[i] = InsertarAsignacion(c, t, actual.IdEnvio, asignacion.Vehiculo.Id, fecha);
            }
            return ids;
        });
    }

    private static Vehiculo LeerVehiculo(SqliteDataReader l) =>
        new Vehiculo(l.GetInt64(0), l.GetString(1), l.GetString(2), l.GetDouble(3), l.GetDouble(4), l.GetInt64(5));

    private static AsignacionVigente LeerAsignacion(SqliteDataReader l) => new AsignacionVigente
    {
        IdAsignacion = l.GetInt64(0),
        IdEnvio = l.GetInt64(1),
        IdVehiculo = l.GetInt64(2),
        IdNodoDestino = l.GetInt64(3),
        VolumenM3 = l.GetDouble(4),
        PesoKg = l.GetDouble(5),
        Fecha = ConversorValores.FechaDesde(l.GetString(6))
    };
}
