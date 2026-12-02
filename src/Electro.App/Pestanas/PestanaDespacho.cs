// Ruta: src/Electro.App/Pestanas/PestanaDespacho.cs · Responsable: B
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Despacho: cola por prioridad, asignación de un lote con First-Fit Decreasing, carga de cada
/// vehículo, reasignación, avance de entregas y pila de deshacer persistente.
/// </summary>
public sealed class PestanaDespacho : UserControl, IPestanaModulo
{
    private readonly DataGridView _cola = Tema.Rejilla();
    private readonly DataGridView _vehiculos = Tema.Rejilla();
    private readonly NumericUpDown _tamanoLote = new NumericUpDown { Minimum = 1, Maximum = 500, Value = 10, Width = 70, TextAlign = HorizontalAlignment.Right };
    private readonly NumericUpDown _idEnvio = new NumericUpDown { Minimum = 1, Maximum = 1_000_000, Width = 90, TextAlign = HorizontalAlignment.Right };
    private readonly ComboBox _vehiculoDestino = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, DropDownWidth = 300 };
    private readonly NumericUpDown _idPedido = new NumericUpDown { Minimum = 1, Maximum = 1_000_000, Width = 90, TextAlign = HorizontalAlignment.Right };
    private readonly Label _tope = new Label { Dock = DockStyle.Top, Height = 28, AutoEllipsis = true, Font = Tema.CuerpoFuerte, TextAlign = ContentAlignment.MiddleLeft };
    private readonly BindingList<string> _historialVista = new BindingList<string>();
    private readonly ListBox _historial = new ListBox { BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
    private readonly Label _estadoPedido = new Label { AutoSize = true, Font = Tema.CuerpoFuerte, Margin = new Padding(Tema.EspacioS, 8, Tema.EspacioS, 0) };
    private readonly Button _deshacer;
    private Button? _enRuta;
    private Button? _entregado;
    private SistemaElectro? _sistema;

    public PestanaDespacho()
    {
        _historial.DataSource = _historialVista;
        _deshacer = Tema.Boton("&Deshacer última operación", EstiloBoton.Primario, Deshacer,
            "Aplica la operación inversa del tope de la pila en su propia transacción. Funciona aunque se haya cerrado la aplicación.");
        _cola.CellFormatting += ResaltarUrgencia;

        // Flujo de arriba abajo: la cola (qué sale primero) a todo lo ancho; debajo, los vehículos con
        // sus entregas y, a la derecha, la pila para revertir.
        TableLayoutPanel tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        Tarjeta cola = new Tarjeta("Cola de despacho", "Ordenada por prioridad: urgencia × 10 + tipo de entrega (Express 3, Estándar 2, Programada 1).")
            .Con(_cola, BarraCola());
        cola.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        tabla.Controls.Add(cola, 0, 0);
        tabla.SetColumnSpan(cola, 2);
        tabla.Controls.Add(new Tarjeta("Vehículos y entregas", "Reasigne un envío a otro vehículo o registre la salida y la entrega de un pedido asignado.")
            .Con(_vehiculos, BarraReasignar(), BarraEntregas()), 0, 1);
        Tarjeta pila = new Tarjeta("Pila de deshacer", "Guardada en SQLite (bitácora): la última operación queda arriba.")
            .Con(_historial, _tope, Tema.Fila(_deshacer));
        pila.Margin = new Padding(0);
        tabla.Controls.Add(pila, 1, 1);
        Controls.Add(tabla);
    }

    public string Titulo => "Despacho";

    public int Orden => 20;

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
        DataTable cola = new DataTable();
        cola.Columns.Add("#", typeof(int));
        cola.Columns.Add("Id", typeof(long));
        cola.Columns.Add("Folio", typeof(string));
        cola.Columns.Add("Urgencia", typeof(int));
        cola.Columns.Add("Entrega", typeof(string));
        cola.Columns.Add("Puntaje", typeof(int));
        cola.Columns.Add("Volumen m³", typeof(string));
        cola.Columns.Add("Creado", typeof(string));
        ResumenPedido[] pendientes = _sistema.Despacho.PendientesPorPrioridad();
        for (int i = 0; i < pendientes.Length; i++)
        {
            ResumenPedido p = pendientes[i];
            cola.Rows.Add(i + 1, p.IdPedido, p.Folio, p.Urgencia, p.TipoEntrega.ToString(),
                CalculadoraPrioridad.Puntaje(p.Urgencia, p.TipoEntrega), p.VolumenM3.ToString("F3", CultureInfo.InvariantCulture),
                p.FechaCreacion.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture));
        }
        _cola.DataSource = cola;

        DataTable vehiculos = new DataTable();
        vehiculos.Columns.Add("Id", typeof(long));
        vehiculos.Columns.Add("Placa", typeof(string));
        vehiculos.Columns.Add("Volumen (m³)", typeof(string));
        vehiculos.Columns.Add("Peso (kg)", typeof(string));
        vehiculos.Columns.Add("Ocupación", typeof(string));
        object? seleccionado = _vehiculoDestino.SelectedItem;
        _vehiculoDestino.Items.Clear();
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            double ocupacion = Math.Max(v.VolumenUsadoM3 / v.CapacidadVolumenM3, v.PesoUsadoKg / v.CapacidadPesoKg);
            vehiculos.Rows.Add(v.Id, v.Placa,
                string.Format(CultureInfo.InvariantCulture, "{0:F2} / {1:F2}", v.VolumenUsadoM3, v.CapacidadVolumenM3),
                string.Format(CultureInfo.InvariantCulture, "{0:F1} / {1:F0}", v.PesoUsadoKg, v.CapacidadPesoKg),
                ocupacion.ToString("P0", CultureInfo.GetCultureInfo("es-MX")));
            _vehiculoDestino.Items.Add(v);
        }
        if (_vehiculoDestino.Items.Count > 0)
        {
            int indice = seleccionado == null ? -1 : _vehiculoDestino.Items.IndexOf(seleccionado);
            _vehiculoDestino.SelectedIndex = indice >= 0 ? indice : 0;
        }
        _vehiculos.DataSource = vehiculos;

        _historialVista.Clear();
        foreach (OperacionRegistrada op in _sistema.Deshacer.Historial())
        {
            _historialVista.Add(op.Descripcion());
        }
        OperacionRegistrada? tope = _sistema.Deshacer.UltimaOperacion();
        _tope.Text = tope == null ? "No hay operaciones para deshacer." : "Tope: " + tope.Descripcion();
        _tope.ForeColor = tope == null ? Tema.TextoSecundario : Tema.Texto;
        _deshacer.Enabled = _sistema.Deshacer.PuedeDeshacer;
        ActualizarEstadoPedido();
    }

    /// <summary>
    /// Muestra el estado actual del pedido escrito y solo habilita la acción válida (Figura 1):
    /// «Marcar en ruta» si está Asignado y «Marcar entregado» si está En ruta.
    /// </summary>
    private void ActualizarEstadoPedido()
    {
        if (_enRuta == null || _entregado == null)
        {
            return;
        }
        EstadoPedido? estado = null;
        string texto;
        if (_sistema == null)
        {
            texto = "";
        }
        else
        {
            try
            {
                Pedido pedido = _sistema.Ventas.ObtenerPedido((long)_idPedido.Value);
                estado = pedido.Estado;
                texto = $"{pedido.Folio} · {NombreEstado(pedido.Estado)}";
            }
            catch (EntidadNoEncontradaException)
            {
                texto = "No existe";
            }
        }
        _estadoPedido.Text = texto;
        _estadoPedido.ForeColor = estado switch
        {
            EstadoPedido.Asignado or EstadoPedido.EnRuta => Tema.Info,
            EstadoPedido.Entregado => Tema.Exito,
            null => Tema.Peligro,
            _ => Tema.TextoSecundario
        };
        _enRuta.Enabled = estado == EstadoPedido.Asignado;
        _entregado.Enabled = estado == EstadoPedido.EnRuta;
    }

    private static string NombreEstado(EstadoPedido estado) => estado switch
    {
        EstadoPedido.EnRuta => "En ruta",
        _ => estado.ToString()
    };

    /// <summary>Urgencia 5 en rojo y negrita: el número sigue visible, el color solo refuerza.</summary>
    private void ResaltarUrgencia(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex >= 0 && _cola.Columns[e.ColumnIndex].Name == "Urgencia" && e.Value is int urgencia && urgencia >= 5 && e.CellStyle != null)
        {
            e.CellStyle.ForeColor = Tema.Peligro;
            e.CellStyle.Font = Tema.CuerpoFuerte;
        }
    }

    private Control BarraCola()
    {
        Button asignar = Tema.Boton("&Asignar lote", EstiloBoton.Primario, () => Ejecutar(() =>
        {
            var r = _sistema!.Asignacion.AsignarSiguienteLote((int)_tamanoLote.Value);
            System.Text.StringBuilder texto = new System.Text.StringBuilder();
            texto.AppendLine($"Asignados: {r.CantidadAsignados} en {r.VehiculosUsados} vehículo(s).");
            foreach (var a in r.Asignaciones)
            {
                texto.AppendLine($"  {a.Paquete.NumeroGuia} ({a.Paquete.VolumenM3:F3} m³, {a.Paquete.PesoKg:F1} kg) → {a.Vehiculo.Placa}");
            }
            if (r.CantidadNoAsignados > 0)
            {
                texto.AppendLine($"Sin lugar (siguen en la cola): {r.CantidadNoAsignados}");
            }
            MessageBox.Show(this, texto.ToString(), "Resultado de la asignación (First-Fit Decreasing)", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return $"Lote asignado: {r.CantidadAsignados} paquete(s) en {r.VehiculosUsados} vehículo(s); sin lugar: {r.CantidadNoAsignados}.";
        }), "Toma los pedidos de mayor prioridad y los acomoda en los vehículos de su almacén con First-Fit Decreasing.");
        return Tema.Fila(Tema.Etiqueta("Tamaño del lote", enLinea: true), _tamanoLote, asignar);
    }

    private Control BarraReasignar()
    {
        Button reasignar = Tema.Boton("&Reasignar", EstiloBoton.Secundario, () => Ejecutar(() =>
        {
            if (_vehiculoDestino.SelectedItem is not Vehiculo destino)
            {
                throw new DatosInvalidosException("vehiculo", "seleccione el vehículo destino.");
            }
            var r = _sistema!.Despacho.ReasignarEnvio((long)_idEnvio.Value, destino.Id);
            return $"Envío {r.IdEnvio} reasignado: vehículo {r.IdVehiculoAnterior} → {r.IdVehiculoNuevo}.";
        }));
        return Tema.Fila(Tema.Etiqueta("Envío", enLinea: true), _idEnvio, Tema.Etiqueta("a", enLinea: true), _vehiculoDestino, reasignar);
    }

    private Control BarraEntregas()
    {
        _enRuta = Tema.Boton("Marcar en ruta", EstiloBoton.Secundario,
            () => Avanzar(id => _sistema!.Despacho.MarcarEnRuta(id), "en ruta", "ya estaba en ruta"),
            "Solo para pedidos Asignados: registra la salida del vehículo.");
        _entregado = Tema.Boton("Marcar entregado", EstiloBoton.Secundario,
            () => Avanzar(id => _sistema!.Despacho.MarcarEntregado(id), "entregado: carga liberada del vehículo", "ya estaba entregado"),
            "Solo para pedidos En ruta: confirma la entrega y libera la carga del vehículo.");
        _idPedido.ValueChanged += (_, _) => ActualizarEstadoPedido();
        ActualizarEstadoPedido();
        return Tema.Fila(Tema.Etiqueta("Pedido", enLinea: true), _idPedido, _estadoPedido, _enRuta, _entregado);
    }

    private void Avanzar(Func<long, ResultadoOperacion> accion, string exito, string sinCambios)
    {
        if (_sistema == null || _enRuta == null || _entregado == null)
        {
            return;
        }
        // Se deshabilitan antes de ejecutar para que un doble clic no dispare la acción dos veces;
        // Refrescar vuelve a habilitar solo la que corresponda al estado nuevo.
        _enRuta.Enabled = false;
        _entregado.Enabled = false;
        try
        {
            var resultado = accion((long)_idPedido.Value);
            Refrescar();
            if (resultado.SinCambios)
            {
                Avisos.Info($"El pedido {resultado.Resumen.Folio} {sinCambios}; no se hizo ningún cambio.");
            }
            else
            {
                Avisos.Exito($"Pedido {resultado.Resumen.Folio} {exito}.");
            }
        }
        catch (ElectroException ex)
        {
            ActualizarEstadoPedido();
            Avisos.Error(ex.Message);
        }
    }

    private void Deshacer()
    {
        Ejecutar(() => "Operación deshecha: " + _sistema!.Deshacer.Deshacer().Descripcion);
    }

    private void Ejecutar(Func<string> accion)
    {
        if (_sistema == null)
        {
            return;
        }
        try
        {
            string mensaje = accion();
            Refrescar();
            Avisos.Exito(mensaje);
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }
}
