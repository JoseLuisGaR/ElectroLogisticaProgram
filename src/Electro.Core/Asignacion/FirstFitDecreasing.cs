// Ruta: src/Electro.Core/Asignacion/FirstFitDecreasing.cs · Responsable: A
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Monticulo;

namespace Electro.Core.Asignacion;

/// <summary>
/// Heurística First-Fit Decreasing para asignar paquetes a vehículos con dos capacidades
/// (volumen y peso). Es una variante del problema de empaquetado (Bin Packing), NP-difícil:
/// no se busca el óptimo.
/// </summary>
/// <remarks>
/// <para>Algoritmo: (1) ordenar los paquetes de mayor a menor volumen; (2) recorrer los vehículos
/// en el orden de la flota y colocar cada paquete en el primero donde quepan a la vez su volumen
/// y su peso; (3) si no cabe en ninguno, queda sin asignar.</para>
/// <para>El orden se obtiene extrayendo de un <see cref="MonticuloBinario{T}"/> (Fase 3, B):
/// O(n log n). La colocación cuesta O(n·m) con m vehículos. Total O(n log n + n·m) en tiempo y
/// O(n + m) en espacio.</para>
/// <para>No modifica la flota ni el arreglo de entrada: simula con arreglos de capacidad libre.
/// La carga real de cada vehículo se actualiza solo después del COMMIT (regla 2).</para>
/// </remarks>
public static class FirstFitDecreasing
{
    public static ResultadoAsignacion Asignar(Paquete[] paquetes, int cantidad, FlotaVehicular flota) =>
        Asignar(paquetes, cantidad, flota, null);

    /// <summary>
    /// Igual que <see cref="Asignar(Paquete[], int, FlotaVehicular)"/>, pero solo considera los
    /// vehículos con base en <paramref name="idAlmacenBase"/> (un vehículo solo carga en su almacén).
    /// </summary>
    public static ResultadoAsignacion Asignar(Paquete[] paquetes, int cantidad, FlotaVehicular flota, long? idAlmacenBase)
    {
        Validar.NoNulo(paquetes, "paquetes");
        Validar.NoNulo(flota, "flota");
        if (cantidad < 0 || cantidad > paquetes.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad));
        }

        Paquete[] ordenados = OrdenarPorVolumenDescendente(paquetes, cantidad);

        Vehiculo[] vehiculos = new Vehiculo[flota.Cantidad];
        double[] volumenLibre = new double[flota.Cantidad];
        double[] pesoLibre = new double[flota.Cantidad];
        bool[] usado = new bool[flota.Cantidad];
        int m = 0;
        foreach (Vehiculo vehiculo in flota)
        {
            if (idAlmacenBase.HasValue && vehiculo.IdAlmacenBase != idAlmacenBase.Value)
            {
                continue;
            }
            vehiculos[m] = vehiculo;
            volumenLibre[m] = vehiculo.VolumenLibreM3;
            pesoLibre[m] = vehiculo.PesoLibreKg;
            m++;
        }

        AsignacionPaquete[] asignaciones = new AsignacionPaquete[cantidad];
        Paquete[] noAsignados = new Paquete[cantidad];
        int asignados = 0;
        int sinLugar = 0;
        int vehiculosUsados = 0;

        for (int i = 0; i < ordenados.Length; i++)
        {
            Paquete paquete = ordenados[i];
            int elegido = -1;
            for (int j = 0; j < m; j++)
            {
                if (paquete.VolumenM3 <= volumenLibre[j] + Vehiculo.Tolerancia
                    && paquete.PesoKg <= pesoLibre[j] + Vehiculo.Tolerancia)
                {
                    elegido = j;
                    break;   // first fit: el primero que sirve
                }
            }
            if (elegido < 0)
            {
                noAsignados[sinLugar++] = paquete;
                continue;
            }
            volumenLibre[elegido] -= paquete.VolumenM3;
            pesoLibre[elegido] -= paquete.PesoKg;
            if (!usado[elegido])
            {
                usado[elegido] = true;
                vehiculosUsados++;
            }
            asignaciones[asignados++] = new AsignacionPaquete(paquete, vehiculos[elegido]);
        }

        return new ResultadoAsignacion(Recortar(asignaciones, asignados), Recortar(noAsignados, sinLugar), vehiculosUsados);
    }

    private static Paquete[] OrdenarPorVolumenDescendente(Paquete[] paquetes, int cantidad)
    {
        MonticuloBinario<ElementoPaquete> monticulo =
            new MonticuloBinario<ElementoPaquete>(new ComparadorElemento(), cantidad > 0 ? cantidad : 1);
        for (int i = 0; i < cantidad; i++)
        {
            monticulo.Insertar(new ElementoPaquete(Validar.NoNulo(paquetes[i], "paquete")));
        }
        Paquete[] ordenados = new Paquete[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            ordenados[i] = monticulo.Extraer().Paquete;
        }
        return ordenados;
    }

    private static T[] Recortar<T>(T[] origen, int cantidad)
    {
        T[] exacto = new T[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            exacto[i] = origen[i];
        }
        return exacto;
    }

    private sealed class ElementoPaquete : IPosicionMonticulo
    {
        public ElementoPaquete(Paquete paquete)
        {
            Paquete = paquete;
            PosicionMonticulo = -1;
        }

        public Paquete Paquete { get; }

        public int PosicionMonticulo { get; set; }
    }

    private sealed class ComparadorElemento : IComparador<ElementoPaquete>
    {
        private readonly ComparadorPaqueteVolumenDesc _base = new ComparadorPaqueteVolumenDesc();

        public int Comparar(ElementoPaquete x, ElementoPaquete y) => _base.Comparar(x.Paquete, y.Paquete);
    }
}
