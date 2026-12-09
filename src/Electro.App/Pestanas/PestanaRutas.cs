// Ruta: src/Electro.App/Pestanas/PestanaRutas.cs · Responsable: A
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Rutas: camino mínimo con traza de Dijkstra, planificación de la ruta de un vehículo con su hoja
/// de ruta y ruteo dinámico (cerrar o abrir un tramo, cambiar su costo, conectar dos nodos con un
/// tramo nuevo y editar la red completa como matriz de adyacencia).
/// </summary>
public sealed class PestanaRutas : UserControl, IPestanaModulo
{
    private readonly DataGridView _tramos = Tema.Rejilla();
    private readonly DataGridView _traza = Tema.Rejilla();
    private readonly ComboBox _origen = Combo(220);
    private readonly ComboBox _destino = Combo(220);
    private readonly ComboBox _vehiculo = Combo(230);
    private readonly NumericUpDown _costo = new NumericUpDown { Minimum = 1, Maximum = 1000, DecimalPlaces = 1, Width = 80, Value = 10, TextAlign = HorizontalAlignment.Right };
    private readonly NumericUpDown _km = new NumericUpDown { Minimum = 0.1m, Maximum = 500, DecimalPlaces = 2, Width = 80, Value = 5, TextAlign = HorizontalAlignment.Right };
    private readonly TextBox _salida = Tema.Salida();
    private readonly Button _cerrar;
    private readonly Button _abrir;
    private SistemaElectro? _sistema;

    public PestanaRutas()
    {
        Button calcular = Tema.Boton("&Calcular camino", EstiloBoton.Primario, Calcular,
            "Dijkstra desde el origen con traza paso a paso; muestra el camino mínimo al destino.");
        Button planificar = Tema.Boton("&Planificar ruta", EstiloBoton.Secundario, Planificar,
            "Ordena las paradas pendientes del vehículo con el vecino más cercano y guarda la hoja de ruta.");
        _cerrar = Tema.Boton("C&errar tramo", EstiloBoton.Peligro, () => CambiarTramo(t => _sistema!.Rutas.CerrarTramo(t)),
            "Cierra el tramo seleccionado y recalcula solo las rutas que lo usaban.");
        _abrir = Tema.Boton("&Abrir tramo", EstiloBoton.Secundario, () => CambiarTramo(t => _sistema!.Rutas.AbrirTramo(t)),
            "Reabre el tramo seleccionado y recalcula las rutas que mejoran con él.");
        Button costo = Tema.Boton("Cambiar c&osto", EstiloBoton.Secundario, () => CambiarTramo(t => _sistema!.Rutas.CambiarCostoTramo(t, (double)_costo.Value)));
        Button conectar = Tema.Boton("Co&nectar tramo", EstiloBoton.Primario, Conectar,
            "Crea un tramo nuevo Origen → Destino (los de «Consultas») con los km y el costo indicados y recalcula las rutas que mejoran.");
        Button matriz = Tema.Boton("&Matriz de adyacencia…", EstiloBoton.Secundario, AbrirMatriz,
            "Muestra la red como matriz V × V y permite editar cada celda: costo = conectar/cambiar, vacío = cerrar.");
        _tramos.CellFormatting += ResaltarCerrados;
        _tramos.SelectionChanged += (_, _) => ActualizarBotonesTramo();

        Tarjeta consultas = new Tarjeta("Consultas");
        consultas.Con(new Panel(), Tema.Fila(Tema.Etiqueta("Origen", enLinea: true), _origen, Tema.Etiqueta("Destino", enLinea: true), _destino, calcular,
            Tema.Separador(), Tema.Etiqueta("Vehículo", enLinea: true), _vehiculo, planificar));

        Tarjeta tramos = new Tarjeta("Tramos de la red", "Seleccione un tramo para cerrarlo, abrirlo o cambiar su costo.")
            .Con(_tramos, Tema.Fila(_cerrar, _abrir, matriz), Tema.Fila(Tema.Etiqueta("Costo (min)", enLinea: true), _costo, costo),
                Tema.Fila(Tema.Etiqueta("Km", enLinea: true), _km, conectar));
        Tarjeta traza = new Tarjeta("Traza de Dijkstra", "Cada fila es un nodo extraído del montículo y las distancias que mejoró.").Con(_traza);
        traza.Margin = new Padding(0);
        Tarjeta salida = new Tarjeta("Resultado", "Camino mínimo, hoja de ruta o rutas recalculadas.").Con(_salida);
        salida.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        tramos.Margin = new Padding(0, 0, Tema.EspacioM, 0);

        // Tramos a lo alto (es la lista más larga); resultado y traza comparten la columna derecha.
        TableLayoutPanel tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        consultas.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        tabla.Controls.Add(consultas, 0, 0);
        tabla.SetColumnSpan(consultas, 2);
        tabla.Controls.Add(tramos, 0, 1);
        tabla.SetRowSpan(tramos, 2);
        tabla.Controls.Add(salida, 1, 1);
        tabla.Controls.Add(traza, 1, 2);
        Controls.Add(tabla);
        _salida.Text = "Elija un origen y un destino y pulse «Calcular camino», o planifique la ruta de un vehículo.";
    }

