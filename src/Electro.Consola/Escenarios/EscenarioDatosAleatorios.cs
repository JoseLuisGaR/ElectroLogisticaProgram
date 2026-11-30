// Ruta: src/Electro.Consola/Escenarios/EscenarioDatosAleatorios.cs · Responsable: B
using System;
using System.Globalization;
using System.IO;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 6 · B: genera n solicitudes de venta aleatorias con semilla fija, las pasa por el buffer
/// de recepción hacia SQLite (sobre una copia de la base) y ordena los pedidos pendientes por
/// cada criterio con QuickSort y MergeSort (los mismos métodos de Core que usa la ventana).
/// Uso: <c>--aleatorios [n] [semilla]</c> (por omisión 200 y 2026).
/// </summary>
public sealed class EscenarioDatosAleatorios : IEscenarioConsola
{
    public string Clave => "ale";

    public string Titulo => "Datos aleatorios con semilla: ventas por el buffer y ordenamiento";

    public int Orden => 60;

    public string? ArgumentoCli => "--aleatorios";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        int n = Entero(contexto.ArgumentoPosicional(0), 200);
        int semilla = Entero(contexto.ArgumentoPosicional(1), 2026);
        SistemaElectro sistema = SistemaElectro.Abrir(contexto.CrearCopiaDeTrabajo("escenario_aleatorios"));

        long[] clientes = new long[10];
        int c = 0;
        foreach (Cliente cliente in sistema.Ventas.Clientes())
        {
            if (c < clientes.Length)
            {
                clientes[c++] = cliente.Id;
            }
        }
        Array.Resize(ref clientes, c);
        string[] skus = new string[sistema.Catalogo.CantidadSku];
        int s = 0;
        foreach (Electrodomestico producto in sistema.Catalogo.RecorrerInorden())
        {
            skus[s++] = producto.Sku;
        }

        SolicitudVenta[] solicitudes = GeneradorDatos.GenerarSolicitudes(n, semilla, clientes, skus, idAlmacen: 1);
        int procesadas = 0;
        int fallidas = 0;
        int rechazadasBuffer = 0;
        foreach (SolicitudVenta solicitud in solicitudes)
        {
            if (!sistema.Recepcion.Recibir(solicitud))
            {
                ResultadoProcesamiento parcial = sistema.Recepcion.ProcesarTodo();
                procesadas += parcial.Procesadas;
                fallidas += parcial.Fallidas;
                if (!sistema.Recepcion.Recibir(solicitud))
                {
                    rechazadasBuffer++;
                }
            }
        }
        ResultadoProcesamiento final = sistema.Recepcion.ProcesarTodo();
        procesadas += final.Procesadas;
        fallidas += final.Fallidas;
        o.WriteLine($"{n} solicitudes generadas con semilla {semilla} · buffer circular de {SistemaElectro.CapacidadBufferRecepcion}");
        o.WriteLine($"Ventas registradas: {procesadas} · rechazadas por regla de negocio (p. ej. sin stock): {fallidas} · rechazadas por buffer lleno: {rechazadasBuffer}");
        o.WriteLine($"Pedidos en la cola de despacho: {sistema.Despacho.Pendientes}");

        ResumenPedido[] pendientes = sistema.Despacho.PendientesPorPrioridad();
        foreach (CriterioOrden criterio in Enum.GetValues<CriterioOrden>())
        {
            IComparador<ResumenPedido> comparador = FabricaComparadores.Crear(criterio);
            ResumenPedido[] porQuick = (ResumenPedido[])pendientes.Clone();
            ResumenPedido[] porMerge = (ResumenPedido[])pendientes.Clone();
            new QuickSort3Vias<ResumenPedido>().Ordenar(porQuick, porQuick.Length, comparador);
            new MergeSort<ResumenPedido>().Ordenar(porMerge, porMerge.Length, comparador);
            bool coinciden = true;
            for (int i = 0; i < porQuick.Length; i++)
            {
                coinciden &= comparador.Comparar(porQuick[i], porMerge[i]) == 0;
            }
            o.WriteLine();
            o.WriteLine($"Ordenados por {criterio} (QuickSort y MergeSort {(coinciden ? "coinciden" : "NO coinciden")}); primeros 5:");
            for (int i = 0; i < Math.Min(5, porQuick.Length); i++)
            {
                o.WriteLine("   " + porQuick[i]);
            }
        }
        return 0;
    }

    private static int Entero(string? texto, int porOmision) =>
        int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out int valor) && valor > 0 ? valor : porOmision;
}
