// Ruta: src/Electro.App/Diseno/Tema.cs · Responsable: A
using System;
using System.Globalization;
using System.Drawing;
using System.Windows.Forms;

namespace Electro.App.Diseno;

/// <summary>Variante visual de un botón según la importancia de su acción.</summary>
public enum EstiloBoton
{
    /// <summary>Acción principal de la sección (una por bloque): relleno de color.</summary>
    Primario,

    /// <summary>Acción secundaria: fondo blanco con borde gris.</summary>
    Secundario,

    /// <summary>Acción que borra, cancela o cierra algo: texto y borde rojos.</summary>
    Peligro
}

/// <summary>
/// Sistema de diseño de la aplicación: una sola fuente de colores, tipografía y espaciado.
/// </summary>
/// <remarks>
/// Reglas aplicadas (ver docs/diseno/Guia_Diseno_UI.md):
/// <list type="bullet">
/// <item>Consistencia (Nielsen, heurística 4): todas las pestañas toman colores, fuentes y medidas de aquí.</item>
/// <item>Contraste WCAG 2.2 AA: texto ≥ 4.5:1 y bordes o indicadores ≥ 3:1 sobre su fondo.</item>
/// <item>Una sola familia tipográfica (Segoe UI, la fuente de Windows) con jerarquía por tamaño y peso.</item>
/// <item>Espaciado en múltiplos de 4 px para agrupar elementos relacionados.</item>
/// </list>
/// </remarks>
public static class Tema
{
    // ── Colores (el comentario indica el contraste medido contra su fondo habitual) ──
    /// <summary>Fondo general de la ventana.</summary>
    public static readonly Color Fondo = Color.FromArgb(243, 245, 248);

    /// <summary>Fondo de tarjetas, tablas y campos.</summary>
    public static readonly Color Superficie = Color.White;

    /// <summary>Contorno de botones secundarios (3.2:1 sobre blanco: identifica el control, WCAG 1.4.11).</summary>
    public static readonly Color Borde = Color.FromArgb(134, 145, 157);

    /// <summary>Líneas divisorias suaves dentro de tablas (decorativas, no transmiten información).</summary>
    public static readonly Color Divisor = Color.FromArgb(228, 232, 237);

    /// <summary>Texto principal (14.8:1 sobre blanco).</summary>
    public static readonly Color Texto = Color.FromArgb(31, 41, 51);

    /// <summary>Texto secundario: descripciones y ayudas (5.8:1 sobre blanco, 5.3:1 sobre el fondo).</summary>
    public static readonly Color TextoSecundario = Color.FromArgb(91, 103, 117);

    /// <summary>Color de marca y de la acción principal (6.7:1 con texto blanco).</summary>
    public static readonly Color Primario = Color.FromArgb(11, 92, 173);

    /// <summary>Primario al pasar el puntero (9.1:1 con texto blanco).</summary>
    public static readonly Color PrimarioOscuro = Color.FromArgb(8, 72, 138);

    /// <summary>Fondo tenue del color primario (hover de botones secundarios).</summary>
    public static readonly Color PrimarioSuave = Color.FromArgb(227, 238, 249);

    /// <summary>Encabezado de la ventana (texto blanco: 15.3:1).</summary>
    public static readonly Color Cabecera = Color.FromArgb(18, 38, 63);

    /// <summary>Texto atenuado sobre la cabecera (10.4:1).</summary>
    public static readonly Color CabeceraTexto = Color.FromArgb(201, 214, 230);

    /// <summary>Indicador de la sección activa sobre la cabecera (6.4:1).</summary>
    public static readonly Color Acento = Color.FromArgb(94, 172, 255);

    /// <summary>Éxito: texto 6.3:1 sobre <see cref="ExitoSuave"/>.</summary>
    public static readonly Color Exito = Color.FromArgb(22, 101, 52);

    /// <summary>Fondo de avisos de éxito.</summary>
    public static readonly Color ExitoSuave = Color.FromArgb(230, 245, 235);

    /// <summary>Error o acción destructiva: 6.6:1 sobre blanco, 5.8:1 sobre <see cref="PeligroSuave"/>.</summary>
    public static readonly Color Peligro = Color.FromArgb(180, 35, 24);

