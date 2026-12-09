// Ruta: src/Electro.App/Pestanas/PestanaOrdenamiento.cs · Responsable: A
using System;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Ordenamiento;
using Electro.Core.Rendimiento;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Ordenamiento: ejecuta QuickSort (3 vías), MergeSort, HeapSort, RadixSort LSD e InsertionSort sobre
/// pedidos generados con semilla fija y muestra tiempos, la tabla de complejidad y la gráfica
/// comparativa en escala logarítmica (ambos ejes).
/// </summary>
public sealed class PestanaOrdenamiento : UserControl, IPestanaModulo
{
    private static readonly int[] TamanosDisponibles = { 1_000, 5_000, 10_000, 50_000, 100_000 };

    private readonly ComboBox _criterio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox _escenario = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly NumericUpDown _corridas = new NumericUpDown { Minimum = 1, Maximum = 10, Value = 3, Width = 60, TextAlign = HorizontalAlignment.Right };
    private readonly CheckBox[] _tamanos = new CheckBox[TamanosDisponibles.Length];
    private readonly DataGridView _resultados = Tema.Rejilla();
    private readonly DataGridView _complejidad = Tema.Rejilla();
    private readonly GraficaLogaritmica _grafica = new GraficaLogaritmica { Dock = DockStyle.Fill };
    private readonly Button _ejecutar;
    private MedicionBenchmark[] _mediciones = Array.Empty<MedicionBenchmark>();

    public PestanaOrdenamiento()
    {
        foreach (CriterioOrden criterio in Enum.GetValues<CriterioOrden>())
        {
            _criterio.Items.Add(criterio);
        }
        _criterio.SelectedIndex = 0;
        _escenario.Items.AddRange(new object[] { "Aleatorio", "Ordenado" });
        _escenario.SelectedIndex = 0;
        _escenario.SelectedIndexChanged += (_, _) => Graficar();
        _ejecutar = Tema.Boton("&Ejecutar comparativa", EstiloBoton.Primario, Ejecutar,
            "Ordena los mismos pedidos con cada algoritmo (1 calentamiento + N corridas) y grafica en escala log-log.");

        FlowLayoutPanel tamanos = Tema.Fila(Tema.Etiqueta("Tamaños n", enLinea: true));
        for (int i = 0; i < TamanosDisponibles.Length; i++)
        {
            _tamanos[i] = new CheckBox
            {
                Text = TamanosDisponibles[i].ToString("N0", Tema.CulturaNumeros),
                Checked = TamanosDisponibles[i] <= 50_000,
                AutoSize = true,
                Margin = new Padding(0, 6, 10, 0)
            };
            tamanos.Controls.Add(_tamanos[i]);
        }

        Tarjeta parametros = new Tarjeta("Comparativa de ordenamientos", "InsertionSort solo se mide hasta n = 10,000 (O(n²)). RadixSort usa la clave numérica del criterio.")
            .Con(new Panel(), Tema.Fila(Tema.Etiqueta("Criterio", enLinea: true), _criterio, Tema.Etiqueta("Corridas", enLinea: true), _corridas,
                Tema.Etiqueta("Gráfica", enLinea: true), _escenario, _ejecutar), tamanos);
        Tarjeta resultados = new Tarjeta("Tiempos medidos", "Promedio y desviación estándar en milisegundos.").Con(_resultados);
        Tarjeta complejidad = new Tarjeta("Complejidad teórica", "Mejor, promedio y peor caso; espacio extra y estabilidad.").Con(_complejidad);
        Tarjeta grafica = new Tarjeta("Gráfica comparativa (log-log)", "Pendiente 1 ≈ O(n), ≈1.1 ≈ O(n log n), 2 ≈ O(n²).").Con(_grafica);
        grafica.Margin = new Padding(0);
        complejidad.Margin = new Padding(0, 0, Tema.EspacioM, 0);

        TableLayoutPanel tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        parametros.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        tabla.Controls.Add(parametros, 0, 0);
        tabla.SetColumnSpan(parametros, 2);
        tabla.Controls.Add(resultados, 0, 1);
        tabla.Controls.Add(complejidad, 0, 2);
        tabla.Controls.Add(grafica, 1, 1);
        tabla.SetRowSpan(grafica, 2);
        Controls.Add(tabla);
    }

    public string Titulo => "Ordenamiento";

    public int Orden => 50;

