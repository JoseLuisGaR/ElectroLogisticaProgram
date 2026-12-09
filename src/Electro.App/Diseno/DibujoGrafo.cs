// Ruta: src/Electro.App/Diseno/DibujoGrafo.cs · Responsable: A
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>
/// Dibujo de un grafo ponderado no dirigido con GDI+: nodos en anillos concéntricos por grupo
/// (el grupo 0 al centro), aristas como líneas sin flecha con su peso a la mitad. Puede resaltar un
/// recorrido (ruta) y un subconjunto de aristas (árbol de expansión mínima).
/// Solo presentación: recibe arreglos de textos y números, sin dominio ni datos.
/// </summary>
public sealed class DibujoGrafo : Control
{
    /// <summary>Estado de una arista para el trazo.</summary>
    public const int Abierta = 0, Parcial = 1, Cerrada = 2;

    private const float RadioNodo = 28f;

    /// <summary>Ancho reservado a la leyenda cuando el control es ancho.</summary>
    private const float AnchoLeyenda = 190f;

    private static readonly Font FuenteNodo = new Font("Segoe UI Semibold", 8f);

    private static readonly Color[] ColoresGrupo =
    {
        Color.FromArgb(11, 92, 173), Color.FromArgb(122, 90, 245), Color.FromArgb(17, 135, 104)
    };

    private static readonly Color ColorRuta = Color.FromArgb(235, 104, 52);
    private static readonly Color ColorArista = Color.FromArgb(150, 160, 172);

    private readonly ToolTip _globo = new ToolTip { InitialDelay = 200, ReshowDelay = 100 };
    private string[] _codigos = Array.Empty<string>();
    private string[] _descripciones = Array.Empty<string>();
    private int[] _grupos = Array.Empty<int>();
    private string[] _nombresGrupo = Array.Empty<string>();
    private int[] _a = Array.Empty<int>();
    private int[] _b = Array.Empty<int>();
    private string[] _pesos = Array.Empty<string>();
    private int[] _estados = Array.Empty<int>();
    private bool[] _arbol = Array.Empty<bool>();
    private bool[] _aristasRuta = Array.Empty<bool>();
    private bool[] _nodosRuta = Array.Empty<bool>();
    private PointF[] _posiciones = Array.Empty<PointF>();
    private int _nodoBajoCursor = -1;
    private bool _mostrarArbol;

    public DibujoGrafo()
    {
        DoubleBuffered = true;
        BackColor = Tema.Superficie;
        Font = Tema.FuenteNota;
        SetStyle(ControlStyles.ResizeRedraw, true);
        AccessibleName = "Dibujo del grafo ponderado no dirigido";
    }

