// Ruta: tests/Electro.Tests/Fase7/MemoriaTests.cs · Responsable: A
using System;
using System.IO;
using System.Runtime.CompilerServices;
using Electro.Core.Datos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>
/// Regla 8 («sin fugas de memoria» en .NET): los nodos retirados no quedan referenciados y el
/// recolector los libera; ninguna conexión de SQLite queda abierta después de las operaciones.
/// </summary>
public class MemoriaTests
{
    private static void Recolectar()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    [Fact]
    public void Abb_NodoEliminadoSeLibera()
    {
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());
        WeakReference nodo = InsertarYEliminarHoja(arbol);

        Recolectar();

        Assert.False(nodo.IsAlive);
        Assert.Equal(2, arbol.Cantidad);
    }

    [Fact]
    public void Abb_SucesorRetiradoEnEliminacionConDosHijosSeLibera()
    {
        ArbolBinarioBusqueda<long, string> arbol = new ArbolBinarioBusqueda<long, string>(new ComparadorEntero64());
        WeakReference sucesor = EliminarRaizConDosHijos(arbol);

        Recolectar();

        Assert.False(sucesor.IsAlive);
        Assert.True(arbol.EsValido());
    }

    [Fact]
    public void Flota_VehiculoQuitadoSeLibera()
    {
        FlotaVehicular flota = new FlotaVehicular();
        WeakReference vehiculo = AgregarYQuitar(flota);

        Recolectar();

        Assert.False(vehiculo.IsAlive);
    }

    [Fact]
    public void ListaEnlazada_NodosVaciadosSeLiberan()
    {
        ListaEnlazadaCola<object> cola = new ListaEnlazadaCola<object>();
        WeakReference[] referencias = EncolarVarios(cola, 100);
        VaciarSinRetener(cola);

        Recolectar();

        foreach (WeakReference referencia in referencias)
        {
            Assert.False(referencia.IsAlive);
        }
    }

    [Fact]
    public void SistemaCompleto_NoDejaConexionesAbiertas()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        SolicitudVenta solicitud = new SolicitudVenta(1, 1, 4, TipoEntrega.Express);
        solicitud.AgregarRenglon("PEQ-BRI-004", 1);
        sistema.Ventas.RegistrarVenta(solicitud);
        sistema.Deshacer.Deshacer();
        sistema.Catalogo.Filtrar(new FiltroCatalogo { Marca = "Brisa" });
        sistema.Asignacion.AsignarSiguienteLote(5);
        sistema.Rutas.PlanificarRutaVehiculo(1);
        sistema.Respaldo.VerificarIntegridad();

        // Sin pool de conexiones: si alguna conexión siguiera abierta, Windows impediría mover el archivo.
        string movida = bd.Ruta + ".movida";
        File.Move(bd.Ruta, movida);
        File.Move(movida, bd.Ruta);
        Assert.False(File.Exists(bd.Ruta + "-journal"));
    }

    [Fact]
    public void FabricaConexiones_DisposeCierraElArchivo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear(conDatosPrueba: false);
        using (SqliteConnection conexion = new FabricaConexiones(bd.Ruta).Abrir())
        {
            Assert.Equal(System.Data.ConnectionState.Open, conexion.State);
        }

        File.Move(bd.Ruta, bd.Ruta + ".x");
        File.Move(bd.Ruta + ".x", bd.Ruta);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference InsertarYEliminarHoja(ArbolBinarioBusqueda<long, string> arbol)
    {
        arbol.Insertar(50, "raíz");
        arbol.Insertar(30, "hoja");
        arbol.Insertar(70, "otra");
        WeakReference nodo = new WeakReference(arbol.Raiz!.Izquierdo);
        arbol.Eliminar(30);
        return nodo;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference EliminarRaizConDosHijos(ArbolBinarioBusqueda<long, string> arbol)
    {
        foreach (long clave in new long[] { 50, 30, 70, 60, 80 })
        {
            arbol.Insertar(clave, "v" + clave);
        }
        WeakReference sucesor = new WeakReference(arbol.Raiz!.Derecho!.Izquierdo);   // nodo 60
        arbol.Eliminar(50);                                                            // 60 sube como clave; su nodo sale
        return sucesor;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AgregarYQuitar(FlotaVehicular flota)
    {
        Vehiculo uno = new Vehiculo(1, "A-1", "Uno", 1, 1, 1);
        flota.Agregar(uno);
        flota.Agregar(new Vehiculo(2, "A-2", "Dos", 1, 1, 1));
        flota.Quitar(1);
        return new WeakReference(uno);
    }

    /// <summary>En un método aparte para que el JIT de depuración no retenga el último valor devuelto.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void VaciarSinRetener(ListaEnlazadaCola<object> cola)
    {
        while (!cola.EstaVacio)
        {
            cola.Desencolar();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] EncolarVarios(ListaEnlazadaCola<object> cola, int cantidad)
    {
        WeakReference[] referencias = new WeakReference[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            object elemento = new object();
            referencias[i] = new WeakReference(elemento);
            cola.Encolar(elemento);
        }
        return referencias;
    }
}
