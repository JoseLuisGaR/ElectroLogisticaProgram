// Ruta: src/Electro.Consola/Escenarios/EscenarioRedYCapacidades.cs · Responsable: C
using System.Globalization;
using System.IO;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Grafos;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Extensiones: matriz de adyacencia, conexión de un tramo nuevo (DOM-08 → DOM-09) que vuelve
/// alcanzable un destino aislado, rechazo por capacidad del almacén y pila de auditoría, sobre una
/// copia de la base. Uso: <c>--red-capacidades</c>.
/// </summary>
public sealed class EscenarioRedYCapacidades : IEscenarioConsola
{
    public string Clave => "red";

    public string Titulo => "Matriz de adyacencia, conectar tramo, capacidad de almacén y auditoría";

    public int Orden => 95;

    public string? ArgumentoCli => "--red-capacidades";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        string ruta = contexto.CrearCopiaDeTrabajo("escenario_red_capacidades");
        SistemaElectro sistema = SistemaElectro.Abrir(ruta);
        o.WriteLine($"Base de trabajo (copia): {ruta}");

        MatrizAdyacencia m = sistema.Rutas.Matriz();
        o.WriteLine();
        o.WriteLine(string.Format(CultureInfo.InvariantCulture, "Matriz de adyacencia {0}×{0} · {1} tramos · densidad {2:P1} (· = sin tramo, x = cerrado)",
            m.Tamano, m.CantidadTramos, m.Densidad));
        o.Write("         ");
        for (int j = 0; j < m.Tamano; j++)
        {
            o.Write(m.Codigo(j).Substring(m.Codigo(j).IndexOf('-') + 1).PadLeft(6));
        }
        o.WriteLine();
        for (int i = 0; i < m.Tamano; i++)
        {
            o.Write(m.Codigo(i).PadRight(9));
            for (int j = 0; j < m.Tamano; j++)
            {
                string celda = i == j ? "—" : !m.ExisteTramo(i, j) ? "·" : !m.EstaAbierto(i, j) ? "x" : m.Costo(i, j).ToString("F1", CultureInfo.InvariantCulture);
                o.Write(celda.PadLeft(6));   // números alineados a la derecha, 1 decimal fijo
            }
            o.WriteLine();
        }

        o.WriteLine();
        o.WriteLine($"ALM-NTE → DOM-09 antes: alcanzable = {sistema.Rutas.Camino(1, 14).Alcanzable}");
        ResultadoRecalculo r = sistema.Rutas.ConectarTramo(13, 14, 3.5, 7);
        o.WriteLine($"Conectar DOM-08 → DOM-09 (tramo {r.IdTramo}): rutas evaluadas {r.RutasEvaluadas}, recalculadas {r.CantidadAfectadas}");
        o.WriteLine(string.Format(CultureInfo.InvariantCulture, "ALM-NTE → DOM-09 después: {0:F2} min", sistema.Rutas.Camino(1, 14).CostoTotal));

        o.WriteLine();
        o.WriteLine("Ocupación de almacenes:");
        foreach (OcupacionAlmacen a in sistema.Almacenes.Ocupacion())
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0,-8} {1,10:F3} / {2,10:F3} m³ {3,7:F1} %", a.Almacen.Codigo, a.OcupadoM3, a.CapacidadM3, a.PorcentajeOcupacion));
        }
        try
        {
            sistema.Almacenes.Reabastecer("REF-HOG-003", 3, 50);
        }
        catch (CapacidadAlmacenExcedidaException ex)
        {
            o.WriteLine("Reabastecer 50 × REF-HOG-003 en SUC-CEN → RECHAZADO: " + ex.Message);
        }

        o.WriteLine();
        o.WriteLine("Pila de auditoría (tope primero, 5 más recientes):");
        foreach (EventoAuditoria e in sistema.Auditoria.Recientes(5))
        {
            o.WriteLine("   " + e);
        }
        return 0;
    }
}
