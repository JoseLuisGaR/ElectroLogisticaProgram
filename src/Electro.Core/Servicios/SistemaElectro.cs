// Ruta: src/Electro.Core/Servicios/SistemaElectro.cs · Responsable: A
// Versión final (Fase 7): memoria reconstruida (cola, pila, flota, ABB de SKU y de guías, grafo y rutas)
// y servicios de ventas, deshacer, despacho, recepción, asignación, catálogo, rutas y respaldo.
using System;
using System.IO;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Respaldo;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Despacho;

namespace Electro.Core.Servicios;

/// <summary>
/// Raíz de composición y fachada única de Electro.Core. La app de ventana y la consola solo
/// hablan con esta clase y con los servicios que expone; nunca con SQLite directamente.
/// </summary>
public sealed class SistemaElectro
{
    /// <summary>Capacidad del buffer circular de recepción.</summary>
    public const int CapacidadBufferRecepcion = 64;

    private readonly IFabricaConexiones _fabrica;
    private readonly CargadorMemoria _cargador;

    private SistemaElectro(string rutaBaseDatos, IFabricaConexiones fabrica, IReloj reloj)
    {
        RutaBaseDatos = rutaBaseDatos;
        _fabrica = fabrica;
        Reloj = reloj;

        _cargador = new CargadorMemoria(fabrica);
        Memoria = _cargador.CargarTodo();

        RegistroVentasDao registroVentas = new RegistroVentasDao(fabrica);
        PedidoDao pedidos = new PedidoDao(fabrica);
        EnvioDao envios = new EnvioDao(fabrica);
        FlotaDao flota = new FlotaDao(fabrica);

        Auditoria = new BitacoraAuditoria(reloj);
        SembrarAuditoria();

        Ventas = new ServicioVentas(registroVentas, pedidos, new ClienteDao(fabrica), new RedDao(fabrica), Memoria, reloj, Auditoria);
        Deshacer = new ServicioDeshacer(registroVentas, Memoria, reloj, Auditoria);
        Despacho = new ServicioDespacho(registroVentas, Memoria, reloj, Auditoria);
        Recepcion = new ServicioRecepcion(ServicioRecepcion.CrearBuffer(TipoBuffer.Circular, CapacidadBufferRecepcion), Ventas);
        Asignacion = new ServicioAsignacion(flota, envios, pedidos, Memoria, reloj, Auditoria);
        Almacenes = new ServicioAlmacen(new RedDao(fabrica), new InventarioDao(fabrica), fabrica, Memoria, Auditoria);
        Catalogo = new ServicioCatalogo(new CatalogoDao(fabrica), new InventarioDao(fabrica), Memoria, reloj, Auditoria, Almacenes);
        Rutas = new ServicioRutas(new RedDao(fabrica), new RutaDao(fabrica), flota, fabrica, Memoria, reloj, Auditoria);
        Respaldo = new ServicioRespaldo(fabrica);
    }

    /// <summary>Pila de auditoría: toda acción (exitosa o rechazada) del tope (reciente) al fondo.</summary>
    public BitacoraAuditoria Auditoria { get; }

    /// <summary>Capacidad y ocupación de los almacenes; entrada de mercancía con validación de espacio.</summary>
    public ServicioAlmacen Almacenes { get; }

    /// <summary>Siembra la pila de auditoría con las operaciones aplicadas de bitacora_operaciones (más antigua primero).</summary>
    private void SembrarAuditoria()
    {
        Auditoria.Limpiar();
        OperacionRegistrada[] aplicadas = new OperacionRegistrada[Memoria.Pila.Cantidad];
        int i = aplicadas.Length;
        foreach (OperacionRegistrada operacion in Memoria.Pila)
        {
            aplicadas[--i] = operacion;   // la pila se recorre del tope al fondo
        }
        foreach (OperacionRegistrada operacion in aplicadas)
        {
            Auditoria.RegistrarEn(operacion.Fecha, CategoriaAuditoria.Ventas, "Operación persistida", operacion.Descripcion());
        }
    }

