// Ruta: src/Electro.App/Diseno/Dialogos.cs · Responsable: A
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>
/// Ventanas de captura con el estilo de la aplicación. Todas tienen «Cancelar» (salida de emergencia,
/// heurística 3 de Nielsen): al cancelar devuelven null y la operación no se ejecuta.
/// </summary>
public static class Dialogos
{
    /// <summary>Pide un texto; devuelve null si se cancela o se deja vacío.</summary>
    public static string? PedirTexto(IWin32Window dueno, string titulo, string etiqueta, string porOmision, string? ayuda = null)
    {
        TextBox caja = new TextBox { Text = porOmision, Width = 360 };
        using Form dialogo = Crear(titulo, etiqueta, caja, ayuda);
        caja.SelectAll();
        return dialogo.ShowDialog(dueno) == DialogResult.OK && !string.IsNullOrWhiteSpace(caja.Text) ? caja.Text.Trim() : null;
    }

    /// <summary>Pide un número dentro de un rango; devuelve null si se cancela.</summary>
    public static decimal? PedirNumero(IWin32Window dueno, string titulo, string etiqueta, decimal valor,
        decimal minimo, decimal maximo, int decimales, string? ayuda = null)
    {
        NumericUpDown numero = new NumericUpDown
        {
            Minimum = minimo,
            Maximum = maximo,
            DecimalPlaces = decimales,
            ThousandsSeparator = true,
            Value = Math.Clamp(valor, minimo, maximo),
            Width = 180,
            TextAlign = HorizontalAlignment.Right
        };
        using Form dialogo = Crear(titulo, etiqueta, numero, ayuda);
        numero.Select(0, numero.Text.Length);
        return dialogo.ShowDialog(dueno) == DialogResult.OK ? numero.Value : null;
    }

    /// <summary>Ventana con un campo, botones Aceptar (Enter) y Cancelar (Esc).</summary>
    private static Form Crear(string titulo, string etiqueta, Control campo, string? ayuda)
    {
        Form dialogo = NuevaVentana(titulo);
        FlowLayoutPanel contenido = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(Tema.EspacioL, Tema.EspacioM, Tema.EspacioL, Tema.EspacioM),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        contenido.Controls.Add(Tema.Etiqueta(etiqueta));
        campo.Margin = new Padding(0, 0, 0, Tema.EspacioXs);
        contenido.Controls.Add(campo);
        if (ayuda != null)
        {
            contenido.Controls.Add(Tema.Nota(ayuda, 380));
        }
        dialogo.Controls.Add(contenido);
        AgregarBotones(dialogo, "Aceptar");
        dialogo.ActiveControl = campo;
        return dialogo;
    }

    /// <summary>Ventana modal vacía con fondo, fuente y bordes estándar.</summary>
    public static Form NuevaVentana(string titulo) => new Form
    {
        Text = titulo,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(440, 0),
        FormBorderStyle = FormBorderStyle.FixedDialog,
        StartPosition = FormStartPosition.CenterParent,
        MinimizeBox = false,
        MaximizeBox = false,
        ShowInTaskbar = false,
        BackColor = Tema.Superficie,
        Font = Tema.Cuerpo
    };

    /// <summary>
    /// Barra inferior con la acción principal a la derecha y Cancelar a su izquierda, como en los
    /// cuadros de diálogo de Windows. Enter acepta y Esc cancela.
    /// </summary>
    public static Button AgregarBotones(Form dialogo, string textoAceptar)
    {
        FlowLayoutPanel barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(Tema.EspacioL, Tema.EspacioM, Tema.EspacioL - Tema.EspacioS, Tema.EspacioM),
            BackColor = Tema.Fondo
        };
        Button aceptar = Tema.Boton(textoAceptar, EstiloBoton.Primario, () => { });
        aceptar.DialogResult = DialogResult.OK;
        Button cancelar = Tema.Boton("Cancelar", EstiloBoton.Secundario, () => { });
        cancelar.DialogResult = DialogResult.Cancel;
        barra.Controls.Add(aceptar);
        barra.Controls.Add(cancelar);
        dialogo.Controls.Add(barra);
        dialogo.AcceptButton = aceptar;
        dialogo.CancelButton = cancelar;
        return aceptar;
    }
}