    /// <summary>Fondo de avisos de error.</summary>
    public static readonly Color PeligroSuave = Color.FromArgb(253, 236, 234);

    /// <summary>Información neutra: texto sobre <see cref="PrimarioSuave"/> (6.9:1).</summary>
    public static readonly Color Info = Color.FromArgb(11, 80, 150);

    // ── Tipografía: una familia, jerarquía por tamaño y peso ──
    /// <summary>Texto del cuerpo (10 pt ≈ 13 px a 96 ppp).</summary>
    public static readonly Font Cuerpo = new Font("Segoe UI", 10f);

    /// <summary>Texto en negrita del cuerpo (totales, valores destacados).</summary>
    public static readonly Font CuerpoFuerte = new Font("Segoe UI Semibold", 10f);

    /// <summary>Ayudas y descripciones.</summary>
    public static readonly Font FuenteNota = new Font("Segoe UI", 9f);

    /// <summary>Título de una tarjeta.</summary>
    public static readonly Font TituloSeccion = new Font("Segoe UI Semibold", 11.5f);

    /// <summary>Nombre de la aplicación en la cabecera.</summary>
    public static readonly Font TituloApp = new Font("Segoe UI Semibold", 16f);

    /// <summary>Texto de las secciones de navegación.</summary>
    public static readonly Font Navegacion = new Font("Segoe UI Semibold", 10.5f);

    /// <summary>Salidas de texto alineadas en columnas (trazas y hojas de ruta).</summary>
    public static readonly Font Monoespaciada = new Font("Consolas", 10f);

    // ── Espaciado (múltiplos de 4 px) ──
    /// <summary>Separación mínima: entre una etiqueta y su campo.</summary>
    public const int EspacioXs = 4;

    /// <summary>Separación entre controles de una misma fila.</summary>
    public const int EspacioS = 8;

    /// <summary>Margen interior de tarjetas y separación entre tarjetas.</summary>
    public const int EspacioM = 16;

    /// <summary>Separación entre grupos distintos dentro de una tarjeta.</summary>
    public const int EspacioL = 24;

    /// <summary>Alto mínimo de botones y campos: objetivo cómodo para el puntero.</summary>
    public const int AltoControl = 34;

    /// <summary>Se llama una vez, antes de crear cualquier ventana.</summary>
    public static void ConfigurarAplicacion()
    {
        Application.SetDefaultFont(Cuerpo);
    }

    /// <summary>Crea un botón con el estilo indicado; el texto puede llevar «&amp;» para el atajo Alt.</summary>
    public static Button Boton(string texto, EstiloBoton estilo, Action accion, string? ayuda = null)
    {
        Button boton = new Button
        {
            Text = texto,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, AltoControl),
            Padding = new Padding(EspacioS, 0, EspacioS, 0),
            Margin = new Padding(0, 0, EspacioS, 0),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        AplicarEstilo(boton, estilo);
        boton.Click += (_, _) => accion();
        if (ayuda != null)
        {
            Ayudas.Asignar(boton, ayuda);
        }
        return boton;
    }

    /// <summary>Colores de un botón; el foco del teclado engrosa el borde (indicador visible).</summary>
    public static void AplicarEstilo(Button boton, EstiloBoton estilo)
    {
        Color fondo, texto, borde, hover;
        switch (estilo)
        {
            case EstiloBoton.Primario:
                fondo = Primario; texto = Color.White; borde = Primario; hover = PrimarioOscuro;
                boton.Font = CuerpoFuerte;
                break;
            case EstiloBoton.Peligro:
                fondo = Superficie; texto = Peligro; borde = Peligro; hover = PeligroSuave;
                break;
            default:
                fondo = Superficie; texto = Texto; borde = Borde; hover = PrimarioSuave;
                break;
        }
        boton.BackColor = fondo;
        boton.ForeColor = texto;
        boton.FlatAppearance.BorderColor = borde;
        boton.FlatAppearance.BorderSize = 1;
        boton.FlatAppearance.MouseOverBackColor = hover;
        boton.FlatAppearance.MouseDownBackColor = hover;
        boton.GotFocus += (_, _) =>
        {
            boton.FlatAppearance.BorderSize = 2;
            boton.FlatAppearance.BorderColor = Cabecera;
        };
        boton.LostFocus += (_, _) =>
        {
            boton.FlatAppearance.BorderSize = 1;
            boton.FlatAppearance.BorderColor = borde;
        };
    }

