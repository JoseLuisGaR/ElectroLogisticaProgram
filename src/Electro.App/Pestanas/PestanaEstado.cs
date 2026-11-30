// Ruta: src/Electro.App/Pestanas/PestanaEstado.cs · Responsable: A
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>Pestaña informativa: ruta de la base y número de filas por tabla.</summary>
public sealed class PestanaEstado : UserControl, IPestanaModulo
{
    private readonly TextBox _ruta = new TextBox { ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Tema.Superficie, Width = 760 };
    private readonly Label _resumen = new Label { AutoSize = true, Font = Tema.CuerpoFuerte, Margin = new Padding(0, 8, Tema.EspacioL, 0) };
    private readonly DataGridView _tabla = Tema.Rejilla();
    private SistemaElectro? _sistema;

    public PestanaEstado()
    {
        Button actualizar = Tema.Boton("Act&ualizar", EstiloBoton.Secundario, Refrescar, "Vuelve a contar las filas de cada tabla (F5).");
        Ayudas.Asignar(_ruta, "Ruta completa del archivo SQLite; puede seleccionarla y copiarla.");
        Tarjeta tarjeta = new Tarjeta("Estado de la base de datos", "SQLite es la fuente de verdad: estas cifras se leen directamente del archivo.")
            .Con(_tabla, Tema.Fila(Tema.Etiqueta("Archivo", enLinea: true), _ruta), Tema.Fila(_resumen, actualizar));
        tarjeta.Margin = new Padding(0);
        Controls.Add(tarjeta);
    }

    public string Titulo => "Estado";

    public int Orden => 100;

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
        _ruta.Text = _sistema.RutaBaseDatos;
        try
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Tabla", typeof(string));
            datos.Columns.Add("Filas", typeof(long));
            long total = 0;
            foreach (ParClaveValor<string, long> conteo in _sistema.ConteoTablas())
            {
                datos.Rows.Add(conteo.Clave, conteo.Valor);
                total += conteo.Valor;
            }
            _tabla.DataSource = datos;
            _resumen.Text = string.Format(CultureInfo.GetCultureInfo("es-MX"), "{0} tablas · {1:N0} filas en total", datos.Rows.Count, total);
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }
}
