// Ruta: src/Electro.App/Diseno/Conversacion.cs · Responsable: C
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>
/// Burbuja de un mensaje del chat: las del usuario a la derecha en el color primario y las del
/// asistente a la izquierda en gris claro (convención de las apps de mensajería, fácil de reconocer).
/// </summary>
public sealed class Burbuja : Control
{
    private const int Relleno = 12;
    private const int Radio = 12;
    private static readonly Color FondoAsistente = Color.FromArgb(238, 242, 246);
    private readonly bool _deUsuario;
    private readonly string _hora;

    /// <summary>Crea la burbuja con su texto.</summary>
    public Burbuja(string texto, bool deUsuario, DateTime hora)
    {
        Text = texto;
        _deUsuario = deUsuario;
        _hora = hora.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        Font = Tema.Cuerpo;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = (deUsuario ? "Usted: " : "Asistente: ") + texto;
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Copiar texto", null, (_, _) => Clipboard.SetText(Text));
        ContextMenuStrip = menu;
    }

    /// <summary>Mensaje del usuario (true) o del asistente (false).</summary>
    public bool DeUsuario => _deUsuario;

    /// <summary>Ajusta el tamaño al texto con el ancho máximo dado.</summary>
    public void Ajustar(int anchoMaximo)
    {
        TextFormatFlags formato = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
        Size texto = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(60, anchoMaximo - 2 * Relleno), int.MaxValue), formato);
        Size hora = TextRenderer.MeasureText(_hora, Tema.FuenteNota);
        Size = new Size(Math.Max(texto.Width, hora.Width) + 2 * Relleno + 2, texto.Height + hora.Height + 2 * Relleno - 2);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Tema.Superficie);
        Color fondo = _deUsuario ? Tema.Primario : FondoAsistente;
        Color texto = _deUsuario ? Color.White : Tema.Texto;
        using (GraphicsPath forma = Redondeado(new Rectangle(0, 0, Width - 1, Height - 1), Radio))
        using (SolidBrush brocha = new SolidBrush(fondo))
        {
            g.FillPath(brocha, forma);
        }
        Size hora = TextRenderer.MeasureText(_hora, Tema.FuenteNota);
        Rectangle area = new Rectangle(Relleno, Relleno - 2, Width - 2 * Relleno, Height - 2 * Relleno - hora.Height + 4);
        TextRenderer.DrawText(g, Text, Font, area, texto, TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, _hora, Tema.FuenteNota, new Point(Width - Relleno - hora.Width, Height - Relleno - hora.Height + 6),
            _deUsuario ? Color.FromArgb(220, 232, 247) : Tema.TextoSecundario);
    }

    private static GraphicsPath Redondeado(Rectangle r, int radio)
    {
        int d = radio * 2;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>
/// Lista vertical de mensajes con desplazamiento. Coloca cada elemento: burbujas del usuario a la
/// derecha, del asistente a la izquierda y filas de botones a lo ancho; baja sola al último mensaje.
/// </summary>
public sealed class ConversacionVista : Panel
{
    private const int Separacion = 8;

    /// <summary>Crea la vista.</summary>
    public ConversacionVista()
    {
        AutoScroll = true;
        BackColor = Tema.Superficie;
        Padding = new Padding(Tema.EspacioM, Tema.EspacioM, Tema.EspacioM, Tema.EspacioS);
        DoubleBuffered = true;
    }

    /// <summary>Agrega un elemento al final y desplaza hasta él.</summary>
    public void Agregar(Control elemento)
    {
        Controls.Add(elemento);
        Reacomodar();
        ScrollControlIntoView(elemento);
        AutoScrollPosition = new Point(0, DisplayRectangle.Height);
    }

    /// <summary>Quita todos los mensajes.</summary>
    public void Limpiar()
    {
        while (Controls.Count > 0)
        {
            Control c = Controls[0];
            Controls.RemoveAt(0);
            c.Dispose();
        }
        AutoScrollPosition = Point.Empty;
    }

    /// <summary>Quita los botones de sugerencias anteriores para que solo valgan las del último mensaje.</summary>
    public void QuitarSugerencias()
    {
        for (int i = Controls.Count - 1; i >= 0; i--)
        {
            if (Controls[i] is FlowLayoutPanel fila && fila.Tag as string == "sugerencias")
            {
                Controls.RemoveAt(i);
                fila.Dispose();
            }
        }
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        Reacomodar();
    }

    private void Reacomodar()
    {
        int ancho = ClientSize.Width - Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
        if (ancho <= 0)
        {
            return;
        }
        SuspendLayout();
        int y = Padding.Top + AutoScrollPosition.Y;
        foreach (Control c in Controls)
        {
            if (c is Burbuja b)
            {
                b.Ajustar((int)(ancho * (b.DeUsuario ? 0.8 : 0.94)));
                b.Location = new Point(b.DeUsuario ? Padding.Left + ancho - b.Width : Padding.Left, y);
            }
            else
            {
                c.MaximumSize = new Size(ancho, 0);
                c.Width = ancho;
                c.Location = new Point(Padding.Left, y);
                if (c is FlowLayoutPanel fila)
                {
                    c.Height = fila.GetPreferredSize(new Size(ancho, 0)).Height;
                }
            }
            y += c.Height + Separacion;
        }
        ResumeLayout();
    }
}
