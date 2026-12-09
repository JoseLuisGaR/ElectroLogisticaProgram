// Ruta: src/Electro.App/Pestanas/PestanaAlmacenes.cs · Responsable: C
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Capacidades: ocupación volumétrica de cada almacén con entrada de mercancía validada contra el
/// espacio libre, y ocupación de cada vehículo (volumen y peso), con la política aplicada cuando algo
/// ya no cabe.
/// </summary>
public sealed class PestanaAlmacenes : UserControl, IPestanaModulo
{
    private const string Politica =
        "¿QUÉ PASA SI YA NO CABE?\r\n\r\n" +
        "ALMACÉN (capacidad en m³)\r\n" +
        " · La entrada se valida dentro de la misma transacción: Σ(stock × volumen) + lote ≤ capacidad.\r\n" +
        " · Si no cabe se rechaza completa (nunca se acepta a medias) y se informa cuántas piezas sí caben\r\n" +
        "   y qué almacén tiene espacio para todo el lote (el de mayor volumen libre: desborde).\r\n" +
        " · El intento rechazado queda en la pila de auditoría.\r\n\r\n" +
        "CAMIONES (capacidad en m³ y en kg)\r\n" +
        " · Los pedidos salen de la cola de prioridad en lotes del tamaño elegido en Despacho.\r\n" +
        " · Cada lote se agrupa por almacén de origen y se acomoda con First-Fit Decreasing:\r\n" +
        "   paquetes de mayor a menor volumen, cada uno al primer vehículo de ese almacén donde quepan\r\n" +
        "   a la vez su volumen y su peso.\r\n" +
        " · Un paquete que no cabe en ningún vehículo NO se pierde: sigue en la cola con su prioridad y\r\n" +
        "   entra en el siguiente lote, cuando se liberen vehículos (entregas, reasignaciones).";

    private readonly DataGridView _almacenes = Tema.Rejilla();
    private readonly DataGridView _vehiculos = Tema.Rejilla();
    private readonly TextBox _sku = new TextBox { Width = 140, CharacterCasing = CharacterCasing.Upper, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.CustomSource };
    private readonly ComboBox _almacen = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly NumericUpDown _cantidad = new NumericUpDown { Minimum = 1, Maximum = 10_000, Value = 10, Width = 80, TextAlign = HorizontalAlignment.Right };
    private readonly TextBox _salida = Tema.Salida();
    private SistemaElectro? _sistema;

    public PestanaAlmacenes()
    {
        Button reabastecer = Tema.Boton("&Recibir mercancía", EstiloBoton.Primario, Reabastecer,
            "Suma piezas al inventario del almacén solo si caben por volumen.");
        _almacenes.CellFormatting += (_, e) => Resaltar(_almacenes, e, "Ocupación (%)");
        _vehiculos.CellFormatting += (_, e) => Resaltar(_vehiculos, e, "Ocupación (%)");

        Tarjeta almacenes = new Tarjeta("Capacidad de los almacenes", "Ocupación = Σ (stock × volumen unitario). En rojo: ≥ 90 %.")
            .Con(_almacenes, Tema.Fila(Tema.Etiqueta("SKU", enLinea: true), _sku, Tema.Etiqueta("Almacén", enLinea: true), _almacen,
                Tema.Etiqueta("Piezas", enLinea: true), _cantidad, reabastecer));
        Tarjeta vehiculos = new Tarjeta("Capacidad de los camiones", "Volumen y peso cargados contra su capacidad (restricción doble).").Con(_vehiculos);
        Tarjeta salida = new Tarjeta("Resultado y política de asignación").Con(_salida);
        salida.Margin = new Padding(0);
        vehiculos.Margin = new Padding(0, 0, Tema.EspacioM, 0);

        TableLayoutPanel tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        almacenes.Margin = new Padding(0, 0, Tema.EspacioM, Tema.EspacioM);
        tabla.Controls.Add(almacenes, 0, 0);
        tabla.Controls.Add(vehiculos, 0, 1);
        tabla.Controls.Add(salida, 1, 0);
        tabla.SetRowSpan(salida, 2);
        Controls.Add(tabla);
        _salida.Text = Politica;
    }

    public string Titulo => "Capacidades";

    public int Orden => 35;

    public void Inicializar(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        _almacen.Items.Clear();
        foreach (Almacen a in sistema.Ventas.Almacenes())
        {
            _almacen.Items.Add(a);
        }
        if (_almacen.Items.Count > 0)
        {
            _almacen.SelectedIndex = 0;
        }
        Refrescar();
    }

