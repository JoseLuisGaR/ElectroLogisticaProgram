// Ruta: src/Electro.App/Pestanas/PestanaAuditoria.cs · Responsable: B
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Auditoria;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Auditoría: la pila de eventos del sistema vista del tope (lo más reciente) al fondo, con filtro
/// por área y opción de ver solo los intentos rechazados.
/// </summary>
public sealed class PestanaAuditoria : UserControl, IPestanaModulo
{
    private const string Todas = "Todas";

    private readonly DataGridView _eventos = Tema.Rejilla();
    private readonly ComboBox _categoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly CheckBox _soloRechazados = new CheckBox { Text = "Solo rechazados", AutoSize = true, Margin = new Padding(0, 6, 12, 0) };
    private readonly Label _resumen = new Label { AutoSize = true, Font = Tema.CuerpoFuerte, Margin = new Padding(0, 8, Tema.EspacioL, 0) };
    private SistemaElectro? _sistema;

    public PestanaAuditoria()
    {
        _categoria.Items.Add(Todas);
        foreach (CategoriaAuditoria c in Enum.GetValues<CategoriaAuditoria>())
        {
            _categoria.Items.Add(c);
        }
        _categoria.SelectedIndex = 0;
        _categoria.SelectedIndexChanged += (_, _) => Refrescar();
        _soloRechazados.CheckedChanged += (_, _) => Refrescar();
        _eventos.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle != null && _eventos.Rows[e.RowIndex].Cells["Resultado"].Value as string == nameof(ResultadoAuditoria.Rechazada))
            {
                e.CellStyle.ForeColor = Tema.Peligro;
            }
        };
        Button actualizar = Tema.Boton("Act&ualizar", EstiloBoton.Secundario, Refrescar);
        Tarjeta tarjeta = new Tarjeta("Pila de auditoría",
                "LIFO: la fila 1 es el tope (último evento). Solo se apila: deshacer también queda registrado como evento nuevo.")
            .Con(_eventos, Tema.Fila(Tema.Etiqueta("Área", enLinea: true), _categoria, _soloRechazados, actualizar, _resumen));
        tarjeta.Margin = new Padding(0);
        Controls.Add(tarjeta);
    }

    public string Titulo => "Auditoría";

    public int Orden => 90;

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
        CategoriaAuditoria? categoria = _categoria.SelectedItem is CategoriaAuditoria c ? c : null;
        DataTable tabla = new DataTable();
        tabla.Columns.Add("#", typeof(int));
        tabla.Columns.Add("Secuencia", typeof(long));
        tabla.Columns.Add("Fecha", typeof(string));
        tabla.Columns.Add("Área", typeof(string));
        tabla.Columns.Add("Acción", typeof(string));
        tabla.Columns.Add("Detalle", typeof(string));
        tabla.Columns.Add("Resultado", typeof(string));
        int posicion = 0;
        foreach (EventoAuditoria e in _sistema.Auditoria.Filtrar(categoria, _soloRechazados.Checked))
        {
            tabla.Rows.Add(++posicion, e.Secuencia, e.Fecha.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                e.Categoria.ToString(), e.Accion, e.Detalle, e.Resultado.ToString());
        }
        _eventos.DataSource = tabla;
        EventoAuditoria? tope = _sistema.Auditoria.Ultimo();
        _resumen.Text = $"{posicion} de {_sistema.Auditoria.Cantidad} evento(s) · tope: {(tope == null ? "—" : tope.Accion)}";
    }
}
