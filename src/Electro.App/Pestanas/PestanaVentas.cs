// Ruta: src/Electro.App/Pestanas/PestanaVentas.cs · Responsable: C
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Ventas: carrito (renglones SKU × cantidad), registro de la venta, cancelación, devolución e
/// historial de estados. Toda la lógica está en ServicioVentas; aquí solo se capturan y muestran datos.
/// </summary>
public sealed class PestanaVentas : UserControl, IPestanaModulo
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");

    private readonly ComboBox _clientes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly ComboBox _almacenes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly NumericUpDown _urgencia = new NumericUpDown { Minimum = 1, Maximum = 5, Value = 3, Width = 70, TextAlign = HorizontalAlignment.Right };
    private readonly ComboBox _tipoEntrega = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _sku = new TextBox
    {
        Width = 190,
        PlaceholderText = "SKU, p. ej. REF-NOR-001",
        CharacterCasing = CharacterCasing.Upper,
        AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.CustomSource
    };
    private readonly NumericUpDown _cantidad = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, Width = 64, TextAlign = HorizontalAlignment.Right };
    private readonly BindingList<string> _carritoVista = new BindingList<string>();
    private readonly ListBox _carrito = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
    private readonly Label _resumenCarrito = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleRight, Font = Tema.CuerpoFuerte };
    private readonly Button _registrar;
    private readonly Button _vaciar;
    private readonly Button _quitar;
    private readonly ComboBox _filtroEstado = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly DataGridView _pedidos = Tema.Rejilla();
    private SistemaElectro? _sistema;
    private SolicitudVenta? _solicitud;

    public PestanaVentas()
    {
        _carrito.DataSource = _carritoVista;
        foreach (TipoEntrega tipo in Enum.GetValues<TipoEntrega>())
        {
            _tipoEntrega.Items.Add(tipo);
        }
        _tipoEntrega.SelectedIndex = 0;
        _filtroEstado.Items.Add("Todos");
        foreach (EstadoPedido estado in Enum.GetValues<EstadoPedido>())
        {
            _filtroEstado.Items.Add(estado);
        }
        _filtroEstado.SelectedIndex = 0;
        _filtroEstado.SelectedIndexChanged += (_, _) => Refrescar();

        _registrar = Tema.Boton("&Registrar venta", EstiloBoton.Primario, RegistrarVenta,
            "Guarda la venta en una sola transacción: descuenta stock, genera folio y guía y la encola para despacho.");
        _vaciar = Tema.Boton("&Vaciar", EstiloBoton.Secundario, VaciarCarrito, "Quita todos los renglones del carrito.");
        _quitar = Tema.Boton("&Quitar renglón", EstiloBoton.Secundario, QuitarRenglon, "Quita el renglón seleccionado del carrito.");
        _sku.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AgregarRenglon();
            }
        };
        Ayudas.Asignar(_urgencia, "1 = baja, 5 = muy urgente. Junto con el tipo de entrega define la prioridad de despacho.");

        TableLayoutPanel diseno = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        diseno.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
        diseno.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        diseno.Controls.Add(CrearPanelVenta(), 0, 0);
        diseno.Controls.Add(CrearPanelPedidos(), 1, 0);
        Controls.Add(diseno);
        ActualizarCarrito();
    }

    public string Titulo => "Ventas";

    public int Orden => 10;

    public void Inicializar(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        _clientes.Items.Clear();
        foreach (Cliente cliente in sistema.Ventas.Clientes())
        {
            _clientes.Items.Add(cliente);
        }
        _almacenes.Items.Clear();
        foreach (Almacen almacen in sistema.Ventas.Almacenes())
        {
            _almacenes.Items.Add(almacen);
        }
        if (_clientes.Items.Count > 0)
        {
            _clientes.SelectedIndex = 0;
        }
        if (_almacenes.Items.Count > 0)
        {
            _almacenes.SelectedIndex = 0;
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
        foreach (Electrodomestico producto in _sistema.Catalogo.RecorrerInorden())
        {
            skus.Add(producto.Sku);
        }
        _sku.AutoCompleteCustomSource = skus;

        EstadoPedido? estado = _filtroEstado.SelectedItem is EstadoPedido e ? e : null;
        DataTable tabla = new DataTable();
        tabla.Columns.Add("Id", typeof(long));
        tabla.Columns.Add("Folio", typeof(string));
        tabla.Columns.Add("Total", typeof(string));
        tabla.Columns.Add("Urgencia", typeof(int));
        tabla.Columns.Add("Entrega", typeof(string));
        tabla.Columns.Add("CP", typeof(string));
        tabla.Columns.Add("Fecha", typeof(string));
        foreach (ResumenPedido p in _sistema.Ventas.Pedidos(estado))
        {
            tabla.Rows.Add(p.IdPedido, p.Folio, p.Total.ToString("C2", Mx), p.Urgencia,
                p.TipoEntrega.ToString(), p.CodigoPostal, p.FechaCreacion.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
        }
        _pedidos.DataSource = tabla;
    }

    private Control CrearPanelVenta()
    {
        Tarjeta tarjeta = new Tarjeta("Nueva venta", "Capture el cliente, el origen y los productos.");

        FlowLayoutPanel datos = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        int ancho = 380;
        _clientes.Width = ancho;
        _almacenes.Width = ancho;
        datos.Controls.Add(Tema.Etiqueta("Cliente"));
        datos.Controls.Add(_clientes);
        datos.Controls.Add(Tema.Etiqueta("Almacén de origen"));
        datos.Controls.Add(_almacenes);

        TableLayoutPanel opciones = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true, Margin = new Padding(0) };
        opciones.Controls.Add(Tema.Etiqueta("Urgencia (1–5)"), 0, 0);
        opciones.Controls.Add(Tema.Etiqueta("Tipo de entrega"), 1, 0);
        _urgencia.Margin = new Padding(0, 0, Tema.EspacioL, 0);
        _tipoEntrega.Margin = new Padding(0);
        opciones.Controls.Add(_urgencia, 0, 1);
        opciones.Controls.Add(_tipoEntrega, 1, 1);
        datos.Controls.Add(opciones);

        Label productos = new Label { Text = "Productos", Font = Tema.CuerpoFuerte, AutoSize = true, Margin = new Padding(0, Tema.EspacioL, 0, Tema.EspacioXs) };
        datos.Controls.Add(productos);
        Button agregar = Tema.Boton("&Agregar", EstiloBoton.Secundario, AgregarRenglon, "Agrega el SKU al carrito (también con Enter).");
        datos.Controls.Add(Tema.Fila(_sku, _cantidad, agregar));

        FlowLayoutPanel accionesCarrito = Tema.Fila(_quitar, _vaciar);
        accionesCarrito.Padding = new Padding(0, Tema.EspacioS, 0, 0);
        FlowLayoutPanel accionPrincipal = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, Tema.EspacioM, 0, 0)
        };
        _registrar.Margin = new Padding(0);
        accionPrincipal.Controls.Add(_registrar);

        Panel cuerpo = tarjeta.Cuerpo;
        cuerpo.Controls.Add(_carrito);
        _resumenCarrito.Dock = DockStyle.Bottom;
        cuerpo.Controls.Add(accionesCarrito);
        accionesCarrito.Dock = DockStyle.Bottom;
        cuerpo.Controls.Add(_resumenCarrito);
        cuerpo.Controls.Add(accionPrincipal);
        datos.Dock = DockStyle.Top;
        cuerpo.Controls.Add(datos);
        return tarjeta;
    }

    private Control CrearPanelPedidos()
    {
        Tarjeta tarjeta = new Tarjeta("Pedidos", "Seleccione un pedido para cancelarlo, registrar su devolución o ver su historial.");
        Button historial = Tema.Boton("Ver &historial", EstiloBoton.Secundario, MostrarHistorial, "Cambios de estado del pedido seleccionado.");
        Button devolver = Tema.Boton("Registrar &devolución", EstiloBoton.Secundario,
            () => ConPedidoSeleccionado("Motivo de la devolución", "Producto dañado", (id, motivo) => _sistema!.Ventas.DevolverPedido(id, motivo), "Devolución registrada"),
            "Regresa el stock al almacén. Se puede deshacer desde Despacho.");
        Button cancelar = Tema.Boton("&Cancelar pedido", EstiloBoton.Peligro,
            () => ConPedidoSeleccionado("Motivo de la cancelación", "Solicitud del cliente", (id, motivo) => _sistema!.Ventas.CancelarPedido(id, motivo), "Pedido cancelado"),
            "Cancela el pedido seleccionado y libera su stock. Se puede deshacer desde Despacho.");
        FlowLayoutPanel barra = Tema.Fila(Tema.Etiqueta("Estado", enLinea: true), _filtroEstado, Tema.Separador(), historial, devolver, cancelar);
        return tarjeta.Con(_pedidos, barra);
    }

    private void AgregarRenglon()
    {
        if (string.IsNullOrWhiteSpace(_sku.Text))
        {
            Avisos.Error("Escriba un SKU antes de agregarlo.");
            _sku.Focus();
            return;
        }
        try
        {
            _solicitud ??= NuevaSolicitud();
            _solicitud.AgregarRenglon(_sku.Text.Trim(), (int)_cantidad.Value);
            ActualizarCarrito();
            _sku.Clear();
            _cantidad.Value = 1;
            _sku.Focus();
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private void QuitarRenglon()
    {
        if (_solicitud == null || _carrito.SelectedIndex < 0)
        {
            return;
        }
        int quitar = _carrito.SelectedIndex;
        SolicitudVenta nueva = NuevaSolicitud();
        int i = 0;
        foreach (RenglonSolicitud renglon in _solicitud.Renglones())
        {
            if (i++ != quitar)
            {
                nueva.AgregarRenglon(renglon.Sku, renglon.Cantidad);
            }
        }
        _solicitud = nueva.CantidadRenglones == 0 ? null : nueva;
        ActualizarCarrito();
    }

    private void RegistrarVenta()
    {
        if (_sistema == null || _solicitud == null || _solicitud.CantidadRenglones == 0)
        {
            Avisos.Error("Agregue al menos un renglón al carrito.");
            return;
        }
        try
        {
            SolicitudVenta definitiva = NuevaSolicitud();
            foreach (RenglonSolicitud renglon in _solicitud.Renglones())
            {
                definitiva.AgregarRenglon(renglon.Sku, renglon.Cantidad);
            }
            var resultado = _sistema.Ventas.RegistrarVenta(definitiva);
            Avisos.Exito($"Venta registrada · Folio {resultado.Pedido.Folio} · Guía {resultado.Paquete.NumeroGuia} · Total {resultado.Pedido.Total().ToString("C2", Mx)}");
            VaciarCarrito();
            Refrescar();
        }
        catch (ElectroException ex)
        {
            Avisos.Error("La venta no se registró: " + ex.Message);
        }
    }

    private SolicitudVenta NuevaSolicitud()
    {
        if (_clientes.SelectedItem is not Cliente cliente || _almacenes.SelectedItem is not Almacen almacen)
        {
            throw new DatosInvalidosException("venta", "seleccione cliente y almacén.");
        }
        return new SolicitudVenta(cliente.Id, almacen.Id, (int)_urgencia.Value, (TipoEntrega)_tipoEntrega.SelectedItem!);
    }

    /// <summary>Muestra los renglones con su importe y el total estimado (visibilidad del estado).</summary>
    private void ActualizarCarrito()
    {
        _carritoVista.Clear();
        decimal total = 0m;
        int piezas = 0;
        if (_solicitud != null)
        {
            foreach (RenglonSolicitud renglon in _solicitud.Renglones())
            {
                Electrodomestico? producto = _sistema?.Catalogo.BuscarPorSku(renglon.Sku);
                decimal importe = producto == null ? 0m : producto.Precio * renglon.Cantidad;
                total += importe;
                piezas += renglon.Cantidad;
                string nombre = producto == null ? "" : "  " + producto.Nombre;
                _carritoVista.Add($"{renglon.Cantidad} × {renglon.Sku}{nombre}  —  {importe.ToString("C2", Mx)}");
            }
        }
        bool hayRenglones = _carritoVista.Count > 0;
        _resumenCarrito.Text = hayRenglones ? $"{piezas} pieza(s) · Total estimado {total.ToString("C2", Mx)}" : "El carrito está vacío";
        _resumenCarrito.ForeColor = hayRenglones ? Tema.Texto : Tema.TextoSecundario;
        _registrar.Enabled = hayRenglones;
        _vaciar.Enabled = hayRenglones;
        _quitar.Enabled = hayRenglones;
    }

    private void VaciarCarrito()
    {
        _solicitud = null;
        ActualizarCarrito();
    }

    private void ConPedidoSeleccionado(string titulo, string motivoPorOmision, Action<long, string> accion, string mensajeExito)
    {
        if (_sistema == null || _pedidos.CurrentRow == null)
        {
            Avisos.Error("Seleccione un pedido de la tabla.");
            return;
        }
        long id = Convert.ToInt64(_pedidos.CurrentRow.Cells["Id"].Value, CultureInfo.InvariantCulture);
        string folio = Convert.ToString(_pedidos.CurrentRow.Cells["Folio"].Value, CultureInfo.InvariantCulture) ?? id.ToString(CultureInfo.InvariantCulture);
        string? motivo = Dialogos.PedirTexto(this, titulo, $"Motivo para el pedido {folio}", motivoPorOmision,
            "Se guarda en el historial del pedido. Pulse Cancelar para no hacer cambios.");
        if (motivo == null)
        {
            return;
        }
        try
        {
            accion(id, motivo);
            Avisos.Exito($"{mensajeExito}: {folio}.");
            Refrescar();
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private void MostrarHistorial()
    {
        if (_sistema == null || _pedidos.CurrentRow == null)
        {
            Avisos.Error("Seleccione un pedido de la tabla.");
            return;
        }
        long id = Convert.ToInt64(_pedidos.CurrentRow.Cells["Id"].Value, CultureInfo.InvariantCulture);
        System.Text.StringBuilder texto = new System.Text.StringBuilder();
        foreach (var registro in _sistema.Ventas.Historial(id))
        {
            texto.AppendLine($"{registro.Fecha:dd/MM/yyyy HH:mm}  {registro.Anterior?.ToString() ?? "—"} → {registro.Nuevo}  ({registro.Motivo})");
        }
        MessageBox.Show(this, texto.ToString(), $"Historial del pedido {id}", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
