// Ruta: src/Electro.Core/Rendimiento/BancoBenchmarks.cs · Responsable: A
using System;
using System.Diagnostics;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Ordenamiento;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Banco de pruebas de ordenamiento (Fase 6, A): QuickSort de 3 vías (B), MergeSort (C) e
/// InsertionSort de referencia (solo n ≤ 10,000), con datos aleatorios y ya ordenados de
/// 10,000, 50,000 y 100,000 pedidos.
/// </summary>
/// <remarks>
/// Protocolo: misma semilla para todos los algoritmos; antes de cada corrida se copia el arreglo
/// base (la copia no se cronometra); 1 corrida de calentamiento (JIT) y N corridas medidas con
/// Stopwatch; se reportan promedio y desviación estándar muestral. Tras la primera corrida
/// medida se verifica que el resultado esté ordenado.
/// </remarks>
public sealed class BancoBenchmarks
{
    private readonly ConfiguracionBenchmark _configuracion;

    public BancoBenchmarks(ConfiguracionBenchmark configuracion)
    {
        _configuracion = Validar.NoNulo(configuracion, "configuracion");
    }

    public ArregloDinamico<MedicionBenchmark> EjecutarOrdenamientos(CriterioOrden criterio)
    {
        IComparador<ResumenPedido> comparador = FabricaComparadores.Crear(criterio);
        IOrdenador<ResumenPedido>[] ordenadores =
        {
            new QuickSort3Vias<ResumenPedido>(),
            new MergeSort<ResumenPedido>(),
            new InsertionSort<ResumenPedido>()
        };
        ArregloDinamico<MedicionBenchmark> mediciones = new ArregloDinamico<MedicionBenchmark>();
        foreach (int n in _configuracion.Tamanos)
        {
            ResumenPedido[] aleatorios = GeneradorDatos.GenerarResumenes(n, _configuracion.Semilla);
            ResumenPedido[] ordenados = Copiar(aleatorios);
            new MergeSort<ResumenPedido>().Ordenar(ordenados, n, comparador);

            foreach ((string escenario, ResumenPedido[] baseDatos) in new[] { ("Aleatorio", aleatorios), ("Ordenado", ordenados) })
            {
                foreach (IOrdenador<ResumenPedido> ordenador in ordenadores)
                {
                    if (ordenador is InsertionSort<ResumenPedido> && n > InsertionSort<ResumenPedido>.LimiteElementos)
                    {
                        continue;
                    }
                    double[] tiempos = Medir(ordenador, baseDatos, n, comparador);
                    mediciones.Agregar(new MedicionBenchmark(ordenador.Nombre, $"{escenario} · {criterio}", n, tiempos.Length,
                        Estadistica.Promedio(tiempos, tiempos.Length), Estadistica.DesviacionEstandar(tiempos, tiempos.Length)));
                }
            }
        }
        return mediciones;
    }

    private double[] Medir(IOrdenador<ResumenPedido> ordenador, ResumenPedido[] baseDatos, int n, IComparador<ResumenPedido> comparador)
    {
        ResumenPedido[] trabajo = new ResumenPedido[n];
        for (int i = 0; i < _configuracion.CorridasCalentamiento; i++)
        {
            CopiarEn(baseDatos, trabajo);
            ordenador.Ordenar(trabajo, n, comparador);
        }
        double[] tiempos = new double[_configuracion.CorridasMedidas];
        for (int corrida = 0; corrida < tiempos.Length; corrida++)
        {
            CopiarEn(baseDatos, trabajo);
            Stopwatch reloj = Stopwatch.StartNew();
            ordenador.Ordenar(trabajo, n, comparador);
            reloj.Stop();
            tiempos[corrida] = reloj.Elapsed.TotalMilliseconds;
            if (corrida == 0)
            {
                VerificarOrden(trabajo, n, comparador, ordenador.Nombre);
            }
        }
        return tiempos;
    }

    private static void VerificarOrden(ResumenPedido[] datos, int n, IComparador<ResumenPedido> comparador, string nombre)
    {
        for (int i = 1; i < n; i++)
        {
            if (comparador.Comparar(datos[i - 1], datos[i]) > 0)
            {
                throw new InvalidOperationException($"{nombre} no dejó el arreglo ordenado (posición {i}).");
            }
        }
    }

    private static ResumenPedido[] Copiar(ResumenPedido[] origen)
    {
        ResumenPedido[] copia = new ResumenPedido[origen.Length];
        CopiarEn(origen, copia);
        return copia;
    }

    private static void CopiarEn(ResumenPedido[] origen, ResumenPedido[] destino)
    {
        for (int i = 0; i < origen.Length; i++)
        {
            destino[i] = origen[i];
        }
    }
}
