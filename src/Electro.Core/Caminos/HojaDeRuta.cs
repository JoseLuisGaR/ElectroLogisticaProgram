// Ruta: src/Electro.Core/Caminos/HojaDeRuta.cs · Responsable: B
using System;
using System.Globalization;
using System.Text;

namespace Electro.Core.Caminos;

/// <summary>Un tramo de la hoja de ruta: de una parada a la siguiente, con el recorrido completo.</summary>
public sealed class TramoHojaDeRuta
{
    internal TramoHojaDeRuta(int numero, string desde, string hasta, string recorrido, double costo, double distanciaKm,
        double costoAcumulado, string numeroGuia)
    {
        Numero = numero;
        Desde = desde;
        Hasta = hasta;
        Recorrido = recorrido;
        Costo = costo;
        DistanciaKm = distanciaKm;
        CostoAcumulado = costoAcumulado;
        NumeroGuia = numeroGuia;
    }

    public int Numero { get; }

    public string Desde { get; }

    public string Hasta { get; }

    /// <summary>Códigos de nodo unidos con «→».</summary>
    public string Recorrido { get; }

    public double Costo { get; }

    public double DistanciaKm { get; }

    public double CostoAcumulado { get; }

    public string NumeroGuia { get; }
}

/// <summary>Hoja de ruta del transportista.</summary>
public sealed class HojaDeRuta
{
    internal HojaDeRuta(string vehiculo, string origen, DateTime fecha, TramoHojaDeRuta[] tramos, string[] inalcanzables,
        double costoTotal, double distanciaTotalKm)
    {
        Vehiculo = vehiculo;
        Origen = origen;
        Fecha = fecha;
        Tramos = tramos;
        Inalcanzables = inalcanzables;
        CostoTotal = costoTotal;
        DistanciaTotalKm = distanciaTotalKm;
    }

    public string Vehiculo { get; }

    public string Origen { get; }

    public DateTime Fecha { get; }

    public TramoHojaDeRuta[] Tramos { get; }

    public int CantidadTramos => Tramos.Length;

    public string[] Inalcanzables { get; }

    public int CantidadInalcanzables => Inalcanzables.Length;

    public double CostoTotal { get; }

    public double DistanciaTotalKm { get; }

    public string ATexto()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder texto = new StringBuilder();
        texto.AppendLine($"HOJA DE RUTA · Vehículo {Vehiculo} · Salida: {Origen} · {Fecha.ToString("dd/MM/yyyy HH:mm", c)}");
        texto.AppendLine(new string('─', 72));
        foreach (TramoHojaDeRuta t in Tramos)
        {
            texto.AppendLine(string.Format(c, "{0,2}. {1} → {2}{3}", t.Numero, t.Desde, t.Hasta, t.NumeroGuia.Length > 0 ? "  [guía " + t.NumeroGuia + "]" : ""));
            texto.AppendLine(string.Format(c, "    Recorrido: {0}", t.Recorrido));
            texto.AppendLine(string.Format(c, "    {0:0.##} min · {1:0.##} km · acumulado {2:0.##} min", t.Costo, t.DistanciaKm, t.CostoAcumulado));
        }
        if (Inalcanzables.Length > 0)
        {
            texto.AppendLine("Destinos INALCANZABLES con los tramos habilitados:");
            foreach (string destino in Inalcanzables)
            {
                texto.AppendLine("    · " + destino);
            }
        }
        texto.AppendLine(new string('─', 72));
        texto.AppendLine(string.Format(c, "Total: {0:0.##} min · {1:0.##} km · {2} parada(s)", CostoTotal, DistanciaTotalKm, Tramos.Length));
        return texto.ToString();
    }
}