    public void Refrescar()
    {
        if (_sistema == null)
        {
            return;
        }
        AutoCompleteStringCollection skus = new AutoCompleteStringCollection();
        foreach (Electrodomestico e in _sistema.Catalogo.RecorrerInorden())
        {
            skus.Add(e.Sku);
        }
        _sku.AutoCompleteCustomSource = skus;

        DataTable almacenes = new DataTable();
        almacenes.Columns.Add("Código", typeof(string));
        almacenes.Columns.Add("Nombre", typeof(string));
        almacenes.Columns.Add("Tipo", typeof(string));
        almacenes.Columns.Add("Piezas", typeof(long));
        almacenes.Columns.Add("Capacidad (m³)", typeof(double));
        almacenes.Columns.Add("Ocupado (m³)", typeof(double));
        almacenes.Columns.Add("Libre (m³)", typeof(double));
        almacenes.Columns.Add("Ocupación (%)", typeof(double));
        foreach (OcupacionAlmacen o in _sistema.Almacenes.Ocupacion())
        {
            almacenes.Rows.Add(o.Almacen.Codigo, o.Almacen.Nombre, o.Almacen.EsCentral ? "Central" : "Sucursal", o.Piezas,
                o.CapacidadM3, o.OcupadoM3, o.LibreM3, o.PorcentajeOcupacion);
        }
        _almacenes.DataSource = almacenes;

        DataTable vehiculos = new DataTable();
        vehiculos.Columns.Add("Placa", typeof(string));
        vehiculos.Columns.Add("Volumen máx. (m³)", typeof(double));
        vehiculos.Columns.Add("Volumen usado (m³)", typeof(double));
        vehiculos.Columns.Add("Peso máx. (kg)", typeof(double));
        vehiculos.Columns.Add("Peso usado (kg)", typeof(double));
        vehiculos.Columns.Add("Ocupación (%)", typeof(double));
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            double porVolumen = 100.0 * v.VolumenUsadoM3 / v.CapacidadVolumenM3;
            double porPeso = 100.0 * v.PesoUsadoKg / v.CapacidadPesoKg;
            vehiculos.Rows.Add(v.Placa, v.CapacidadVolumenM3, v.VolumenUsadoM3, v.CapacidadPesoKg, v.PesoUsadoKg, Math.Max(porVolumen, porPeso));
        }
        _vehiculos.DataSource = vehiculos;
    }

    private void Reabastecer()
    {
        if (_sistema == null)
        {
            return;
        }
        if (_almacen.SelectedItem is not Almacen almacen || string.IsNullOrWhiteSpace(_sku.Text))
        {
            Avisos.Error("Escriba un SKU y elija el almacén.");
            return;
        }
        try
        {
            OcupacionAlmacen o = _sistema.Almacenes.Reabastecer(_sku.Text, almacen.Id, (int)_cantidad.Value);
            _salida.Text = string.Format(CultureInfo.InvariantCulture,
                "ENTRADA ACEPTADA\r\n{0} × {1} en {2}\r\nOcupación: {3:F3} de {4:F3} m³ ({5:F1} %) · libre {6:F3} m³\r\n\r\n{7}",
                _cantidad.Value, _sku.Text, o.Almacen.Codigo, o.OcupadoM3, o.CapacidadM3, o.PorcentajeOcupacion, o.LibreM3, Politica);
            Avisos.Exito($"Mercancía recibida en {o.Almacen.Codigo}: ocupación {o.PorcentajeOcupacion.ToString("F1", CultureInfo.InvariantCulture)} %.");
        }
        catch (CapacidadAlmacenExcedidaException ex)
        {
            _salida.Text = "ENTRADA RECHAZADA POR CAPACIDAD\r\n" + ex.Message + "\r\n\r\n" + Politica;
            Avisos.Error(ex.Message);
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
        Refrescar();
    }

    private static void Resaltar(DataGridView rejilla, DataGridViewCellFormattingEventArgs e, string columna)
    {
        if (e.RowIndex < 0 || e.CellStyle == null || rejilla.Columns[e.ColumnIndex].Name != columna)
        {
            return;
        }
        if (rejilla.Rows[e.RowIndex].Cells[columna].Value is double porcentaje && porcentaje >= 90)
        {
            e.CellStyle.ForeColor = Tema.Peligro;
            e.CellStyle.Font = Tema.CuerpoFuerte;
        }
    }
}
