// Ruta: src/Electro.Consola/Escenarios/EscenarioRuteoDinamico.cs · Responsable: A
using System.Globalization;
using System.IO;
using Electro.Core.Asignacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 5 · A: el mismo escenario de ruteo dinámico que ofrece la pestaña Rutas. Asigna los
/// pendientes con FFD, planifica las rutas, cierra un tramo usado por una ruta (solo esa se
/// recalcula), sube el costo de un tramo ajeno (ninguna se recalcula) y reabre el tramo cerrado
/// hacia DOM-09 (el domicilio aislado se vuelve alcanzable). Trabaja sobre una copia de la base.
/// </summary>
public sealed class EscenarioRuteoDinamico : IEscenarioConsola
{
    public string Clave => "rut";

    public string Titulo => "Ruteo dinámico: cerrar, cambiar costo y reabrir tramos";

    public int Orden => 55;

    public string? ArgumentoCli => "--ruteo-dinamico";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        SistemaElectro sistema = SistemaElectro.Abrir(contexto.CrearCopiaDeTrabajo("escenario_ruteo"));

        ResultadoAsignacion lote = sistema.Asignacion.AsignarSiguienteLote(20);
        o.WriteLine($"1) Lote FFD: {lote.CantidadAsignados} envíos asignados en {lote.VehiculosUsados} vehículo(s).");

        foreach (Vehiculo vehiculo in sistema.Despacho.Vehiculos())
        {
            try
            {
                RutaPlanificada ruta = sistema.Rutas.PlanificarRutaVehiculo(vehiculo.Id);
                o.WriteLine();
                o.WriteLine(sistema.Rutas.HojaDeRuta(ruta.IdRuta).ATexto());
            }
            catch (Electro.Core.Comun.DatosInvalidosException)
            {
                // El vehículo no tiene envíos asignados: no se planifica.
            }
        }

        RutaPlanificada? conParadas = null;
        foreach (RutaPlanificada ruta in sistema.Rutas.RutasActivas())
        {
            if (conParadas == null && ruta.CantidadParadas > 0 && ruta.Paradas[0].Camino.Longitud > 1)
            {
                conParadas = ruta;
            }
        }
        if (conParadas == null)
        {
            o.WriteLine("No hay rutas con tramos para el escenario.");
            return 1;
        }

        ParadaPlanificada primera = conParadas.Paradas[0];
        AristaVial? usado = BuscarTramo(sistema.Memoria.Grafo, primera.Camino.Nodos[0], primera.Camino.Nodos[1]);
        o.WriteLine($"2) Se cierra el tramo {usado!.IdTramo} ({usado.Origen.Codigo} → {usado.Destino.Codigo}), usado por la ruta {conParadas.IdRuta}.");
        Mostrar(o, sistema, sistema.Rutas.CerrarTramo(usado.IdTramo));

        AristaVial? ajeno = null;
        foreach (AristaVial tramo in sistema.Rutas.Tramos())
        {
            bool enAlgunArbol = false;
            foreach (RutaPlanificada ruta in sistema.Rutas.RutasActivas())
            {
                foreach (ResultadoDijkstra arbol in ruta.ArbolesUsados)
                {
                    enAlgunArbol |= arbol.TramoEnArbol(tramo.IdTramo);
                }
            }
            if (ajeno == null && tramo.Habilitada && !enAlgunArbol)
            {
                ajeno = tramo;
            }
        }
        if (ajeno != null)
        {
            o.WriteLine($"3) Se sube el costo del tramo {ajeno.IdTramo} ({ajeno.Origen.Codigo} → {ajeno.Destino.Codigo}), que ninguna ruta usa.");
            Mostrar(o, sistema, sistema.Rutas.CambiarCostoTramo(ajeno.IdTramo, ajeno.Costo + 30));
        }

        o.WriteLine("4) Se reabre el tramo 41 (ACO-PON → DOM-09): el domicilio aislado se vuelve alcanzable.");
        Mostrar(o, sistema, sistema.Rutas.AbrirTramo(41));
        return 0;
    }

    private static void Mostrar(TextWriter o, SistemaElectro sistema, ResultadoRecalculo r)
    {
        o.WriteLine($"   Rutas evaluadas: {r.RutasEvaluadas} · afectadas y recalculadas: {r.CantidadAfectadas}");
        for (int i = 0; i < r.CantidadAfectadas; i++)
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   Ruta {0} → ruta {1}: {2:0.##} min → {3:0.##} min (inalcanzables {4} → {5})",
                r.RutasAnteriores[i].IdRuta, r.RutasNuevas[i].IdRuta, r.RutasAnteriores[i].CostoTotal, r.RutasNuevas[i].CostoTotal,
                r.RutasAnteriores[i].CantidadInalcanzables, r.RutasNuevas[i].CantidadInalcanzables));
            o.WriteLine(sistema.Rutas.HojaDeRuta(r.RutasNuevas[i].IdRuta).ATexto());
        }
    }

    private static AristaVial? BuscarTramo(GrafoLogistico grafo, int origen, int destino)
    {
        foreach (AristaVial arista in grafo.NodoEn(origen).Salidas())
        {
            if (arista.Destino.Indice == destino)
            {
                return arista;
            }
        }
        return null;
    }
}
