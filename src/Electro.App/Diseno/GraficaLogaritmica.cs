// Ruta: src/Electro.App/Diseno/GraficaLogaritmica.cs · Responsable: A
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>
/// Gráfica de líneas con ambos ejes en escala logarítmica (log-log), dibujada con GDI+ (WinForms en
/// .NET no trae control de gráficas). En log-log una curva c·n^k es una recta de pendiente k: así se
/// comparan algoritmos cuyos tiempos difieren en órdenes de magnitud (n, n log n, n²).
/// Solo presentación: recibe arreglos de números, sin dominio ni datos.
/// </summary>
public sealed class GraficaLogaritmica : Control
{
    private static readonly Color[] Paleta =
    {
        Color.FromArgb(42, 120, 214), Color.FromArgb(235, 104, 52), Color.FromArgb(122, 90, 245),
        Color.FromArgb(214, 69, 122), Color.FromArgb(27, 175, 122), Color.FromArgb(237, 161, 0)
    };

    private string[] _nombres = Array.Empty<string>();
    private double[][] _x = Array.Empty<double[]>();
    private double[][] _y = Array.Empty<double[]>();

    public GraficaLogaritmica()
    {
        DoubleBuffered = true;
        BackColor = Tema.Superficie;
        Font = Tema.FuenteNota;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TituloEjeX { get; set; } = "n (elementos, escala log)";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TituloEjeY { get; set; } = "Tiempo (ms, escala log)";

    /// <summary>Reemplaza las series: nombres[i] con puntos (x[i][k], y[i][k]). Valores ≤ 0 se omiten.</summary>
    public void EstablecerSeries(string[] nombres, double[][] x, double[][] y)
    {
        _nombres = nombres ?? throw new ArgumentNullException(nameof(nombres));
        _x = x ?? throw new ArgumentNullException(nameof(x));
        _y = y ?? throw new ArgumentNullException(nameof(y));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        if (!Rango(out double minX, out double maxX, out double minY, out double maxY))
        {
            TextRenderer.DrawText(g, "Ejecute la comparativa para ver la gráfica.", Tema.Cuerpo, ClientRectangle, Tema.TextoSecundario,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        double lx0 = Math.Floor(Math.Log10(minX)), lx1 = Math.Ceiling(Math.Log10(maxX));
        double ly0 = Math.Floor(Math.Log10(minY)), ly1 = Math.Ceiling(Math.Log10(maxY));
        if (lx1 <= lx0) lx1 = lx0 + 1;
        if (ly1 <= ly0) ly1 = ly0 + 1;

        Rectangle area = new Rectangle(70, 16, Math.Max(10, Width - 70 - 190), Math.Max(10, Height - 16 - 52));
        using Pen rejilla = new Pen(Tema.Divisor);
        using Pen menor = new Pen(Color.FromArgb(244, 246, 248));
        using Brush tinta = new SolidBrush(Tema.TextoSecundario);

        float X(double v) => area.Left + (float)((Math.Log10(v) - lx0) / (lx1 - lx0) * area.Width);
        float Y(double v) => area.Bottom - (float)((Math.Log10(v) - ly0) / (ly1 - ly0) * area.Height);

        for (double d = lx0; d <= lx1; d++)
        {
            for (int m = 2; m < 10 && d < lx1; m++)
            {
                float xm = X(m * Math.Pow(10, d));
                g.DrawLine(menor, xm, area.Top, xm, area.Bottom);
            }
            float x = X(Math.Pow(10, d));
            g.DrawLine(rejilla, x, area.Top, x, area.Bottom);
            string etiqueta = Math.Pow(10, d).ToString("N0", Tema.CulturaNumeros);
            SizeF t = g.MeasureString(etiqueta, Font);
            g.DrawString(etiqueta, Font, tinta, x - t.Width / 2, area.Bottom + 4);
        }
        for (double d = ly0; d <= ly1; d++)
        {
            for (int m = 2; m < 10 && d < ly1; m++)
            {
                float ym = Y(m * Math.Pow(10, d));
                g.DrawLine(menor, area.Left, ym, area.Right, ym);
            }
            float y = Y(Math.Pow(10, d));
            g.DrawLine(rejilla, area.Left, y, area.Right, y);
            double valor = Math.Pow(10, d);
            string etiqueta = valor >= 1 ? valor.ToString("N0", Tema.CulturaNumeros) : valor.ToString("0.####", CultureInfo.InvariantCulture);
            SizeF t = g.MeasureString(etiqueta, Font);
            g.DrawString(etiqueta, Font, tinta, area.Left - t.Width - 4, y - t.Height / 2);   // números alineados a la derecha
        }
        g.DrawString(TituloEjeX, Font, tinta, area.Left + area.Width / 2f - g.MeasureString(TituloEjeX, Font).Width / 2, area.Bottom + 24);
        g.TranslateTransform(12, area.Top + area.Height / 2f + g.MeasureString(TituloEjeY, Font).Width / 2);
        g.RotateTransform(-90);
        g.DrawString(TituloEjeY, Font, tinta, 0, 0);
        g.ResetTransform();

        for (int s = 0; s < _nombres.Length; s++)
        {
            Color color = Paleta[s % Paleta.Length];
            using Pen linea = new Pen(color, 2.2f);
            using Brush punto = new SolidBrush(color);
            PointF? anterior = null;
            for (int k = 0; k < _x[s].Length; k++)
            {
                if (_x[s][k] <= 0 || _y[s][k] <= 0)
                {
                    continue;
                }
                PointF p = new PointF(X(_x[s][k]), Y(_y[s][k]));
                if (anterior.HasValue)
                {
                    g.DrawLine(linea, anterior.Value, p);
                }
                g.FillEllipse(punto, p.X - 3.5f, p.Y - 3.5f, 7, 7);
                anterior = p;
            }
            int ly = area.Top + 4 + s * 22;
            g.FillRectangle(punto, area.Right + 16, ly + 6, 18, 4);
            TextRenderer.DrawText(g, _nombres[s], Font, new Point(area.Right + 40, ly), Tema.Texto);
        }
    }

    private bool Rango(out double minX, out double maxX, out double minY, out double maxY)
    {
        minX = minY = double.MaxValue;
        maxX = maxY = double.MinValue;
        bool hay = false;
        for (int s = 0; s < _x.Length; s++)
        {
            for (int k = 0; k < _x[s].Length; k++)
            {
                if (_x[s][k] > 0 && _y[s][k] > 0)
                {
                    hay = true;
                    minX = Math.Min(minX, _x[s][k]);
                    maxX = Math.Max(maxX, _x[s][k]);
                    minY = Math.Min(minY, _y[s][k]);
                    maxY = Math.Max(maxY, _y[s][k]);
                }
            }
        }
        return hay;
    }
}
