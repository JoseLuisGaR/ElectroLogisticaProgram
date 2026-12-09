// Ruta: src/Electro.App/Pestanas/PestanaGrafo.cs · Responsable: A
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Grafos;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Grafo: la red de distribución dibujada como grafo ponderado no dirigido (cada calle A ⇄ B es una
/// arista con su distancia en km), las rutas con las que contamos (planificadas por vehículo o un
/// camino mínimo calculado aquí) resaltadas sobre el dibujo y el árbol de expansión mínima (Kruskal).
/// </summary>
public sealed class PestanaGrafo : UserControl, IPestanaModulo
{
    private const string PesoKm = "Distancia (km)";
    private const string PesoCosto = "Costo (min)";
    private const string ColumnaRuta = "Ruta";

    private readonly DibujoGrafo _dibujo = new DibujoGrafo { Dock = DockStyle.Fill };
    private readonly DataGridView _rutas = Tema.Rejilla();
    private readonly DataGridView _aristas = Tema.Rejilla();
    private readonly ComboBox _peso = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly ComboBox _origen = Combo();
    private readonly ComboBox _destino = Combo();
    private readonly CheckBox _arbol = new CheckBox { Text = "Árbol de expansión mínima (Kruskal)", AutoSize = true, Margin = new Padding(Tema.EspacioM, 6, 0, 0) };
    private readonly Label _resumen = new Label { AutoSize = true, Font = Tema.CuerpoFuerte, Margin = new Padding(0, 6, 0, 0) };
    private readonly Label _detalle = Tema.Nota("Seleccione una ruta o una arista para resaltarla en el grafo.");
    private SistemaElectro? _sistema;
    private GrafoNoDirigido? _red;
    private RutaPlanificada[] _planificadas = Array.Empty<RutaPlanificada>();
    private ResultadoCamino? _camino;
    private bool _cargando;

    public PestanaGrafo()
    {
        _peso.Items.Add(PesoKm);
        _peso.Items.Add(PesoCosto);
        _peso.SelectedIndex = 0;
        _peso.SelectedIndexChanged += (_, _) => Refrescar();
        _arbol.CheckedChanged += (_, _) => MostrarArbol();
        _rutas.SelectionChanged += (_, _) => ResaltarRutaSeleccionada();
        _aristas.SelectionChanged += (_, _) => ResaltarAristaSeleccionada();
        Ayudas.Asignar(_arbol, "Une todos los puntos con la menor cantidad de km sin formar ciclos (Kruskal con HeapSort y conjuntos disjuntos).");
        Button camino = Tema.Boton("Mostrar &camino", EstiloBoton.Primario, MostrarCamino,
            "Calcula con Dijkstra el camino mínimo (en minutos) entre los dos puntos y lo agrega a la lista de rutas.");

        Tarjeta grafo = new Tarjeta("Red como grafo ponderado no dirigido",
                "Nodos = almacenes, centros de acopio y domicilios. Arista {A, B} = calle entre dos puntos; el número es su peso.")
            .Con(_dibujo, Tema.Fila(Tema.Etiqueta("Peso", enLinea: true), _peso, _arbol), Tema.Fila(_resumen));
        grafo.Margin = new Padding(0, 0, Tema.EspacioM, 0);

        Tarjeta rutas = new Tarjeta("Rutas con las que contamos",
                "Rutas planificadas por vehículo (pestaña Rutas) y caminos mínimos calculados aquí.")
            .Con(_rutas, Tema.Fila(Tema.Etiqueta("De", enLinea: true), _origen, Tema.Etiqueta("a", enLinea: true), _destino, camino), Tema.Fila(_detalle));
        rutas.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        Tarjeta aristas = new Tarjeta("Aristas del grafo", "Cada fila junta los dos sentidos de una calle. «MST» = pertenece al árbol mínimo.").Con(_aristas);
        aristas.Margin = new Padding(0);

        TableLayoutPanel tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.Controls.Add(grafo, 0, 0);
        tabla.SetRowSpan(grafo, 2);
        tabla.Controls.Add(rutas, 1, 0);
        tabla.Controls.Add(aristas, 1, 1);
        Controls.Add(tabla);
    }

    public string Titulo => "Grafo";

    public int Orden => 45;

    public void Inicializar(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        Refrescar();
    }

    public void Refrescar()
    {
        if (_sistema == null)
        {
            return;
        }
        _cargando = true;
        try
        {
            _red = _sistema.Rutas.RedNoDirigida();
            LlenarCombos();
            DibujarRed();
            LlenarAristas();
            LlenarRutas();
        }
        finally
        {
            _cargando = false;
        }
        ResaltarRutaSeleccionada();
    }

    private void LlenarCombos()
    {
        if (_origen.Items.Count == _red!.CantidadNodos)
        {
            return;
        }
        _origen.Items.Clear();
        _destino.Items.Clear();
        for (int i = 0; i < _red.CantidadNodos; i++)
        {
            _origen.Items.Add(_red.Nodo(i));
            _destino.Items.Add(_red.Nodo(i));
        }
        if (_origen.Items.Count > 0)
        {
            _origen.SelectedIndex = 0;
            _destino.SelectedIndex = _destino.Items.Count - 1;
        }
    }

    private void DibujarRed()
    {
        GrafoNoDirigido red = _red!;
        int v = red.CantidadNodos, e = red.CantidadAristas;
        string[] codigos = new string[v], descripciones = new string[v];
        int[] grupos = new int[v];
        for (int i = 0; i < v; i++)
        {
            NodoDistribucion nodo = red.Nodo(i);
            codigos[i] = nodo.Codigo;
            grupos[i] = nodo.Tipo switch { TipoNodo.AlmacenCentral => 0, TipoNodo.CentroAcopio => 1, _ => 2 };
            descripciones[i] = $"{nodo.Codigo} · {nodo.Nombre}{Environment.NewLine}CP {nodo.CodigoPostal} · grado {red.Grado(i)} (aristas abiertas)";
        }
        int[] a = new int[e], b = new int[e], estados = new int[e];
        string[] pesos = new string[e];
        bool porKm = (string?)_peso.SelectedItem != PesoCosto;
        foreach (AristaNoDirigida arista in red.Aristas())
        {
            int k = arista.Posicion;
            a[k] = arista.A.Indice;
            b[k] = arista.B.Indice;
            estados[k] = !arista.Abierta ? DibujoGrafo.Cerrada : arista.ParcialmenteCerrada || !arista.DobleSentido ? DibujoGrafo.Parcial : DibujoGrafo.Abierta;
            pesos[k] = porKm ? arista.DistanciaKm.ToString("N1", Tema.CulturaNumeros)
                : arista.Abierta ? arista.CostoMinimo.ToString("N0", Tema.CulturaNumeros) : "—";
        }
        _dibujo.Establecer(codigos, descripciones, grupos, new[] { "Almacén central", "Centro de acopio", "Domicilio" }, a, b, pesos, estados);
        MostrarArbol();
    }

    private void MostrarArbol()
    {
        if (_red == null)
        {
            return;
        }
        ArbolExpansionMinima arbol = _red.ArbolMinimo();
        bool[] marcas = new bool[_red.CantidadAristas];
        foreach (AristaNoDirigida arista in arbol.Aristas)
        {
            marcas[arista.Posicion] = true;
        }
        _dibujo.MarcarArbol(marcas);
        _dibujo.MostrarArbol = _arbol.Checked;
        string arbolTexto = _arbol.Checked
            ? $" · Árbol mínimo: {arbol.Aristas.Length} aristas, {arbol.PesoTotalKm.ToString("N1", Tema.CulturaNumeros)} km"
              + (arbol.EsArbol ? "" : $" (bosque: {arbol.Componentes} componentes)")
            : "";
        _resumen.Text = $"V = {_red.CantidadNodos} · E = {_red.CantidadAristas} ({_red.AristasAbiertas} abiertas) · "
            + $"grado promedio {_red.GradoPromedio.ToString("N2", Tema.CulturaNumeros)} · densidad {_red.Densidad.ToString("P1", Tema.CulturaNumeros)} · "
            + $"{_red.PesoTotalKm.ToString("N1", Tema.CulturaNumeros)} km de red abierta{arbolTexto}";
    }

    private void LlenarAristas()
    {
        GrafoNoDirigido red = _red!;
        ArbolExpansionMinima arbol = red.ArbolMinimo();
        DataTable tabla = new DataTable();
        tabla.Columns.Add("#", typeof(int));
        tabla.Columns.Add("Arista", typeof(string));
        tabla.Columns.Add("Km", typeof(double));
        tabla.Columns.Add("Costo A→B", typeof(double));
        tabla.Columns.Add("Costo B→A", typeof(double));
        tabla.Columns.Add("Estado", typeof(string));
        tabla.Columns.Add("MST", typeof(string));
        foreach (AristaNoDirigida arista in red.Aristas())
        {
            string estado = !arista.Abierta ? "Cerrada" : !arista.DobleSentido ? "Un sentido" : arista.ParcialmenteCerrada ? "Un sentido cerrado" : "Abierta";
            tabla.Rows.Add(arista.Posicion + 1, $"{{{arista.A.Codigo}, {arista.B.Codigo}}}", arista.DistanciaKm,
                (object?)arista.CostoIda ?? DBNull.Value, (object?)arista.CostoVuelta ?? DBNull.Value, estado, arbol.Contiene(arista) ? "Sí" : "");
        }
        _aristas.DataSource = tabla;
        _aristas.ClearSelection();
    }

    private void LlenarRutas()
    {
        int vehiculos = 0;
        foreach (RutaPlanificada _ in _sistema!.Rutas.RutasActivas())
        {
            vehiculos++;
        }
        _planificadas = new RutaPlanificada[vehiculos];
        int n = 0;
        foreach (RutaPlanificada ruta in _sistema.Rutas.RutasActivas())
        {
            _planificadas[n++] = ruta;
        }

        DataTable tabla = new DataTable();
        tabla.Columns.Add(ColumnaRuta, typeof(string));
        tabla.Columns.Add("Recorrido", typeof(string));
        tabla.Columns.Add("Paradas", typeof(int));
        tabla.Columns.Add("Km", typeof(double));
        tabla.Columns.Add("Costo (min)", typeof(double));
        foreach (RutaPlanificada ruta in _planificadas)
        {
            int[] nodos = NodosDe(ruta, out int cantidad);
            tabla.Rows.Add($"Vehículo {Placa(ruta.IdVehiculo)}" + (ruta.IdRuta > 0 ? $" (ruta {ruta.IdRuta})" : ""),
                Recorrido(nodos, cantidad), ruta.CantidadParadas, ruta.DistanciaTotalKm, ruta.CostoTotal);
        }
        if (_camino != null && _camino.Alcanzable)
        {
            tabla.Rows.Add($"Camino mínimo {_red!.Nodo(_camino.Origen).Codigo} → {_red.Nodo(_camino.Destino).Codigo}",
                Recorrido(_camino.Nodos, _camino.Longitud), 0, KmDe(_camino.Nodos, _camino.Longitud), _camino.CostoTotal);
        }
        _rutas.DataSource = tabla;
        if (tabla.Rows.Count == 0)
        {
            _detalle.Text = "Aún no hay rutas planificadas: planifique la de un vehículo en «Rutas» o calcule un camino aquí.";
        }
        else if (_rutas.Rows.Count > 0)
        {
            _rutas.CurrentCell = _rutas.Rows[_rutas.Rows.Count - 1].Cells[0];
        }
    }

    private void MostrarCamino()
    {
        if (_sistema == null || _origen.SelectedItem is not NodoDistribucion origen || _destino.SelectedItem is not NodoDistribucion destino)
        {
            return;
        }
        try
        {
            ResultadoCamino camino = _sistema.Rutas.Camino(origen.Id, destino.Id);
            if (!camino.Alcanzable)
            {
                Avisos.Error($"No hay camino de {origen.Codigo} a {destino.Codigo}: {camino.Motivo}");
                return;
            }
            _camino = camino;
            Refrescar();
            Avisos.Info($"Camino mínimo {origen.Codigo} → {destino.Codigo}: {camino.CostoTotal.ToString("N1", Tema.CulturaNumeros)} min, {camino.Longitud - 1} arista(s).");
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private void ResaltarRutaSeleccionada()
    {
        if (_cargando || _red == null)
        {
            return;
        }
        int fila = _rutas.CurrentRow?.Index ?? -1;
        int[] nodos;
        int cantidad;
        if (fila >= 0 && fila < _planificadas.Length)
        {
            nodos = NodosDe(_planificadas[fila], out cantidad);
        }
        else if (fila >= 0 && _camino != null && _camino.Alcanzable)
        {
            nodos = _camino.Nodos;
            cantidad = _camino.Longitud;
        }
        else
        {
            _dibujo.Resaltar(Array.Empty<bool>(), Array.Empty<bool>());
            return;
        }
        Resaltar(nodos, cantidad);
        _detalle.Text = "Recorrido: " + Recorrido(nodos, cantidad);
    }

    private void ResaltarAristaSeleccionada()
    {
        if (_cargando || _red == null || !_aristas.Focused || _aristas.CurrentRow == null)
        {
            return;
        }
        int posicion = Convert.ToInt32(_aristas.CurrentRow.Cells["#"].Value, CultureInfo.InvariantCulture) - 1;
        AristaNoDirigida arista = _red.Arista(posicion);
        Resaltar(new[] { arista.A.Indice, arista.B.Indice }, 2);
        _detalle.Text = $"Arista {{{arista.A.Codigo}, {arista.B.Codigo}}}: {arista.DistanciaKm.ToString("N1", Tema.CulturaNumeros)} km"
            + (arista.IdTramoIda.HasValue ? $" · tramo {arista.IdTramoIda} (ida)" : "")
            + (arista.IdTramoVuelta.HasValue ? $" · tramo {arista.IdTramoVuelta} (vuelta)" : "");
    }

    private void Resaltar(int[] nodos, int cantidad)
    {
        bool[] aristas = new bool[_red!.CantidadAristas];
        bool[] tocados = new bool[_red.CantidadNodos];
        foreach (AristaNoDirigida arista in _red.AristasDeRecorrido(nodos, cantidad))
        {
            aristas[arista.Posicion] = true;
        }
        for (int k = 0; k < cantidad; k++)
        {
            tocados[nodos[k]] = true;
        }
        _dibujo.Resaltar(aristas, tocados);
    }

    /// <summary>Secuencia de nodos de una ruta planificada: origen y luego cada camino entre paradas.</summary>
    private static int[] NodosDe(RutaPlanificada ruta, out int cantidad)
    {
        int total = 1;
        foreach (ParadaPlanificada parada in ruta.Paradas)
        {
            total += Math.Max(0, parada.Camino.Longitud - 1);
        }
        int[] nodos = new int[total];
        nodos[0] = ruta.Origen;
        cantidad = 1;
        foreach (ParadaPlanificada parada in ruta.Paradas)
        {
            for (int k = 1; k < parada.Camino.Longitud; k++)
            {
                nodos[cantidad++] = parada.Camino.Nodos[k];
            }
        }
        return nodos;
    }

    private string Recorrido(int[] nodos, int cantidad)
    {
        string[] codigos = new string[cantidad];
        for (int k = 0; k < cantidad; k++)
        {
            codigos[k] = _red!.Nodo(nodos[k]).Codigo;
        }
        return string.Join(" → ", codigos);
    }

    private double KmDe(int[] nodos, int cantidad)
    {
        double km = 0;
        foreach (AristaNoDirigida arista in _red!.AristasDeRecorrido(nodos, cantidad))
        {
            km += arista.DistanciaKm;
        }
        return km;
    }

    private string Placa(long idVehiculo)
    {
        foreach (Vehiculo vehiculo in _sistema!.Despacho.Vehiculos())
        {
            if (vehiculo.Id == idVehiculo)
            {
                return vehiculo.Placa;
            }
        }
        return idVehiculo.ToString(CultureInfo.InvariantCulture);
    }

    private static ComboBox Combo() => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
}
