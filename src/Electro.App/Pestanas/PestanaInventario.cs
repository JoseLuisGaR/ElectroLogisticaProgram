// Ruta: src/Electro.App/Pestanas/PestanaInventario.cs · Responsable: B
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Inventario y catálogo: búsqueda por SKU y por guía (ABB en memoria), filtros por precio, marca
/// y categoría (consulta parametrizada en SQLite), recorridos del ABB, existencias por almacén,
/// alta de producto, cambio de precio y baja.
/// </summary>
public sealed class PestanaInventario : UserControl, IPestanaModulo
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");

    private readonly TextBox _sku = new TextBox
    {
        Width = 170,
        PlaceholderText = "SKU",
        CharacterCasing = CharacterCasing.Upper,
        AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.CustomSource
    };
    private readonly TextBox _guia = new TextBox { Width = 170, PlaceholderText = "Número de guía" };
    private readonly Label _detalleTitulo = new Label { Dock = DockStyle.Top, Height = 28, Font = Tema.CuerpoFuerte, AutoEllipsis = true };
    private readonly Label _detalle = new Label { Dock = DockStyle.Fill, ForeColor = Tema.Texto };
    private readonly Label _indice = new Label { Dock = DockStyle.Bottom, Height = 44, ForeColor = Tema.TextoSecundario, Font = Tema.FuenteNota };
    private readonly NumericUpDown _precioMin = new NumericUpDown { Maximum = 1_000_000, DecimalPlaces = 2, Width = 110, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right };
    private readonly NumericUpDown _precioMax = new NumericUpDown { Maximum = 1_000_000, DecimalPlaces = 2, Width = 110, Value = 1_000_000, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right };
    private readonly ComboBox _marca = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly ComboBox _categoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, DropDownWidth = 230 };
    private readonly TextBox _texto = new TextBox { Width = 140, PlaceholderText = "Parte del nombre" };
    private readonly ComboBox _recorrido = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly Label _conteo = new Label { AutoSize = true, ForeColor = Tema.TextoSecundario, Margin = new Padding(Tema.EspacioS, 8, 0, 0) };
    private readonly DataGridView _tabla = Tema.Rejilla();
    private SistemaElectro? _sistema;

    public PestanaInventario()
    {
        _recorrido.Items.AddRange(new object[] { "Inorden", "Preorden", "Postorden" });
        _recorrido.SelectedIndex = 0;
        _recorrido.SelectedIndexChanged += (_, _) => Recorrer();
        Ayudas.Asignar(_recorrido, "Orden en que se recorre el índice ABB de SKU. Inorden = orden alfabético.");
        _sku.KeyDown += (_, e) => AlPulsarEnter(e, BuscarSku);
        _guia.KeyDown += (_, e) => AlPulsarEnter(e, BuscarGuia);
        _texto.KeyDown += (_, e) => AlPulsarEnter(e, Filtrar);
        _tabla.SelectionChanged += (_, _) => MostrarSeleccionado();

        Button buscarSku = Tema.Boton("Buscar", EstiloBoton.Secundario, BuscarSku, "Busca el SKU en el índice ABB en memoria (O(log n)).");
        Button buscarGuia = Tema.Boton("Rastrear", EstiloBoton.Secundario, BuscarGuia, "Busca la guía en el índice ABB de paquetes.");
        Button filtrar = Tema.Boton("&Filtrar", EstiloBoton.Primario, Filtrar, "Consulta parametrizada en SQLite con los filtros indicados.");
        Button limpiar = Tema.Boton("&Limpiar filtros", EstiloBoton.Secundario, LimpiarFiltros);
        Button alta = Tema.Boton("A&gregar producto…", EstiloBoton.Primario, AgregarProducto);
        Button precio = Tema.Boton("Cambiar &precio…", EstiloBoton.Secundario, CambiarPrecio, "Registra un precio nuevo; el anterior queda en el historial.");
        Button baja = Tema.Boton("Dar de &baja", EstiloBoton.Peligro, DarDeBaja, "Quita el producto del índice ABB; deja de venderse.");

        Tarjeta busqueda = new Tarjeta("Buscar y filtrar");
        FlowLayoutPanel filaBusqueda = Tema.Fila(Tema.Etiqueta("SKU", enLinea: true), _sku, buscarSku, Tema.Separador(),
            Tema.Etiqueta("Guía", enLinea: true), _guia, buscarGuia);
        FlowLayoutPanel filaFiltros = Tema.Fila(Tema.Etiqueta("Precio de", enLinea: true), _precioMin, Tema.Etiqueta("a", enLinea: true), _precioMax,
            Tema.Etiqueta("Marca", enLinea: true), _marca, Tema.Etiqueta("Categoría", enLinea: true), _categoria, _texto, filtrar, limpiar);
        busqueda.Con(new Panel(), filaBusqueda, filaFiltros);

        Tarjeta catalogo = new Tarjeta("Catálogo")
            .Con(_tabla, Tema.Fila(Tema.Etiqueta("Recorrido del ABB", enLinea: true), _recorrido, _conteo, Tema.Separador(), alta, precio, baja));

        Tarjeta detalle = new Tarjeta("Detalle del producto");
        detalle.Cuerpo.Controls.Add(_detalle);
        detalle.Cuerpo.Controls.Add(_detalleTitulo);
        detalle.Cuerpo.Controls.Add(_indice);
        detalle.Margin = new Padding(0);

        TableLayoutPanel diseno = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        diseno.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        diseno.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
        RowStyle filaSuperior = new RowStyle(SizeType.Absolute, 150);
        diseno.RowStyles.Add(filaSuperior);
        diseno.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        busqueda.Dock = DockStyle.Fill;
        busqueda.Margin = new Padding(0, 0, 0, Tema.EspacioM);
        diseno.Controls.Add(busqueda, 0, 0);
        diseno.SetColumnSpan(busqueda, 2);
        diseno.Controls.Add(catalogo, 0, 1);
        diseno.Controls.Add(detalle, 1, 1);
        Controls.Add(diseno);

        // La tarjeta toma el alto de su contenido: si la ventana es angosta (o el escalado de Windows es
        // mayor) y los filtros bajan de línea, la tarjeta crece en lugar de cortar los botones.
        // Se mide con el ancho disponible (no con el tamaño momentáneo de las filas, que cambia mientras se acomodan).
        void AjustarAlto(object? sender, EventArgs e)
        {
            int ancho = diseno.ClientSize.Width - busqueda.Margin.Horizontal - busqueda.Padding.Horizontal;
            if (ancho <= 0)
            {
                return;
            }
            int titulo = busqueda.Controls[busqueda.Controls.Count - 1].Height;
            int alto = busqueda.Padding.Vertical + titulo + busqueda.Margin.Vertical
                + filaBusqueda.GetPreferredSize(new Size(ancho, 0)).Height
                + filaFiltros.GetPreferredSize(new Size(ancho, 0)).Height;
            if (Math.Abs(filaSuperior.Height - alto) > 0.5f)
            {
                filaSuperior.Height = alto;
            }
        }
        diseno.SizeChanged += AjustarAlto;
        diseno.VisibleChanged += AjustarAlto;
        MostrarDetalleVacio();
    }

    public string Titulo => "Inventario";

    public int Orden => 30;

    public void Inicializar(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        CargarCombo(_marca, sistema.Catalogo.Marcas());
        CargarCombo(_categoria, sistema.Catalogo.Categorias());
        Refrescar();
    }

    public void Refrescar()
    {
        if (_sistema == null)
        {
            return;
        }
        _indice.Text = $"Índice de SKU en memoria (ABB): {_sistema.Catalogo.CantidadSku} productos, altura {_sistema.Catalogo.AlturaIndiceSku}.";
        AutoCompleteStringCollection skus = new AutoCompleteStringCollection();
        foreach (Electrodomestico producto in _sistema.Catalogo.RecorrerInorden())
        {
            skus.Add(producto.Sku);
        }
        _sku.AutoCompleteCustomSource = skus;
        Recorrer();
    }

    private void BuscarSku()
    {
        if (_sistema == null || string.IsNullOrWhiteSpace(_sku.Text))
        {
            Avisos.Error("Escriba un SKU para buscar.");
            return;
        }
        Electrodomestico? producto = _sistema.Catalogo.BuscarPorSku(_sku.Text.Trim());
        if (producto == null)
        {
            Avisos.Error($"El SKU «{_sku.Text.Trim()}» no existe o está dado de baja.");
            return;
        }
        MostrarProducto(producto);
        SeleccionarFila(producto.Sku);
    }

    private void BuscarGuia()
    {
        if (_sistema == null || string.IsNullOrWhiteSpace(_guia.Text))
        {
            Avisos.Error("Escriba un número de guía para rastrear.");
            return;
        }
        Paquete? paquete = _sistema.Catalogo.BuscarGuia(_guia.Text.Trim());
        if (paquete == null)
        {
            Avisos.Error($"La guía «{_guia.Text.Trim()}» no se encontró (o su envío fue cancelado).");
            return;
        }
        _detalleTitulo.Text = "Guía " + paquete.NumeroGuia;
        _detalle.Text = string.Format(CultureInfo.InvariantCulture,
            "Pedido: {0}\r\nEstado: {1}\r\nVolumen: {2:F3} m³\r\nPeso: {3:F1} kg", paquete.IdPedido, paquete.Estado, paquete.VolumenM3, paquete.PesoKg);
    }

    private void Filtrar()
    {
        if (_precioMin.Value > _precioMax.Value)
        {
            Avisos.Error("El precio mínimo no puede ser mayor que el máximo.");
            return;
        }
        FiltroCatalogo filtro = new FiltroCatalogo
        {
            PrecioMinimo = _precioMin.Value > 0 ? _precioMin.Value : null,
            PrecioMaximo = _precioMax.Value < _precioMax.Maximum ? _precioMax.Value : null,
            Marca = _marca.SelectedIndex > 0 ? (string)_marca.SelectedItem! : null,
            Categoria = _categoria.SelectedIndex > 0 ? (string)_categoria.SelectedItem! : null,
            TextoNombre = string.IsNullOrWhiteSpace(_texto.Text) ? null : _texto.Text
        };
        try
        {
            int cantidad = Mostrar(_sistema!.Catalogo.Filtrar(filtro));
            _conteo.Text = $"{cantidad} resultado(s) del filtro";
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private void LimpiarFiltros()
    {
        _precioMin.Value = 0;
        _precioMax.Value = _precioMax.Maximum;
        _marca.SelectedIndex = _marca.Items.Count > 0 ? 0 : -1;
        _categoria.SelectedIndex = _categoria.Items.Count > 0 ? 0 : -1;
        _texto.Clear();
        Recorrer();
    }

    private void Recorrer()
    {
        if (_sistema == null)
        {
            return;
        }
        IEnumerable<Electrodomestico> recorrido = _recorrido.SelectedIndex switch
        {
            1 => _sistema.Catalogo.RecorrerPreorden(),
            2 => _sistema.Catalogo.RecorrerPostorden(),
            _ => _sistema.Catalogo.RecorrerInorden()
        };
        int cantidad = Mostrar(recorrido);
        _conteo.Text = $"{cantidad} producto(s)";
    }

    private void CambiarPrecio()
    {
        Electrodomestico? producto = ProductoSeleccionado();
        if (producto == null)
        {
            return;
        }
        decimal? precio = Dialogos.PedirNumero(this, "Cambiar precio", $"Nuevo precio para {producto.Sku} · {producto.Nombre}",
            producto.Precio, 1m, 1_000_000m, 2, $"Precio vigente: {producto.Precio.ToString("C2", Mx)}. El anterior se conserva en el historial de precios.");
        if (precio == null || precio.Value == producto.Precio)
        {
            return;
        }
        Ejecutar(() => _sistema!.Catalogo.CambiarPrecio(producto.Sku, precio.Value),
            $"Precio de {producto.Sku} actualizado: {producto.Precio.ToString("C2", Mx)} → {precio.Value.ToString("C2", Mx)}.");
    }

    private void DarDeBaja()
    {
        Electrodomestico? producto = ProductoSeleccionado();
        if (producto == null)
        {
            return;
        }
        if (MessageBox.Show(this, $"¿Dar de baja {producto.Sku} · {producto.Nombre}?\n\nSe elimina del índice ABB y deja de venderse.",
                "Confirmar baja", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
        {
            Ejecutar(() => _sistema!.Catalogo.DarDeBaja(producto.Sku), $"{producto.Sku} dado de baja.");
        }
    }

    /// <summary>Formulario con un campo por dato: se reconoce qué capturar en lugar de recordar un formato.</summary>
    private void AgregarProducto()
    {
        if (_sistema == null)
        {
            return;
        }
        TextBox sku = new TextBox { Width = 200, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "CAT-MAR-000" };
        TextBox nombre = new TextBox { Width = 300 };
        ComboBox marca = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDown };
        ComboBox categoria = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDown };
        foreach (string m in _sistema.Catalogo.Marcas()) { marca.Items.Add(m); }
        foreach (string c in _sistema.Catalogo.Categorias()) { categoria.Items.Add(c); }
        NumericUpDown precio = Numero(1, 1_000_000, 2, 1000);
        NumericUpDown peso = Numero(0.1m, 5000, 1, 5);
        NumericUpDown volumen = Numero(0.001m, 50, 3, 0.05m);
        ComboBox almacen = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (Almacen a in _sistema.Ventas.Almacenes()) { almacen.Items.Add(a); }
        if (almacen.Items.Count > 0) { almacen.SelectedIndex = 0; }
        NumericUpDown stock = Numero(0, 100_000, 0, 10);

        using Form dialogo = Dialogos.NuevaVentana("Agregar producto");
        TableLayoutPanel campos = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(Tema.EspacioL, Tema.EspacioM, Tema.EspacioL, Tema.EspacioM)
        };
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AgregarCampo(campos, "SKU", sku);
        AgregarCampo(campos, "Nombre", nombre);
        AgregarCampo(campos, "Marca", marca);
        AgregarCampo(campos, "Categoría", categoria);
        AgregarCampo(campos, "Precio (MXN)", precio);
        AgregarCampo(campos, "Peso (kg)", peso);
        AgregarCampo(campos, "Volumen (m³)", volumen);
        AgregarCampo(campos, "Almacén inicial", almacen);
        AgregarCampo(campos, "Stock inicial", stock);
        dialogo.Controls.Add(campos);
        Control barra = Dialogos.AgregarBotones(dialogo, "Agregar").Parent!;
        Size medida = campos.GetPreferredSize(Size.Empty);
        dialogo.AutoSize = false;
        dialogo.ClientSize = new Size(Math.Max(medida.Width, 440), medida.Height + barra.GetPreferredSize(Size.Empty).Height);
        dialogo.ActiveControl = sku;

        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        if (almacen.SelectedItem is not Almacen origen)
        {
            Avisos.Error("Seleccione el almacén inicial.");
            return;
        }
        string skuNuevo = sku.Text.Trim();
        Ejecutar(() =>
        {
            Electrodomestico nuevo = new Electrodomestico(0, skuNuevo, nombre.Text.Trim(), marca.Text.Trim(), categoria.Text.Trim(),
                precio.Value, (double)peso.Value, (double)volumen.Value);
            _sistema.Catalogo.AgregarProducto(nuevo, origen.Id, (int)stock.Value);
        }, $"Producto {skuNuevo} agregado al catálogo y al índice ABB.");
    }

    private static NumericUpDown Numero(decimal minimo, decimal maximo, int decimales, decimal valor) => new NumericUpDown
    {
        Minimum = minimo,
        Maximum = maximo,
        DecimalPlaces = decimales,
        Value = valor,
        Width = 140,
        ThousandsSeparator = true,
        TextAlign = HorizontalAlignment.Right
    };

    private static void AgregarCampo(TableLayoutPanel campos, string etiqueta, Control control)
    {
        Label texto = Tema.Etiqueta(etiqueta, enLinea: true);
        texto.Margin = new Padding(0, 6, Tema.EspacioM, Tema.EspacioS);
        control.Margin = new Padding(0, 2, 0, Tema.EspacioS);
        campos.Controls.Add(texto);
        campos.Controls.Add(control);
    }

    private int Mostrar(IEnumerable<Electrodomestico> productos)
    {
        DataTable tabla = new DataTable();
        tabla.Columns.Add("SKU", typeof(string));
        tabla.Columns.Add("Nombre", typeof(string));
        tabla.Columns.Add("Marca", typeof(string));
        tabla.Columns.Add("Categoría", typeof(string));
        tabla.Columns.Add("Precio", typeof(string));
        tabla.Columns.Add("Peso kg", typeof(double));
        tabla.Columns.Add("Volumen m³", typeof(double));
        foreach (Electrodomestico e in productos)
        {
            tabla.Rows.Add(e.Sku, e.Nombre, e.Marca, e.Categoria, e.Precio.ToString("C2", Mx), e.PesoKg, e.VolumenM3);
        }
        _tabla.DataSource = tabla;
        return tabla.Rows.Count;
    }

    private void MostrarSeleccionado()
    {
        if (_sistema != null && _tabla.CurrentRow?.Cells["SKU"].Value is string sku)
        {
            Electrodomestico? producto = _sistema.Catalogo.BuscarPorSku(sku);
            if (producto != null)
            {
                MostrarProducto(producto);
            }
        }
    }

    private void MostrarProducto(Electrodomestico producto)
    {
        _detalleTitulo.Text = producto.Sku;
        System.Text.StringBuilder texto = new System.Text.StringBuilder();
        texto.AppendLine(producto.Nombre);
        texto.AppendLine($"{producto.Marca} · {producto.Categoria}");
        texto.AppendLine();
        texto.AppendLine(string.Format(Mx, "Precio vigente: {0:C2}", producto.Precio));
        texto.AppendLine(string.Format(Mx, "Peso: {0:F1} kg · Volumen: {1:F3} m³", producto.PesoKg, producto.VolumenM3));
        texto.AppendLine();
        texto.AppendLine("Existencias por almacén");
        foreach (var existencia in _sistema!.Catalogo.Existencias(producto.Sku))
        {
            string alerta = existencia.Stock <= existencia.StockMinimo ? "  ⚠ bajo el mínimo" : "";
            texto.AppendLine($"  {existencia.Almacen}: {existencia.Stock} (mín. {existencia.StockMinimo}){alerta}");
        }
        _detalle.Text = texto.ToString();
    }

    private void MostrarDetalleVacio()
    {
        _detalleTitulo.Text = "Ningún producto seleccionado";
        _detalle.Text = "Seleccione una fila del catálogo o busque un SKU para ver su precio y sus existencias.";
    }

    private void SeleccionarFila(string sku)
    {
        foreach (DataGridViewRow fila in _tabla.Rows)
        {
            if (fila.Cells["SKU"].Value as string == sku)
            {
                _tabla.CurrentCell = fila.Cells[0];
                return;
            }
        }
    }

    private Electrodomestico? ProductoSeleccionado()
    {
        string? sku = _tabla.CurrentRow?.Cells["SKU"].Value as string;
        Electrodomestico? producto = sku == null ? null : _sistema?.Catalogo.BuscarPorSku(sku);
        if (producto == null)
        {
            Avisos.Error("Seleccione un producto del catálogo.");
        }
        return producto;
    }

    private void Ejecutar(Action accion, string mensajeExito)
    {
        try
        {
            accion();
            Refrescar();
            Avisos.Exito(mensajeExito);
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    private static void AlPulsarEnter(KeyEventArgs e, Action accion)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            accion();
        }
    }

    private static void CargarCombo(ComboBox combo, IEnumerable<string> valores)
    {
        combo.Items.Clear();
        combo.Items.Add("(todas)");
        foreach (string valor in valores)
        {
            combo.Items.Add(valor);
        }
        combo.SelectedIndex = 0;
    }
}