    /// <summary>Resalta en verde las aristas del árbol de expansión mínima y atenúa las demás.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool MostrarArbol
    {
        get => _mostrarArbol;
        set
        {
            _mostrarArbol = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Reemplaza el grafo. Nodo i: código, descripción (globo) y grupo (0, 1 o 2). Arista k: extremos
    /// a[k] y b[k], texto del peso y estado (<see cref="Abierta"/>, <see cref="Parcial"/> o <see cref="Cerrada"/>).
    /// </summary>
    public void Establecer(string[] codigos, string[] descripciones, int[] grupos, string[] nombresGrupo,
        int[] a, int[] b, string[] pesos, int[] estados)
    {
        _codigos = codigos ?? throw new ArgumentNullException(nameof(codigos));
        _descripciones = descripciones ?? throw new ArgumentNullException(nameof(descripciones));
        _grupos = grupos ?? throw new ArgumentNullException(nameof(grupos));
        _nombresGrupo = nombresGrupo ?? throw new ArgumentNullException(nameof(nombresGrupo));
        _a = a ?? throw new ArgumentNullException(nameof(a));
        _b = b ?? throw new ArgumentNullException(nameof(b));
        _pesos = pesos ?? throw new ArgumentNullException(nameof(pesos));
        _estados = estados ?? throw new ArgumentNullException(nameof(estados));
        _arbol = new bool[a.Length];
        _aristasRuta = new bool[a.Length];
        _nodosRuta = new bool[codigos.Length];
        Invalidate();
    }

    /// <summary>Marca las aristas del árbol de expansión mínima (se ven con <see cref="MostrarArbol"/>).</summary>
    public void MarcarArbol(bool[] enArbol)
    {
        _arbol = enArbol ?? throw new ArgumentNullException(nameof(enArbol));
        Invalidate();
    }

    /// <summary>Resalta un recorrido: aristas y nodos que toca. Arreglos vacíos quitan el resaltado.</summary>
    public void Resaltar(bool[] aristas, bool[] nodos)
    {
        _aristasRuta = aristas ?? throw new ArgumentNullException(nameof(aristas));
        _nodosRuta = nodos ?? throw new ArgumentNullException(nameof(nodos));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        if (_codigos.Length == 0)
        {
            TextRenderer.DrawText(g, "La red no tiene nodos.", Tema.Cuerpo, ClientRectangle, Tema.TextoSecundario,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        CalcularPosiciones();

        // 1) Aristas normales, 2) árbol mínimo, 3) ruta encima de todo.
        for (int k = 0; k < _a.Length; k++)
        {
            bool enArbol = _mostrarArbol && Marcada(_arbol, k);
            if (!enArbol && !Marcada(_aristasRuta, k))
            {
                DibujarArista(g, k, ColorArista, 1.6f, atenuada: _mostrarArbol);
            }
        }
        if (_mostrarArbol)
        {
            for (int k = 0; k < _a.Length; k++)
            {
                if (Marcada(_arbol, k) && !Marcada(_aristasRuta, k))
                {
                    DibujarArista(g, k, Tema.Exito, 4f, atenuada: false);
                }
            }
        }
        for (int k = 0; k < _a.Length; k++)
        {
            if (Marcada(_aristasRuta, k))
            {
                DibujarArista(g, k, ColorRuta, 5f, atenuada: false);
            }
        }
        for (int k = 0; k < _a.Length; k++)
        {
            DibujarPeso(g, k);
        }
        for (int i = 0; i < _codigos.Length; i++)
        {
            DibujarNodo(g, i);
        }
        DibujarLeyenda(g);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int nodo = NodoEn(e.Location);
        if (nodo == _nodoBajoCursor)
        {
            return;
        }
        _nodoBajoCursor = nodo;
        _globo.SetToolTip(this, nodo < 0 ? "" : _descripciones[nodo]);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _nodoBajoCursor = -1;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _globo.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>
    /// Anillos elípticos concéntricos: grupo 0 al centro, 1 en medio y 2 afuera; cada anillo reparte sus
    /// nodos a ángulos iguales. La elipse usa todo el ancho que deja la leyenda (columna izquierda).
    /// </summary>
    private void CalcularPosiciones()
    {
        _posiciones = new PointF[_codigos.Length];
        float leyenda = Width > 700 ? AnchoLeyenda : 0;
        float margen = RadioNodo + 10;
        PointF centro = new PointF(leyenda + (Width - leyenda) / 2f, Height / 2f + (leyenda > 0 ? 0 : 60));
        float radioX = Math.Max(40, (Width - leyenda) / 2f - margen);
        float radioY = Math.Max(40, Height / 2f - margen - (leyenda > 0 ? 0 : 60));
        float[] proporcion = { 0.30f, 0.62f, 0.97f };
        double[] inicio = { Math.PI, -Math.PI / 2, -Math.PI / 2 };
        for (int grupo = 0; grupo < 3; grupo++)
        {
            int total = 0;
            for (int i = 0; i < _grupos.Length; i++)
            {
                if (Grupo(i) == grupo)
                {
                    total++;
                }
            }
            if (total == 0)
            {
                continue;
            }
            double paso = 2 * Math.PI / total;
            double desfase = inicio[grupo] + (grupo == 2 ? paso / 2 : 0);
            float escala = total == 1 && grupo == 0 ? 0 : proporcion[grupo];
            int n = 0;
            for (int i = 0; i < _grupos.Length; i++)
            {
                if (Grupo(i) != grupo)
                {
                    continue;
                }
                double angulo = desfase + paso * n++;
                _posiciones[i] = new PointF(centro.X + escala * radioX * (float)Math.Cos(angulo), centro.Y + escala * radioY * (float)Math.Sin(angulo));
            }
        }
    }

    private void DibujarArista(Graphics g, int k, Color color, float grosor, bool atenuada)
    {
        Color trazo = _estados[k] == Cerrada ? Tema.Peligro : color;
        if (atenuada)
        {
            trazo = Color.FromArgb(70, trazo);
        }
        using Pen pluma = new Pen(trazo, grosor);
        if (_estados[k] != Abierta)
        {
            pluma.DashStyle = _estados[k] == Cerrada ? DashStyle.Dash : DashStyle.DashDot;
        }
        g.DrawLine(pluma, _posiciones[_a[k]], _posiciones[_b[k]]);
    }

    private void DibujarPeso(Graphics g, int k)
    {
        PointF p = _posiciones[_a[k]], q = _posiciones[_b[k]];
        PointF medio = new PointF((p.X + q.X) / 2, (p.Y + q.Y) / 2);
        SizeF tam = g.MeasureString(_pesos[k], Font);
        RectangleF caja = new RectangleF(medio.X - tam.Width / 2 - 2, medio.Y - tam.Height / 2, tam.Width + 4, tam.Height);
        bool destacada = Marcada(_aristasRuta, k) || (_mostrarArbol && Marcada(_arbol, k));
        Color tinta = Marcada(_aristasRuta, k) ? ColorRuta : _mostrarArbol && Marcada(_arbol, k) ? Tema.Exito
            : _estados[k] == Cerrada ? Tema.Peligro : Tema.TextoSecundario;
        using Brush fondo = new SolidBrush(Color.FromArgb(235, Tema.Superficie));
        using Pen borde = new Pen(destacada ? tinta : Tema.Divisor);
        using Brush texto = new SolidBrush(tinta);
        g.FillRectangle(fondo, caja);
        g.DrawRectangle(borde, caja.X, caja.Y, caja.Width, caja.Height);
        g.DrawString(_pesos[k], destacada ? Tema.CuerpoFuerte : Font, texto, caja.X + 2, caja.Y);
    }

    private void DibujarNodo(Graphics g, int i)
    {
        PointF p = _posiciones[i];
        Color color = ColoresGrupo[Grupo(i)];
        float r = i == _nodoBajoCursor ? RadioNodo + 3 : RadioNodo;
        if (i < _nodosRuta.Length && _nodosRuta[i])
        {
            using Brush halo = new SolidBrush(Color.FromArgb(90, ColorRuta));
            g.FillEllipse(halo, p.X - r - 6, p.Y - r - 6, 2 * (r + 6), 2 * (r + 6));
        }
        using Brush relleno = new SolidBrush(color);
        using Pen contorno = new Pen(Color.White, 2f);
        g.FillEllipse(relleno, p.X - r, p.Y - r, 2 * r, 2 * r);
        g.DrawEllipse(contorno, p.X - r, p.Y - r, 2 * r, 2 * r);
        TextRenderer.DrawText(g, _codigos[i], FuenteNodo, Rectangle.Round(new RectangleF(p.X - r - 20, p.Y - 9, 2 * r + 40, 18)), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void DibujarLeyenda(Graphics g)
    {
        int y = 8;
        for (int grupo = 0; grupo < _nombresGrupo.Length && grupo < ColoresGrupo.Length; grupo++)
        {
            using Brush b = new SolidBrush(ColoresGrupo[grupo]);
            g.FillEllipse(b, 10, y + 3, 12, 12);
            TextRenderer.DrawText(g, _nombresGrupo[grupo], Font, new Point(28, y), Tema.Texto);
            y += 20;
        }
        Linea(g, ref y, ColorArista, DashStyle.Solid, "Tramo abierto (peso al centro)");
        Linea(g, ref y, ColorArista, DashStyle.DashDot, "Abierto en un solo sentido");
        Linea(g, ref y, Tema.Peligro, DashStyle.Dash, "Cerrado");
        Linea(g, ref y, ColorRuta, DashStyle.Solid, "Ruta seleccionada");
        if (_mostrarArbol)
        {
            Linea(g, ref y, Tema.Exito, DashStyle.Solid, "Árbol de expansión mínima");
        }
    }

    private void Linea(Graphics g, ref int y, Color color, DashStyle estilo, string texto)
    {
        using Pen pluma = new Pen(color, 3f) { DashStyle = estilo };
        g.DrawLine(pluma, 8, y + 9, 24, y + 9);
        TextRenderer.DrawText(g, texto, Font, new Point(28, y), Tema.Texto);
        y += 20;
    }

    private int NodoEn(Point punto)
    {
        for (int i = 0; i < _posiciones.Length; i++)
        {
            float dx = punto.X - _posiciones[i].X, dy = punto.Y - _posiciones[i].Y;
            if (dx * dx + dy * dy <= RadioNodo * RadioNodo)
            {
                return i;
            }
        }
        return -1;
    }

    private int Grupo(int i) => Math.Clamp(_grupos[i], 0, 2);

    private static bool Marcada(bool[] marcas, int k) => k < marcas.Length && marcas[k];
}