    /// <summary>Etiqueta de un campo (va antes del control que describe).</summary>
    public static Label Etiqueta(string texto, bool enLinea = false) => new Label
    {
        Text = texto,
        AutoSize = true,
        ForeColor = Texto,
        Margin = enLinea ? new Padding(0, 8, EspacioXs, 0) : new Padding(0, EspacioS, 0, EspacioXs)
    };

    /// <summary>Texto de ayuda en gris, más pequeño.</summary>
    public static Label Nota(string texto, int anchoMaximo = 0) => new Label
    {
        Text = texto,
        AutoSize = true,
        ForeColor = TextoSecundario,
        Font = FuenteNota,
        MaximumSize = new Size(anchoMaximo, 0),
        Margin = new Padding(0, EspacioXs, 0, EspacioXs)
    };

    /// <summary>Fila horizontal de controles con separación uniforme; los controles se centran verticalmente.</summary>
    public static FlowLayoutPanel Fila(params Control[] controles)
    {
        FlowLayoutPanel fila = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Dock = DockStyle.Top,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, EspacioS)
        };
        foreach (Control control in controles)
        {
            if (control is not Button && control is not Label)
            {
                control.Margin = new Padding(0, 4, EspacioS, 0);
            }
            fila.Controls.Add(control);
        }
        return fila;
    }

    /// <summary>Espacio flexible de ancho fijo para separar grupos dentro de una fila.</summary>
    public static Control Separador(int ancho = EspacioL) => new Panel { Width = ancho, Height = 1, Margin = new Padding(0) };

    /// <summary>Crea una rejilla de solo lectura con el estilo de la aplicación.</summary>
    public static DataGridView Rejilla()
    {
        DataGridView rejilla = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false
        };
        EstilizarRejilla(rejilla);
        return rejilla;
    }

    /// <summary>
    /// Tabla limpia: sin bordes 3D, encabezado diferenciado, filas alternas, números alineados a la
    /// derecha (para compararlos por columna) y selección con el color primario.
    /// </summary>
    public static void EstilizarRejilla(DataGridView rejilla)
    {
        rejilla.BorderStyle = BorderStyle.None;
        rejilla.BackgroundColor = Superficie;
        rejilla.GridColor = Divisor;
        rejilla.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        rejilla.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        rejilla.EnableHeadersVisualStyles = false;
        rejilla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        rejilla.ColumnHeadersHeight = 36;
        rejilla.RowTemplate.Height = 30;

        DataGridViewCellStyle encabezado = rejilla.ColumnHeadersDefaultCellStyle;
        encabezado.BackColor = Color.FromArgb(234, 238, 243);
        encabezado.ForeColor = Texto;
        encabezado.Font = CuerpoFuerte;
        encabezado.SelectionBackColor = encabezado.BackColor;
        encabezado.SelectionForeColor = Texto;
        encabezado.Padding = new Padding(EspacioS, 0, EspacioS, 0);
        encabezado.WrapMode = DataGridViewTriState.False;

        DataGridViewCellStyle celda = rejilla.DefaultCellStyle;
        celda.BackColor = Superficie;
        celda.ForeColor = Texto;
        celda.SelectionBackColor = Primario;
        celda.SelectionForeColor = Color.White;
        celda.Padding = new Padding(6, 0, 6, 0);
        rejilla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

        rejilla.DataBindingComplete += (_, _) => AjustarColumnas(rejilla);
        rejilla.HandleCreated += (_, _) => rejilla.BeginInvoke(() => FijarAnchosMinimos(rejilla));
    }

    private static void AjustarColumnas(DataGridView rejilla)
    {
        foreach (DataGridViewColumn columna in rejilla.Columns)
        {
            string nombre = columna.Name;
            bool esNumero = columna.ValueType == typeof(int) || columna.ValueType == typeof(long)
                || columna.ValueType == typeof(double) || columna.ValueType == typeof(decimal)
                || nombre.StartsWith("Total", StringComparison.Ordinal) || nombre.StartsWith("Precio", StringComparison.Ordinal)
                || nombre.StartsWith("Volumen", StringComparison.Ordinal) || nombre.StartsWith("Peso", StringComparison.Ordinal)
                || nombre.StartsWith("Ocupación", StringComparison.Ordinal) || nombre == "Distancia"
                || nombre.StartsWith("Capacidad", StringComparison.Ordinal) || nombre.StartsWith("Libre", StringComparison.Ordinal)
                || nombre.StartsWith("Costo", StringComparison.Ordinal) || nombre.Contains("(ms)", StringComparison.Ordinal);
            if (esNumero)
            {
                columna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                columna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                columna.DefaultCellStyle.Format = FormatoNumerico(columna);
                columna.DefaultCellStyle.FormatProvider = CulturaNumeros;
            }
            if (nombre is "Id" or "#" or "Km" or "CP" or "Urgencia" or "Puntaje" or "Iteración")
            {
                columna.FillWeight = 45;
            }
            else if (nombre is "Relajaciones" or "Nombre")
            {
                columna.FillWeight = 220;
            }
        }
        FijarAnchosMinimos(rejilla);
    }

    /// <summary>Cultura de los números en pantalla (separador de miles «,» y punto decimal, como Excel en es-MX).</summary>
    public static readonly CultureInfo CulturaNumeros = CultureInfo.GetCultureInfo("es-MX");

    /// <summary>
    /// Formato fijo por tipo de dato, como en una hoja de cálculo: dinero (decimal) con 2 decimales y
    /// símbolo; enteros sin decimales; reales con un número fijo de decimales según la magnitud
    /// (peso 1, volumen 3, tiempo en ms 3, porcentajes 1, el resto 2). Las columnas de texto no se tocan.
    /// </summary>
    public static string FormatoNumerico(DataGridViewColumn columna)
    {
        string nombre = columna.Name;
        Type? tipo = columna.ValueType;
        if (tipo == typeof(decimal))
        {
            return "C2";
        }
        if (tipo == typeof(int) || tipo == typeof(long))
        {
            return nombre is "Id" or "#" or "Iteración" or "Urgencia" or "Puntaje" ? "0" : "N0";
        }
        if (tipo == typeof(double) || tipo == typeof(float))
        {
            if (nombre.Contains("Peso", StringComparison.Ordinal) || nombre.Contains('%') || nombre.StartsWith("Ocupación", StringComparison.Ordinal))
            {
                return "N1";
            }
            if (nombre.Contains("m³", StringComparison.Ordinal) || nombre.Contains("Volumen", StringComparison.Ordinal)
                || nombre.Contains("ms", StringComparison.Ordinal))
            {
                return "N3";
            }
            return "N2";
        }
        return "";
    }

    /// <summary>
    /// Nunca se corta un encabezado ni un dato: el ancho mínimo de cada columna es el de su contenido
    /// más largo; si no caben todas aparece la barra horizontal en lugar de puntos suspensivos.
    /// Requiere que la rejilla ya tenga ventana (handle), así que también se llama al crearse.
    /// </summary>
    private static void FijarAnchosMinimos(DataGridView rejilla)
    {
        if (!rejilla.IsHandleCreated)
        {
            return;
        }
        foreach (DataGridViewColumn columna in rejilla.Columns)
        {
            // Las columnas de texto libre (nombres, relajaciones) solo garantizan su encabezado y
            // muestran «…» si no caben; las de códigos y cifras se ven siempre completas.
            bool textoLibre = columna.Name is "Nombre" or "Relajaciones" or "Categoría";
            DataGridViewAutoSizeColumnMode modo = textoLibre ? DataGridViewAutoSizeColumnMode.ColumnHeader : DataGridViewAutoSizeColumnMode.AllCells;
            columna.MinimumWidth = Math.Max(40, columna.GetPreferredWidth(modo, true));
        }
    }

    /// <summary>Caja de texto de solo lectura para salidas largas (seleccionable para copiar).</summary>
    public static TextBox Salida() => new TextBox
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None,
        BackColor = Color.FromArgb(248, 250, 252),
        ForeColor = Texto,
        Font = Monoespaciada
    };
}
