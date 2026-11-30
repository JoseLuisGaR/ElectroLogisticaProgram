// Ruta: src/Electro.Core/Caminos/GeneradorHojaDeRuta.cs · Responsable: B
using System;
using System.Text;
using Electro.Core.Comun;
using Electro.Core.Grafos;

namespace Electro.Core.Caminos;

/// <summary>Convierte una ruta planificada en la hoja de ruta legible para el transportista.</summary>
public static class GeneradorHojaDeRuta
{
    public static HojaDeRuta Generar(GrafoLogistico grafo, RutaPlanificada ruta, string placaVehiculo, DateTime fecha,
        Func<long, string>? guiaDeEnvio = null)
    {
        Validar.NoNulo(grafo, "grafo");
        Validar.NoNulo(ruta, "ruta");
        TramoHojaDeRuta[] tramos = new TramoHojaDeRuta[ruta.CantidadParadas];
        int anterior = ruta.Origen;
        for (int i = 0; i < tramos.Length; i++)
        {
            ParadaPlanificada parada = ruta.Paradas[i];
            string guia = parada.IdEnvio.HasValue && guiaDeEnvio != null ? guiaDeEnvio(parada.IdEnvio.Value) : "";
            tramos[i] = new TramoHojaDeRuta(parada.Orden, Nombre(grafo, anterior), Nombre(grafo, parada.IndiceNodo),
                Recorrido(grafo, parada.Camino), parada.CostoDesdeAnterior, parada.DistanciaKmDesdeAnterior, parada.CostoAcumulado, guia);
            anterior = parada.IndiceNodo;
        }
        string[] inalcanzables = new string[ruta.CantidadInalcanzables];
        for (int i = 0; i < inalcanzables.Length; i++)
        {
            DestinoEntrega destino = ruta.Inalcanzables[i];
            string guia = destino.IdEnvio.HasValue && guiaDeEnvio != null ? " [guía " + guiaDeEnvio(destino.IdEnvio.Value) + "]" : "";
            inalcanzables[i] = Nombre(grafo, destino.IndiceNodo) + guia;
        }
        return new HojaDeRuta(Validar.TextoNoVacio(placaVehiculo, "placaVehiculo"), Nombre(grafo, ruta.Origen), fecha, tramos,
            inalcanzables, ruta.CostoTotal, ruta.DistanciaTotalKm);
    }

    private static string Nombre(GrafoLogistico grafo, int indice) => grafo.NodoEn(indice).ToString();

    private static string Recorrido(GrafoLogistico grafo, ResultadoCamino camino)
    {
        StringBuilder texto = new StringBuilder();
        for (int i = 0; i < camino.Longitud; i++)
        {
            texto.Append(i == 0 ? "" : " → ").Append(grafo.NodoEn(camino.Nodos[i]).Codigo);
        }
        return texto.ToString();
    }
}