    public void Inicializar(SistemaElectro sistema)
    {
        DataTable fichas = new DataTable();
        fichas.Columns.Add("Algoritmo", typeof(string));
        fichas.Columns.Add("Mejor", typeof(string));
        fichas.Columns.Add("Promedio", typeof(string));
        fichas.Columns.Add("Peor", typeof(string));
        fichas.Columns.Add("Espacio", typeof(string));
        fichas.Columns.Add("Estable", typeof(string));
        fichas.Columns.Add("Uso en el programa", typeof(string));
        foreach (FichaComplejidad f in ComplejidadOrdenamiento.Fichas())
        {
            fichas.Rows.Add(f.Algoritmo, f.Mejor, f.Promedio, f.Peor, f.Espacio, f.Estable ? "Sí" : "No", f.UsoEnElPrograma);
        }
        _complejidad.DataSource = fichas;
    }

    public void Refrescar()
    {
    }

    private async void Ejecutar()
    {
        int seleccionados = 0;
        foreach (CheckBox c in _tamanos)
        {
            seleccionados += c.Checked ? 1 : 0;
        }
        if (seleccionados == 0)
        {
            Avisos.Error("Seleccione al menos un tamaño n.");
            return;
        }
        int[] tamanos = new int[seleccionados];
        for (int i = 0, k = 0; i < _tamanos.Length; i++)
        {
            if (_tamanos[i].Checked)
            {
                tamanos[k++] = TamanosDisponibles[i];
            }
        }
        CriterioOrden criterio = (CriterioOrden)_criterio.SelectedItem!;
        ConfiguracionBenchmark configuracion = new ConfiguracionBenchmark
        {
            Tamanos = tamanos,
            CorridasCalentamiento = 1,
            CorridasMedidas = (int)_corridas.Value
        };
        _ejecutar.Enabled = false;
        Cursor = Cursors.WaitCursor;
        Avisos.Info("Ejecutando la comparativa de ordenamientos…");
        try
        {
            ArregloDinamico<MedicionBenchmark> mediciones = await Task.Run(() => new BancoBenchmarks(configuracion).EjecutarOrdenamientos(criterio));
            _mediciones = mediciones.ACopia();
            DataTable tabla = new DataTable();
            tabla.Columns.Add("Algoritmo", typeof(string));
            tabla.Columns.Add("Escenario", typeof(string));
            tabla.Columns.Add("n", typeof(int));
            tabla.Columns.Add("Promedio (ms)", typeof(double));
            tabla.Columns.Add("Desv. (ms)", typeof(double));
            foreach (MedicionBenchmark m in _mediciones)
            {
                tabla.Rows.Add(m.Algoritmo, m.Escenario, m.N, m.PromedioMs, m.DesviacionMs);
            }
            _resultados.DataSource = tabla;
            Graficar();
            Avisos.Exito($"Comparativa terminada: {_mediciones.Length} mediciones.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or Electro.Core.Comun.ElectroException)
        {
            Avisos.Error(ex.Message);
        }
        finally
        {
            _ejecutar.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    /// <summary>Una serie por algoritmo con los puntos (n, ms) del escenario elegido.</summary>
    private void Graficar()
    {
        string escenario = (string)_escenario.SelectedItem!;
        string[] nombres = new string[8];
        int cantidad = 0;
        foreach (MedicionBenchmark m in _mediciones)
        {
            if (m.Escenario.StartsWith(escenario, StringComparison.Ordinal) && Array.IndexOf(nombres, m.Algoritmo, 0, cantidad) < 0)
            {
                nombres[cantidad++] = m.Algoritmo;
            }
        }
        string[] series = new string[cantidad];
        double[][] x = new double[cantidad][];
        double[][] y = new double[cantidad][];
        for (int s = 0; s < cantidad; s++)
        {
            series[s] = nombres[s];
            int puntos = 0;
            foreach (MedicionBenchmark m in _mediciones)
            {
                puntos += m.Algoritmo == nombres[s] && m.Escenario.StartsWith(escenario, StringComparison.Ordinal) ? 1 : 0;
            }
            x[s] = new double[puntos];
            y[s] = new double[puntos];
            int k = 0;
            foreach (MedicionBenchmark m in _mediciones)
            {
                if (m.Algoritmo == nombres[s] && m.Escenario.StartsWith(escenario, StringComparison.Ordinal))
                {
                    x[s][k] = m.N;
                    y[s][k++] = Math.Max(m.PromedioMs, 1e-4);
                }
            }
        }
        _grafica.EstablecerSeries(series, x, y);
    }
}
