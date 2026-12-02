// Ruta: src/Electro.App/Diseno/Componentes.cs · Responsable: A
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>Descripciones emergentes compartidas (ayuda contextual, heurística 10 de Nielsen).</summary>
public static class Ayudas
{
    private static readonly ToolTip Globo = new ToolTip { AutoPopDelay = 12000, InitialDelay = 400, ReshowDelay = 100 };

    /// <summary>Muestra <paramref name="texto"/> al dejar el puntero sobre el control.</summary>
    public static void Asignar(Control control, string texto) => Globo.SetToolTip(control, texto);
}

/// <summary>
/// Tarjeta: superficie blanca con borde, título y descripción opcional. Agrupa visualmente lo que
/// pertenece a una misma tarea (ley de región común de la Gestalt) en lugar de los GroupBox del sistema.
/// </summary>
public sealed class Tarjeta : Panel
{
    /// <summary>Crea la tarjeta; los controles se agregan a <see cref="Cuerpo"/>.</summary>
    public Tarjeta(string titulo, string? descripcion = null)
    {
        BackColor = Tema.Superficie;
        Dock = DockStyle.Fill;
        Padding = new Padding(Tema.EspacioM, 12, Tema.EspacioM, Tema.EspacioM);
        Margin = new Padding(0, 0, Tema.EspacioM, Tema.EspacioM);
        DoubleBuffered = true;

        Cuerpo = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie };
        Controls.Add(Cuerpo);
        if (descripcion != null)
        {
            Label nota = Tema.Nota(descripcion);
            nota.Dock = DockStyle.Top;
            nota.AutoSize = false;
            nota.Height = 22;
            nota.AutoEllipsis = true;
            Controls.Add(nota);
        }
        Controls.Add(new Label
        {
            Text = titulo,
            Font = Tema.TituloSeccion,
            ForeColor = Tema.Texto,
            Dock = DockStyle.Top,
            Height = 28,
            AutoEllipsis = true
        });
    }

    /// <summary>Contenedor donde van los controles de la tarjeta.</summary>
    public Panel Cuerpo { get; }

    /// <summary>
    /// Coloca un control que llena el espacio restante y, encima de él, barras en el orden dado
    /// (la primera queda más arriba).
    /// </summary>
    public Tarjeta Con(Control relleno, params Control[] barrasSuperiores)
    {
        relleno.Dock = DockStyle.Fill;
        Cuerpo.Controls.Add(relleno);
        for (int i = barrasSuperiores.Length - 1; i >= 0; i--)
        {
            barrasSuperiores[i].Dock = DockStyle.Top;
            Cuerpo.Controls.Add(barrasSuperiores[i]);
        }
        return this;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using Pen pluma = new Pen(Tema.Divisor);
        e.Graphics.DrawRectangle(pluma, 0, 0, Width - 1, Height - 1);
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        Invalidate();
    }
}

/// <summary>Tipo de un aviso en la franja de mensajes.</summary>
public enum TipoAviso
{
    /// <summary>La operación terminó bien.</summary>
    Exito,

    /// <summary>Dato informativo.</summary>
    Info,

    /// <summary>La operación no se hizo; el mensaje dice por qué.</summary>
    Error
}

/// <summary>
/// Canal de avisos no modales: las pestañas publican y la ventana principal los muestra en una franja
/// de color con icono y texto (el color nunca es la única señal). Evita interrumpir con ventanas
/// emergentes cada confirmación (heurísticas 1 y 9 de Nielsen).
/// </summary>
public static class Avisos
{
    /// <summary>Se dispara con cada aviso publicado.</summary>
    public static event Action<string, TipoAviso>? Publicado;

    /// <summary>Confirma que una operación se completó.</summary>
    public static void Exito(string mensaje) => Publicado?.Invoke(mensaje, TipoAviso.Exito);

    /// <summary>Muestra un dato informativo.</summary>
    public static void Info(string mensaje) => Publicado?.Invoke(mensaje, TipoAviso.Info);

    /// <summary>Explica por qué una operación no se hizo.</summary>
    public static void Error(string mensaje) => Publicado?.Invoke(mensaje, TipoAviso.Error);
}

/// <summary>
/// Botón de la barra de navegación: texto sobre la cabecera y una barra inferior de acento en la
/// sección activa. Es un Button real, así que se enfoca y se activa con el teclado.
/// </summary>
public sealed class BotonNavegacion : Button
{
    private bool _activo;
    private bool _encima;

    /// <summary>Crea el botón con su texto.</summary>
    public BotonNavegacion(string texto)
    {
        Text = texto;
        Font = Tema.Navegacion;
        Height = 42;
        Margin = new Padding(0, 0, Tema.EspacioXs, 0);
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Width = TextRenderer.MeasureText(texto, Font).Width + 2 * Tema.EspacioM;
    }

    /// <summary>Indica si es la sección visible.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activo
    {
        get => _activo;
        set
        {
            _activo = value;
            AccessibleDescription = value ? "Sección actual" : null;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(EventArgs e)
    {
        _encima = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        _encima = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        Color fondo = _encima && !_activo ? Color.FromArgb(31, 56, 88) : Tema.Cabecera;
        g.Clear(fondo);
        Color texto = _activo ? Color.White : Tema.CabeceraTexto;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height - 4), texto,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (_activo)
        {
            using SolidBrush acento = new SolidBrush(Tema.Acento);
            g.FillRectangle(acento, Tema.EspacioS, Height - 4, Width - 2 * Tema.EspacioS, 4);
        }
        if (Focused && ShowFocusCues)
        {
            using Pen foco = new Pen(Color.White, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
            g.DrawRectangle(foco, 3, 3, Width - 7, Height - 11);
        }
    }
}
