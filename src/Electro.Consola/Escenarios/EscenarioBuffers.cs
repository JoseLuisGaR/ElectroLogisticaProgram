// Ruta: src/Electro.Consola/Escenarios/EscenarioBuffers.cs · Responsable: B
using System.Globalization;
using System.IO;
using System.Text;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 2 · B: compara el buffer de recepción como cola circular sobre arreglo estático frente
/// a la lista enlazada dinámica. Muestra el comportamiento al llenarse, la vuelta circular y el
/// consumo de memoria medido y estimado; exporta resultados/buffers_memoria.csv.
/// </summary>
public sealed class EscenarioBuffers : IEscenarioConsola
{
    private static readonly int[] Capacidades = { 1_000, 10_000, 100_000 };
    private static readonly double[] Ocupaciones = { 0.10, 0.50, 1.00 };

    public string Clave => "buf";

    public string Titulo => "Buffer de recepción: cola circular vs. lista enlazada";

    public int Orden => 20;

    public string? ArgumentoCli => "--buffers";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        MostrarComportamiento(o);
        o.WriteLine();
        string rutaCsv = Path.Combine(contexto.CarpetaResultados, "buffers_memoria.csv");
        MostrarMemoria(o, rutaCsv);
        return 0;
    }

    private static void MostrarComportamiento(TextWriter o)
    {
        o.WriteLine("1) Comportamiento con capacidad 4 (cola circular) y sin límite (lista enlazada)");
        ColaCircular<SolicitudVenta> circular = new ColaCircular<SolicitudVenta>(4);
        ListaEnlazadaCola<SolicitudVenta> lista = new ListaEnlazadaCola<SolicitudVenta>();
        for (int i = 1; i <= 5; i++)
        {
            SolicitudVenta solicitud = CrearSolicitud(i);
            bool aceptada = circular.Encolar(solicitud);
            lista.Encolar(solicitud);
            o.WriteLine($"   Solicitud S{i}: circular {(aceptada ? "aceptada" : "RECHAZADA (lleno)")}, lista aceptada");
        }
        o.WriteLine($"   Rechazados por la cola circular: {circular.Rechazados}");
        o.WriteLine($"   Circular: {Describir(circular)}");
        o.WriteLine($"   Lista:    {Describir(lista)}");

        o.WriteLine("   Se desencolan 2 y se encolan S6 y S7: el final da la vuelta al inicio del arreglo.");
        circular.Desencolar();
        circular.Desencolar();
        circular.Encolar(CrearSolicitud(6));
        circular.Encolar(CrearSolicitud(7));
        o.WriteLine($"   Circular: {Describir(circular)} (lleno = {circular.EstaLleno})");
    }

    private static void MostrarMemoria(TextWriter o, string rutaCsv)
    {
        o.WriteLine("2) Memoria estructural (bytes; sin contar las solicitudes apuntadas)");
        o.WriteLine($"   {"Capacidad",10} {"Elementos",10} {"Circ. medido",14} {"Circ. estim.",14} {"Lista medido",14} {"Lista estim.",14}");
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("capacidad,elementos,bytes_medidos_circular,bytes_estimados_circular,bytes_medidos_enlazada,bytes_estimados_enlazada");
        foreach (int capacidad in Capacidades)
        {
            foreach (double ocupacion in Ocupaciones)
            {
                int elementos = (int)(capacidad * ocupacion);
                ComparacionBuffers c = MedidorMemoria.CompararBuffers(capacidad, elementos);
                o.WriteLine($"   {c.Capacidad,10:N0} {c.Elementos,10:N0} {c.BytesMedidosCircular,14:N0} {c.BytesEstimadosCircular,14:N0} {c.BytesMedidosEnlazada,14:N0} {c.BytesEstimadosEnlazada,14:N0}");
                csv.Append(c.Capacidad.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(c.Elementos.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(c.BytesMedidosCircular.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(c.BytesEstimadosCircular.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(c.BytesMedidosEnlazada.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(c.BytesEstimadosEnlazada.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
        }
        File.WriteAllText(rutaCsv, csv.ToString(), new UTF8Encoding(false));
        o.WriteLine($"   CSV exportado: {rutaCsv}");
        o.WriteLine("   Lectura: la cola circular cuesta lo mismo vacía que llena (≈ 8 B por casilla reservada);");
        o.WriteLine("   la lista solo paga por lo que contiene, pero ≈ 32 B por elemento (cabecera + valor + enlace).");
    }

    private static SolicitudVenta CrearSolicitud(int numero)
    {
        SolicitudVenta solicitud = new SolicitudVenta(1 + numero % 3, 1, 1 + numero % 5, TipoEntrega.Estandar);
        solicitud.AgregarRenglon("SKU-" + numero.ToString("D4", CultureInfo.InvariantCulture), 1);
        return solicitud;
    }

    private static string Describir(IBufferPedidos<SolicitudVenta> buffer)
    {
        StringBuilder texto = new StringBuilder("[");
        bool primero = true;
        foreach (SolicitudVenta s in buffer)
        {
            if (!primero)
            {
                texto.Append(", ");
            }
            texto.Append("S").Append(s.RenglonEn(0).Sku.Substring(4).TrimStart('0'));
            primero = false;
        }
        return texto.Append("] frente → final").ToString();
    }
}
