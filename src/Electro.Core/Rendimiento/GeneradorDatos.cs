// Ruta: src/Electro.Core/Rendimiento/GeneradorDatos.cs · Responsable: A
using System;
using Electro.Core.Comun;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Datos sintéticos reproducibles (misma semilla → mismos datos) para los benchmarks y los
/// escenarios de la consola. Usa System.Random con semilla fija.
/// </summary>
public static class GeneradorDatos
{
    private static readonly DateTime FechaBase = new DateTime(2026, 11, 1, 8, 0, 0);

    /// <summary>
    /// Resúmenes de pedido con urgencia 1–5 (pocos valores distintos, muy repetidos: el caso que
    /// justifica la partición en 3 vías), precio, peso y código postal aleatorios.
    /// </summary>
    public static ResumenPedido[] GenerarResumenes(int n, int semilla)
    {
        Validar.NoNegativo(n, "n");
        Random azar = new Random(semilla);
        ResumenPedido[] resumenes = new ResumenPedido[n];
        for (int i = 0; i < n; i++)
        {
            decimal total = azar.Next(50_000, 4_000_000) / 100m;
            double peso = Math.Round(1 + azar.NextDouble() * 119, 2);
            double volumen = Math.Round(0.01 + azar.NextDouble() * 1.39, 3);
            string cp = (25700 + azar.Next(0, 100)).ToString("00000", System.Globalization.CultureInfo.InvariantCulture);
            int urgencia = azar.Next(1, 6);
            TipoEntrega tipo = (TipoEntrega)azar.Next(0, 3);
            resumenes[i] = new ResumenPedido(i + 1, "PED-" + (i + 1).ToString("000000", System.Globalization.CultureInfo.InvariantCulture),
                total, peso, volumen, cp, urgencia, tipo, FechaBase.AddSeconds(i), 6 + azar.Next(0, 9));
        }
        return resumenes;
    }

    /// <summary>n claves distintas en orden aleatorio (permutación de Fisher-Yates).</summary>
    public static long[] GenerarClavesUnicas(int n, int semilla)
    {
        long[] claves = GenerarClavesOrdenadas(n, semilla);
        Random azar = new Random(semilla ^ 0x5F3759DF);
        for (int i = n - 1; i > 0; i--)
        {
            int j = azar.Next(0, i + 1);
            (claves[i], claves[j]) = (claves[j], claves[i]);
        }
        return claves;
    }

    /// <summary>n claves distintas ya en orden ascendente (como las devuelve un índice de SQLite).</summary>
    public static long[] GenerarClavesOrdenadas(int n, int semilla)
    {
        Validar.NoNegativo(n, "n");
        Random azar = new Random(semilla);
        long[] claves = new long[n];
        long actual = 1_000;
        for (int i = 0; i < n; i++)
        {
            actual += 1 + azar.Next(0, 5);   // huecos aleatorios: se pueden buscar claves inexistentes
            claves[i] = actual;
        }
        return claves;
    }

    public static Paquete[] GenerarPaquetes(int n, int semilla)
    {
        Validar.NoNegativo(n, "n");
        Random azar = new Random(semilla);
        Paquete[] paquetes = new Paquete[n];
        for (int i = 0; i < n; i++)
        {
            paquetes[i] = new Paquete(i + 1, "EL261101" + (i + 1).ToString("000000", System.Globalization.CultureInfo.InvariantCulture), i + 1,
                Math.Round(1 + azar.NextDouble() * 119, 2), Math.Round(0.01 + azar.NextDouble() * 1.39, 3), 6 + azar.Next(0, 9),
                EstadoEnvio.Preparacion, azar.Next(1, 6));
        }
        return paquetes;
    }

    /// <summary>Solicitudes de venta de 1 a 3 renglones con clientes y SKU tomados de los arreglos dados.</summary>
    public static SolicitudVenta[] GenerarSolicitudes(int n, int semilla, long[] idsClientes, string[] skus, long idAlmacen)
    {
        Validar.NoNegativo(n, "n");
        Validar.NoNulo(idsClientes, "idsClientes");
        Validar.NoNulo(skus, "skus");
        if (idsClientes.Length == 0 || skus.Length == 0)
        {
            throw new DatosInvalidosException("datos", "se necesitan clientes y SKU para generar solicitudes.");
        }
        Random azar = new Random(semilla);
        SolicitudVenta[] solicitudes = new SolicitudVenta[n];
        for (int i = 0; i < n; i++)
        {
            SolicitudVenta s = new SolicitudVenta(idsClientes[azar.Next(0, idsClientes.Length)], idAlmacen, azar.Next(1, 6), (TipoEntrega)azar.Next(0, 3));
            int renglones = azar.Next(1, 4);
            for (int r = 0; r < renglones; r++)
            {
                s.AgregarRenglon(skus[azar.Next(0, skus.Length)], 1);
            }
            solicitudes[i] = s;
        }
        return solicitudes;
    }
}
