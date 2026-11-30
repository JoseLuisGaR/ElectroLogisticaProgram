// Ruta: src/Electro.Core/Rendimiento/BenchmarkBusquedaAbb.cs · Responsable: A
using System;
using System.Diagnostics;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Benchmark de búsqueda (Fase 4, A): ABB con construcción balanceada, ABB construido por
/// inserción en orden aleatorio y búsqueda secuencial en un arreglo desordenado, para cada
/// tamaño de la configuración. Registra también la altura real frente a ⌈log₂(n+1)⌉ y las
/// comparaciones promedio por búsqueda.
/// </summary>
/// <remarks>
/// Cada corrida hace <c>busquedasPorCorrida</c> búsquedas: la mitad de claves existentes y la mitad
/// de claves inexistentes (el peor caso de la búsqueda secuencial). Se reporta el tiempo total de
/// la corrida en milisegundos (promedio y desviación de las corridas medidas).
/// </remarks>
public sealed class BenchmarkBusquedaAbb
{
    public const string AbbBalanceado = "ABB (construcción balanceada)";
    public const string AbbAleatorio = "ABB (inserción en orden aleatorio)";
    public const string Secuencial = "Búsqueda secuencial (arreglo)";

    private readonly ConfiguracionBenchmark _configuracion;

    public BenchmarkBusquedaAbb(ConfiguracionBenchmark configuracion)
    {
        _configuracion = Validar.NoNulo(configuracion, "configuracion");
    }

    public ArregloDinamico<MedicionBusquedaAbb> Ejecutar(int busquedasPorCorrida = 10_000)
    {
        Validar.Positivo(busquedasPorCorrida, "busquedasPorCorrida");
        ArregloDinamico<MedicionBusquedaAbb> mediciones = new ArregloDinamico<MedicionBusquedaAbb>();
        foreach (int n in _configuracion.Tamanos)
        {
            long[] ordenadas = GeneradorDatos.GenerarClavesOrdenadas(n, _configuracion.Semilla);
            long[] desordenadas = GeneradorDatos.GenerarClavesUnicas(n, _configuracion.Semilla);
            long[] consultas = GenerarConsultas(ordenadas, busquedasPorCorrida, _configuracion.Semilla + n);

            ArbolBinarioBusqueda<long, long> balanceado = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());
            ParClaveValor<long, long>[] pares = new ParClaveValor<long, long>[n];
            for (int i = 0; i < n; i++)
            {
                pares[i] = new ParClaveValor<long, long>(ordenadas[i], i);
            }
            balanceado.ConstruirBalanceado(pares, n);

            ArbolBinarioBusqueda<long, long> aleatorio = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());
            for (int i = 0; i < n; i++)
            {
                aleatorio.Insertar(desordenadas[i], i);
            }

            int teorica = ArbolBinarioBusqueda<long, long>.AlturaTeoricaMinima(n);
            mediciones.Agregar(MedirArbol(AbbBalanceado, balanceado, consultas, n, teorica));
            mediciones.Agregar(MedirArbol(AbbAleatorio, aleatorio, consultas, n, teorica));
            mediciones.Agregar(MedirSecuencial(desordenadas, consultas, n, teorica));
        }
        return mediciones;
    }

    private MedicionBusquedaAbb MedirArbol(string nombre, ArbolBinarioBusqueda<long, long> arbol, long[] consultas, int n, int teorica)
    {
        long comparaciones = 0;
        double[] tiempos = Medir(() =>
        {
            comparaciones = 0;
            for (int i = 0; i < consultas.Length; i++)
            {
                arbol.Contiene(consultas[i]);
                comparaciones += arbol.ComparacionesUltimaBusqueda;
            }
        });
        return new MedicionBusquedaAbb(nombre, "Mitad existentes / mitad inexistentes", n, _configuracion.CorridasMedidas,
            Estadistica.Promedio(tiempos, tiempos.Length), Estadistica.DesviacionEstandar(tiempos, tiempos.Length),
            arbol.Altura(), teorica, (double)comparaciones / consultas.Length);
    }

    private MedicionBusquedaAbb MedirSecuencial(long[] arreglo, long[] consultas, int n, int teorica)
    {
        long comparaciones = 0;
        double[] tiempos = Medir(() =>
        {
            comparaciones = 0;
            for (int i = 0; i < consultas.Length; i++)
            {
                long buscada = consultas[i];
                int j = 0;
                while (j < arreglo.Length)
                {
                    comparaciones++;
                    if (arreglo[j] == buscada)
                    {
                        break;
                    }
                    j++;
                }
            }
        });
        return new MedicionBusquedaAbb(Secuencial, "Mitad existentes / mitad inexistentes", n, _configuracion.CorridasMedidas,
            Estadistica.Promedio(tiempos, tiempos.Length), Estadistica.DesviacionEstandar(tiempos, tiempos.Length),
            0, teorica, (double)comparaciones / consultas.Length);
    }

    /// <summary>Calentamiento + corridas medidas con Stopwatch; devuelve los milisegundos de cada corrida medida.</summary>
    private double[] Medir(Action trabajo)
    {
        for (int i = 0; i < _configuracion.CorridasCalentamiento; i++)
        {
            trabajo();
        }
        double[] tiempos = new double[_configuracion.CorridasMedidas];
        for (int i = 0; i < tiempos.Length; i++)
        {
            Stopwatch reloj = Stopwatch.StartNew();
            trabajo();
            reloj.Stop();
            tiempos[i] = reloj.Elapsed.TotalMilliseconds;
        }
        return tiempos;
    }

    /// <summary>Mitad claves existentes al azar y mitad inexistentes (menores que la mínima o en huecos).</summary>
    private static long[] GenerarConsultas(long[] ordenadas, int cantidad, int semilla)
    {
        Random azar = new Random(semilla);
        long[] consultas = new long[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            consultas[i] = i % 2 == 0 ? ordenadas[azar.Next(0, ordenadas.Length)] : -1 - azar.Next(0, 1_000_000);
        }
        return consultas;
    }
}