    public string Titulo => "Rutas";

    public int Orden => 40;

    public void Inicializar(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        _origen.Items.Clear();
        _destino.Items.Clear();
        foreach (NodoDistribucion nodo in sistema.Rutas.Nodos())
        {
            _origen.Items.Add(nodo);
            _destino.Items.Add(nodo);
        }
        if (_origen.Items.Count > 0)
        {
            _origen.SelectedIndex = 0;
            _destino.SelectedIndex = _destino.Items.Count - 1;
        }
        Refrescar();
    }

    public void Refrescar()
    {
        if (_sistema == null)
        {
            return;
        }
        int filaActual = _tramos.CurrentRow?.Index ?? -1;
        DataTable tramos = new DataTable();
        tramos.Columns.Add("Id", typeof(long));
        tramos.Columns.Add("Origen", typeof(string));
        tramos.Columns.Add("Destino", typeof(string));
        tramos.Columns.Add("Km", typeof(double));
        tramos.Columns.Add("Costo (min)", typeof(double));
        tramos.Columns.Add("Estado", typeof(string));
        foreach (AristaVial a in _sistema.Rutas.Tramos())
        {
            tramos.Rows.Add(a.IdTramo, a.Origen.Codigo, a.Destino.Codigo, a.DistanciaKm, a.Costo, a.Habilitada ? "Abierto" : "Cerrado");
        }
        _tramos.DataSource = tramos;
        if (filaActual >= 0 && filaActual < _tramos.Rows.Count)
        {
            _tramos.CurrentCell = _tramos.Rows[filaActual].Cells[0];
        }

        object? seleccionado = _vehiculo.SelectedItem;
        _vehiculo.Items.Clear();
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            _vehiculo.Items.Add(v);
        }
        if (_vehiculo.Items.Count > 0)
        {
            int indice = seleccionado == null ? -1 : _vehiculo.Items.IndexOf(seleccionado);
            _vehiculo.SelectedIndex = indice >= 0 ? indice : 0;
        }
        ActualizarBotonesTramo();
    }

    /// <summary>Tramos cerrados en rojo y negrita; la palabra «Cerrado» sigue siendo la señal principal.</summary>
    private void ResaltarCerrados(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex >= 0 && e.CellStyle != null && _tramos.Rows[e.RowIndex].Cells["Estado"].Value as string == "Cerrado")
        {
            e.CellStyle.ForeColor = Tema.Peligro;
            if (_tramos.Columns[e.ColumnIndex].Name == "Estado")
            {
                e.CellStyle.Font = Tema.CuerpoFuerte;
            }
        }
    }

    /// <summary>Solo se ofrece la acción que tiene sentido: no se cierra un tramo cerrado ni se abre uno abierto.</summary>
    private void ActualizarBotonesTramo()
    {
        string? estado = _tramos.CurrentRow?.Cells["Estado"].Value as string;
        _cerrar.Enabled = estado == "Abierto";
        _abrir.Enabled = estado == "Cerrado";
    }

    private void Calcular()
    {
        if (_origen.SelectedItem is not NodoDistribucion origen || _destino.SelectedItem is not NodoDistribucion destino)
        {
            Avisos.Error("Seleccione el origen y el destino.");
            return;
        }
        Ejecutar(() =>
        {
            ResultadoDijkstra r = _sistema!.Rutas.CalcularDesde(origen.Id, registrarTraza: true);
            DataTable traza = new DataTable();
            traza.Columns.Add("Iteración", typeof(int));
            traza.Columns.Add("Extraído", typeof(string));
            traza.Columns.Add("Distancia", typeof(string));
            traza.Columns.Add("Estado", typeof(string));
            traza.Columns.Add("Relajaciones", typeof(string));
            foreach (PasoTrazaDijkstra paso in r.Traza!)
            {
                traza.Rows.Add(paso.Iteracion, paso.CodigoNodo, paso.DistanciaExtraida.ToString("F2", CultureInfo.InvariantCulture),
                    paso.Obsoleta ? "obsoleta" : "definitivo", paso.Relajaciones);
            }
            _traza.DataSource = traza;

            var camino = r.CaminoA(destino.Indice);
            StringBuilder texto = new StringBuilder();
            texto.AppendLine($"CAMINO MÍNIMO  {origen.Codigo} → {destino.Codigo}");
            texto.AppendLine(new string('─', 48));
            if (!camino.Alcanzable)
            {
                texto.AppendLine("INALCANZABLE: " + camino.Motivo);
                Avisos.Error($"{destino.Codigo} es inalcanzable desde {origen.Codigo}.");
            }
            else
            {
                StringBuilder recorrido = new StringBuilder();
                foreach (int indice in camino.Nodos)
                {
                    recorrido.Append(recorrido.Length == 0 ? "" : " → ").Append(_sistema.Memoria.Grafo.NodoEn(indice).Codigo);
                }
                texto.AppendLine(recorrido.ToString());
                texto.AppendLine();
                texto.AppendLine(string.Format(CultureInfo.InvariantCulture, "Costo:      {0:0.##} min", camino.CostoTotal));
                texto.AppendLine(string.Format(CultureInfo.InvariantCulture, "Distancia:  {0:0.##} km", r.DistanciaKmA(destino.Indice, _sistema.Memoria.Grafo)));
                texto.AppendLine($"Nodos:      {camino.Longitud} (profundidad de recursión {camino.ProfundidadRecursion})");
                Avisos.Exito(string.Format(CultureInfo.InvariantCulture, "Camino {0} → {1}: {2:0.##} min.", origen.Codigo, destino.Codigo, camino.CostoTotal));
            }
            texto.AppendLine();
            texto.AppendLine($"Iteraciones válidas: {r.Iteraciones} · entradas obsoletas descartadas: {r.EntradasObsoletas}");
            _salida.Text = texto.ToString();
        });
    }

    private void Planificar()
    {
        if (_vehiculo.SelectedItem is not Vehiculo vehiculo)
        {
            Avisos.Error("Seleccione un vehículo.");
            return;
        }
        Ejecutar(() =>
        {
            RutaPlanificada ruta = _sistema!.Rutas.PlanificarRutaVehiculo(vehiculo.Id);
            _salida.Text = _sistema.Rutas.HojaDeRuta(ruta.IdRuta).ATexto().Replace("\n", "\r\n", StringComparison.Ordinal);
            Avisos.Exito(string.Format(CultureInfo.InvariantCulture, "Ruta de {0} planificada: {1:0.##} min.", vehiculo.Placa, ruta.CostoTotal));
        });
    }

    /// <summary>Conecta Origen → Destino (de la tarjeta Consultas) con un tramo nuevo.</summary>
    private void Conectar()
    {
        if (_origen.SelectedItem is not NodoDistribucion origen || _destino.SelectedItem is not NodoDistribucion destino)
        {
            Avisos.Error("Seleccione el origen y el destino en «Consultas».");
            return;
        }
        Ejecutar(() => MostrarRecalculo(_sistema!.Rutas.ConectarTramo(origen.Id, destino.Id, (double)_km.Value, (double)_costo.Value)));
    }

    /// <summary>
    /// Editor de la matriz de adyacencia: filas = origen, columnas = destino, celda = costo en minutos.
    /// Vacía = sin tramo; en rojo = tramo cerrado; la diagonal no se edita. Cada edición se aplica en
    /// SQLite y en el grafo, y recalcula las rutas afectadas.
    /// </summary>
    private void AbrirMatriz()
    {
        if (_sistema == null)
        {
            return;
        }
        DataGridView rejilla = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersWidth = 96,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            BackgroundColor = Tema.Superficie,
            BorderStyle = BorderStyle.None,
            Font = Tema.Cuerpo
        };
        Label estado = new Label { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(8), Font = Tema.Cuerpo };
        bool cargando = false;
        MatrizAdyacencia matriz = _sistema.Rutas.Matriz();

        void Cargar()
        {
            cargando = true;
            matriz = _sistema!.Rutas.Matriz();
            rejilla.Columns.Clear();
            for (int j = 0; j < matriz.Tamano; j++)
            {
                int c = rejilla.Columns.Add("c" + j.ToString(CultureInfo.InvariantCulture), matriz.Codigo(j));
                rejilla.Columns[c].Width = 72;
                rejilla.Columns[c].SortMode = DataGridViewColumnSortMode.NotSortable;
                rejilla.Columns[c].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                rejilla.Columns[c].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            for (int i = 0; i < matriz.Tamano; i++)
            {
                int f = rejilla.Rows.Add();
                rejilla.Rows[f].HeaderCell.Value = matriz.Codigo(i);
                for (int j = 0; j < matriz.Tamano; j++)
                {
                    DataGridViewCell celda = rejilla.Rows[f].Cells[j];
                    if (i == j)
                    {
                        celda.Value = "—";
                        celda.ReadOnly = true;
                        celda.Style.BackColor = Color.FromArgb(234, 238, 243);
                    }
                    else if (matriz.ExisteTramo(i, j))
                    {
                        celda.Value = matriz.Costo(i, j).ToString("F1", CultureInfo.InvariantCulture);
                        celda.ToolTipText = $"T{matriz.IdTramo(i, j)} · {(matriz.EstaAbierto(i, j) ? "abierto" : "cerrado")}";
                        if (!matriz.EstaAbierto(i, j))
                        {
                            celda.Style.ForeColor = Tema.Peligro;
                            celda.Style.Font = Tema.CuerpoFuerte;
                        }
                    }
                    else
                    {
                        celda.Value = "";
                    }
                }
            }
            estado.Text = string.Format(CultureInfo.InvariantCulture,
                "{0} nodos · {1} tramos · densidad {2:P1}. Escriba un costo (min) para conectar o cambiar un tramo; borre la celda para cerrarlo. En rojo: cerrados.",
                matriz.Tamano, matriz.CantidadTramos, matriz.Densidad);
            cargando = false;
        }

        rejilla.CellEndEdit += (_, e) =>
        {
            if (cargando || e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex == e.ColumnIndex)
            {
                return;
            }
            string texto = Convert.ToString(rejilla.Rows[e.RowIndex].Cells[e.ColumnIndex].Value, CultureInfo.InvariantCulture)?.Trim() ?? "";
            double? costo = null;
            if (texto.Length > 0)
            {
                if (!double.TryParse(texto.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double valor) || valor < 0)
                {
                    Avisos.Error("Escriba un costo numérico en minutos, o deje la celda vacía para cerrar el tramo.");
                    rejilla.BeginInvoke(Cargar);
                    return;
                }
                costo = valor;
            }
            long idOrigen = matriz.IdNodo(e.RowIndex);
            long idDestino = matriz.IdNodo(e.ColumnIndex);
            try
            {
                ResultadoRecalculo[] cambios = _sistema!.Rutas.ModificarCeldaMatriz(idOrigen, idDestino, costo);
                foreach (ResultadoRecalculo cambio in cambios)
                {
                    MostrarRecalculo(cambio);
                }
                if (cambios.Length == 0)
                {
                    Avisos.Info($"Celda {matriz.Codigo(e.RowIndex)} → {matriz.Codigo(e.ColumnIndex)} sin cambios.");
                }
            }
            catch (ElectroException ex)
            {
                Avisos.Error(ex.Message);
            }
            rejilla.BeginInvoke(Cargar);
        };

        using Form ventana = new Form
        {
            Text = "Matriz de adyacencia de la red (costo en minutos · fila = origen, columna = destino)",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(1100, 720),
            MinimizeBox = false,
            ShowIcon = false,
            ShowInTaskbar = false,
            BackColor = Tema.Superficie
        };
        ventana.Controls.Add(rejilla);
        ventana.Controls.Add(estado);
        Cargar();
        ventana.ShowDialog(FindForm());
        Refrescar();
    }

    private void CambiarTramo(Func<long, ResultadoRecalculo> accion)
    {
        if (_tramos.CurrentRow == null)
        {
            Avisos.Error("Seleccione un tramo de la tabla.");
            return;
        }
        long idTramo = Convert.ToInt64(_tramos.CurrentRow.Cells["Id"].Value, CultureInfo.InvariantCulture);
        Ejecutar(() => MostrarRecalculo(accion(idTramo)));
    }

    private void MostrarRecalculo(ResultadoRecalculo r)
    {
        {
            StringBuilder texto = new StringBuilder();
            texto.AppendLine(string.Format(CultureInfo.InvariantCulture, "TRAMO {0}: {1} (costo {2:0.##} → {3:0.##})", r.IdTramo, r.Tipo, r.CostoAnterior, r.CostoNuevo));
            texto.AppendLine(new string('─', 48));
            texto.AppendLine($"Rutas evaluadas: {r.RutasEvaluadas} · afectadas y recalculadas: {r.CantidadAfectadas}");
            for (int i = 0; i < r.CantidadAfectadas; i++)
            {
                texto.AppendLine();
                texto.AppendLine(string.Format(CultureInfo.InvariantCulture, "Ruta {0} → {1}: {2:0.##} min → {3:0.##} min",
                    r.RutasAnteriores[i].IdRuta, r.RutasNuevas[i].IdRuta, r.RutasAnteriores[i].CostoTotal, r.RutasNuevas[i].CostoTotal));
                texto.AppendLine(_sistema!.Rutas.HojaDeRuta(r.RutasNuevas[i].IdRuta).ATexto());
            }
            _salida.Text = texto.ToString().Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);
            Refrescar();
            Avisos.Exito($"Tramo {r.IdTramo}: {r.Tipo}. Rutas recalculadas: {r.CantidadAfectadas} de {r.RutasEvaluadas}.");
        }
    }

    private void Ejecutar(Action accion)
    {
        if (_sistema == null)
        {
            return;
        }
        try
        {
            accion();
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private static ComboBox Combo(int ancho) => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = ancho };
}