    public ServicioCatalogo Catalogo { get; }

    public ServicioRutas Rutas { get; }

    /// <summary>Respaldo, restauración y verificación de integridad de la base.</summary>
    public ServicioRespaldo Respaldo { get; }

    /// <summary>Restaura la base desde un respaldo y reconstruye toda la memoria.</summary>
    public void RestaurarDesde(string rutaRespaldo)
    {
        Respaldo.Restaurar(rutaRespaldo);
        Recargar();
    }

    public string RutaBaseDatos { get; }

    /// <summary>Reloj compartido por los servicios (inyectable en pruebas).</summary>
    public IReloj Reloj { get; }

    /// <summary>Estructuras en memoria reconstruidas desde SQLite.</summary>
    public EstadoMemoria Memoria { get; }

    public ServicioVentas Ventas { get; }

    public ServicioDeshacer Deshacer { get; }

    public ServicioDespacho Despacho { get; }

    public ServicioRecepcion Recepcion { get; }

    public ServicioAsignacion Asignacion { get; }

    /// <summary>
    /// Abre la base indicada. Si el archivo no existe (o está vacío) la crea con el esquema y
    /// los datos de prueba. Si existe pero no es una base de ElectroLogística, la rechaza.
    /// Después reconstruye la memoria desde SQLite (regla 3).
    /// </summary>
    public static SistemaElectro Abrir(string rutaBaseDatos, IReloj? reloj = null)
    {
        string ruta = Path.GetFullPath(Validar.TextoNoVacio(rutaBaseDatos, "rutaBaseDatos"));
        FabricaConexiones fabrica = new FabricaConexiones(ruta);
        if (!InicializadorBaseDatos.EsquemaExiste(fabrica))
        {
            bool archivoVacio = File.Exists(ruta) && new FileInfo(ruta).Length == 0;
            if (File.Exists(ruta) && !archivoVacio)
            {
                throw new ElectroException($"El archivo {ruta} no contiene el esquema de ElectroLogística.");
            }
            InicializadorBaseDatos.Crear(ruta, incluirDatosPrueba: true, sobrescribir: archivoVacio);
        }
        InicializadorBaseDatos.Migrar(fabrica);
        return new SistemaElectro(ruta, fabrica, reloj ?? new RelojSistema());
    }

    /// <summary>
    /// datos/electro.db en la raíz del repositorio (la carpeta con ElectroLogistica.sln, buscada
    /// hacia arriba desde el ejecutable); si no se encuentra, datos/electro.db junto al ejecutable.
    /// </summary>
    public static string RutaPredeterminada()
    {
        DirectoryInfo? directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio != null)
        {
            if (File.Exists(Path.Combine(directorio.FullName, "ElectroLogistica.sln")))
            {
                return Path.Combine(directorio.FullName, "datos", "electro.db");
            }
            directorio = directorio.Parent;
        }
        return Path.Combine(AppContext.BaseDirectory, "datos", "electro.db");
    }

    /// <summary>Reconstruye toda la memoria desde SQLite (por ejemplo, tras cambios externos).</summary>
    public void Recargar()
    {
        _cargador.RecargarEn(Memoria);
        Auditoria.Registrar(CategoriaAuditoria.Almacen, "Recargar memoria", "estructuras reconstruidas desde SQLite");
    }

    /// <summary>Filas de cada una de las 16 tablas (tabla → filas), sin exponer tipos de la capa de datos.</summary>
    public ParClaveValor<string, long>[] ConteoTablas()
    {
        ConteoTabla[] conteos = InicializadorBaseDatos.ContarFilas(_fabrica);
        ParClaveValor<string, long>[] pares = new ParClaveValor<string, long>[conteos.Length];
        for (int i = 0; i < conteos.Length; i++)
        {
            pares[i] = new ParClaveValor<string, long>(conteos[i].Tabla, conteos[i].Filas);
        }
        return pares;
    }
}
