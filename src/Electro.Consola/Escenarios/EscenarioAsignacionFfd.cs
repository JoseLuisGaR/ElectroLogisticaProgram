// Ruta: src/Electro.Consola/Escenarios/EscenarioAsignacionFfd.cs · Responsable: A
using System.Globalization;
using System.IO;
using Electro.Core.Asignacion;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 3 · A: despacho de un lote priorizado con First-Fit Decreasing (ESC-05 y ESC-06) sobre
/// una copia de la base. Uso: <c>--ffd [tamaño del lote]</c>.
/// </summary>
public sealed class EscenarioAsignacionFfd : IEscenarioConsola
{
    public string Clave => "ffd";

    public string Titulo => "Despacho priorizado y asignación First-Fit Decreasing";

    public int Orden => 35;

    public string? ArgumentoCli => "--ffd";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        int lote = int.TryParse(contexto.ArgumentoPosicional(0), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : 10;
        string ruta = contexto.CrearCopiaDeTrabajo("escenario_ffd");
        SistemaElectro sistema = SistemaElectro.Abrir(ruta);
        o.WriteLine($"Base de trabajo (copia): {ruta}");

        o.WriteLine();
        o.WriteLine("Cola de despacho por prioridad (puntaje = urgencia × 10 + tipo):");
        int posicion = 1;
        foreach (ResumenPedido p in sistema.Despacho.PendientesPorPrioridad())
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0}. {1}  U{2} {3,-10} puntaje {4}  {5:F3} m³  {6:F1} kg",
                posicion++, p.Folio, p.Urgencia, p.TipoEntrega, CalculadoraPrioridad.Puntaje(p.Urgencia, p.TipoEntrega), p.VolumenM3, p.PesoKg));
        }

        MostrarFlota(o, sistema, "Flota antes del lote:");
        ResultadoAsignacion r = sistema.Asignacion.AsignarSiguienteLote(lote);
        o.WriteLine();
        o.WriteLine($"Lote de hasta {lote} pedidos → asignados {r.CantidadAsignados} en {r.VehiculosUsados} vehículo(s), sin lugar {r.CantidadNoAsignados}:");
        foreach (AsignacionPaquete a in r.Asignaciones)
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0} ({1:F3} m³, {2:F1} kg) → {3}",
                a.Paquete.NumeroGuia, a.Paquete.VolumenM3, a.Paquete.PesoKg, a.Vehiculo.Placa));
        }
        foreach (Paquete p in r.NoAsignados)
        {
            o.WriteLine($"   {p.NumeroGuia} sin lugar: sigue en la cola");
        }
        MostrarFlota(o, sistema, "Flota después del lote:");
        o.WriteLine($"Pedidos que quedan en la cola: {sistema.Despacho.Pendientes}");
        return 0;
    }

    private static void MostrarFlota(TextWriter o, SistemaElectro sistema, string titulo)
    {
        o.WriteLine();
        o.WriteLine(titulo);
        foreach (Vehiculo v in sistema.Despacho.Vehiculos())
        {
            o.WriteLine(string.Format(CultureInfo.InvariantCulture, "   {0,-8} volumen {1,6:F2}/{2,5:F1} m³   peso {3,7:F1}/{4,5:F0} kg",
                v.Placa, v.VolumenUsadoM3, v.CapacidadVolumenM3, v.PesoUsadoKg, v.CapacidadPesoKg));
        }
    }
}
