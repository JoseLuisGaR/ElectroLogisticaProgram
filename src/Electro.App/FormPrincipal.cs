// Ruta: src/Electro.App/FormPrincipal.cs · Responsable: A
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.App.Pestanas;
using Electro.Core.Comun;
using Electro.Core.Servicios;

namespace Electro.App;

/// <summary>
/// Ventana principal: cabecera con navegación, franja de avisos y un módulo visible a la vez.
/// Los módulos (IPestanaModulo) se descubren por reflexión, así que cada integrante agrega el suyo
/// sin tocar este archivo.
/// </summary>
public sealed class FormPrincipal : Form
{
    private readonly SistemaElectro _sistema;
    private readonly Panel _contenedor = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Tema.EspacioM), BackColor = Tema.Fondo };
    private readonly FlowLayoutPanel _navegacion = new FlowLayoutPanel
    {
        Dock = DockStyle.Bottom,
        Height = 42,
        WrapContents = false,
        Padding = new Padding(Tema.EspacioM, 0, 0, 0),
        BackColor = Tema.Cabecera
    };
    private readonly List<Control> _modulos = new List<Control>();
    private readonly List<BotonNavegacion> _botones = new List<BotonNavegacion>();
    private readonly ToolStripStatusLabel _estado = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _actualizado = new ToolStripStatusLabel();

    private readonly Panel _aviso = new Panel { Dock = DockStyle.Top, Height = 44, Visible = false, Padding = new Padding(Tema.EspacioM, 0, Tema.EspacioS, 0) };
    private readonly Label _avisoIcono = new Label { Dock = DockStyle.Left, Width = 30, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Symbol", 12f) };
    private readonly Label _avisoTexto = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Font = Tema.CuerpoFuerte };
    private readonly Timer _avisoReloj = new Timer { Interval = 8000 };
    private readonly PanelAsistente _asistente;
    private int _actual = -1;

    public FormPrincipal(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
        Text = "ElectroLogística";
        MinimumSize = new Size(1100, 720);
        Size = new Size(1360, 820);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Fondo;
        ForeColor = Tema.Texto;
        Font = Tema.Cuerpo;
        KeyPreview = true;

        CargarModulos();
        _asistente = new PanelAsistente(_sistema) { Dock = DockStyle.Right, Visible = false };
        _asistente.SeccionSolicitada += titulo =>
        {
            for (int i = 0; i < _botones.Count; i++)
            {
                if (_botones[i].Text == titulo)
                {
                    MostrarModulo(i);
                    return;
                }
            }
        };
        _asistente.CierreSolicitado += () => AlternarAsistente(false);

        // Orden de acoplamiento: el contenido llena lo que dejan la cabecera, la franja de avisos y el asistente.
        Controls.Add(_contenedor);
        Controls.Add(_asistente);
        Controls.Add(CrearAviso());
        Controls.Add(CrearCabecera());
        Controls.Add(CrearBarraEstado());

        Avisos.Publicado += MostrarAviso;
        _avisoReloj.Tick += (_, _) => OcultarAviso();
        if (_modulos.Count > 0)
        {
            MostrarModulo(0);
        }
    }

    /// <summary>Número de módulos cargados.</summary>
    public int CantidadModulos => _modulos.Count;

    /// <summary>Título del módulo en la posición indicada.</summary>
    public string TituloModulo(int indice) => _botones[indice].Text;

    /// <summary>Muestra el módulo indicado, lo refresca y marca su botón como activo.</summary>
    public void MostrarModulo(int indice)
    {
        if (indice < 0 || indice >= _modulos.Count)
        {
            return;
        }
        for (int i = 0; i < _modulos.Count; i++)
        {
            _modulos[i].Visible = i == indice;
            _botones[i].Activo = i == indice;
        }
        _actual = indice;
        Text = $"ElectroLogística · {_botones[indice].Text}";
        RefrescarActual();
    }

    private Control CrearCabecera()
    {
        Panel cabecera = new Panel { Dock = DockStyle.Top, Height = 106, BackColor = Tema.Cabecera };

        FlowLayoutPanel marca = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(Tema.EspacioL, 10, 0, 0),
            BackColor = Tema.Cabecera
        };
        marca.Controls.Add(new Label { Text = "ElectroLogística", Font = Tema.TituloApp, ForeColor = Color.White, AutoSize = true, Margin = new Padding(0) });
        marca.Controls.Add(new Label
        {
            Text = "Venta, almacén, despacho y rutas de electrodomésticos · Monclova",
            ForeColor = Tema.CabeceraTexto,
            AutoSize = true,
            Margin = new Padding(2, 0, 0, 0)
        });

        Label baseDatos = new Label
        {
            Text = "Base de datos: " + Path.GetFileName(_sistema.RutaBaseDatos),
            ForeColor = Tema.CabeceraTexto,
            AutoSize = true,
            Margin = new Padding(0, 9, Tema.EspacioM, 0)
        };
        Ayudas.Asignar(baseDatos, _sistema.RutaBaseDatos);

        Button asistente = new Button
        {
            Text = "💬  Asistente",
            AutoSize = true,
            MinimumSize = new Size(0, Tema.AltoControl),
            Padding = new Padding(Tema.EspacioS, 0, Tema.EspacioS, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.Cabecera,
            ForeColor = Color.White,
            Font = Tema.CuerpoFuerte,
            Cursor = Cursors.Hand,
            Margin = new Padding(0),
            AccessibleName = "Abrir o cerrar el asistente"
        };
        asistente.FlatAppearance.BorderColor = Tema.CabeceraTexto;
        asistente.FlatAppearance.MouseOverBackColor = Color.FromArgb(31, 56, 88);
        asistente.Click += (_, _) => AlternarAsistente(!_asistente.Visible);
        Ayudas.Asignar(asistente, "Guía de la aplicación y consultas rápidas (F1 o Ctrl+K)");

        FlowLayoutPanel derecha = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 12, Tema.EspacioL, 0),
            BackColor = Tema.Cabecera
        };
        derecha.Controls.Add(baseDatos);
        derecha.Controls.Add(asistente);

        cabecera.Controls.Add(marca);
        cabecera.Controls.Add(derecha);
        cabecera.Controls.Add(_navegacion);
        return cabecera;
    }

    private Control CrearAviso()
    {
        Button cerrar = new Button
        {
            Text = "✕",
            Dock = DockStyle.Right,
            Width = 36,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            AccessibleName = "Cerrar aviso",
            TabStop = true
        };
        cerrar.FlatAppearance.BorderSize = 0;
        cerrar.Click += (_, _) => OcultarAviso();
        Ayudas.Asignar(cerrar, "Cerrar aviso");
        _aviso.Controls.Add(_avisoTexto);
        _aviso.Controls.Add(_avisoIcono);
        _aviso.Controls.Add(cerrar);
        return _aviso;
    }

    private StatusStrip CrearBarraEstado()
    {
        StatusStrip barra = new StatusStrip { BackColor = Tema.Superficie, SizingGrip = true };
        _estado.Text = "Listo";
        _estado.ForeColor = Tema.TextoSecundario;
        _actualizado.ForeColor = Tema.TextoSecundario;
        ToolStripStatusLabel atajos = new ToolStripStatusLabel
        {
            Text = "F1 asistente · F5 actualizar · Ctrl+1…" + Math.Max(1, _modulos.Count) + " cambiar de sección",
            ForeColor = Tema.TextoSecundario
        };
        barra.Items.Add(_estado);
        barra.Items.Add(_actualizado);
        barra.Items.Add(atajos);
        return barra;
    }

    private void CargarModulos()
    {
        List<Control> encontrados = new List<Control>();
        foreach (Type tipo in typeof(FormPrincipal).Assembly.GetTypes())
        {
            if (tipo.IsClass && !tipo.IsAbstract && typeof(IPestanaModulo).IsAssignableFrom(tipo)
                && typeof(Control).IsAssignableFrom(tipo) && tipo.GetConstructor(Type.EmptyTypes) != null)
            {
                encontrados.Add((Control)Activator.CreateInstance(tipo)!);
            }
        }
        encontrados.Sort((a, b) => ((IPestanaModulo)a).Orden.CompareTo(((IPestanaModulo)b).Orden));

        foreach (Control control in encontrados)
        {
            IPestanaModulo modulo = (IPestanaModulo)control;
            Control visible = control;
            try
            {
                modulo.Inicializar(_sistema);
            }
            catch (ElectroException ex)
            {
                control.Dispose();
                visible = new Label
                {
                    Text = "No se pudo cargar esta sección: " + ex.Message,
                    ForeColor = Tema.Peligro,
                    Dock = DockStyle.Top,
                    AutoSize = true
                };
            }
            visible.Dock = DockStyle.Fill;
            visible.Visible = false;
            _contenedor.Controls.Add(visible);
            _modulos.Add(visible);

            int indice = _botones.Count;
            BotonNavegacion boton = new BotonNavegacion(modulo.Titulo);
            boton.Click += (_, _) => MostrarModulo(indice);
            Ayudas.Asignar(boton, $"{modulo.Titulo} (Ctrl+{indice + 1})");
            _botones.Add(boton);
            _navegacion.Controls.Add(boton);
        }
    }

    private void RefrescarActual()
    {
        if (_actual < 0 || _modulos[_actual] is not IPestanaModulo modulo)
        {
            return;
        }
        try
        {
            modulo.Refrescar();
            _actualizado.Text = $"{_botones[_actual].Text} actualizado a las {DateTime.Now:HH:mm:ss}";
        }
        catch (ElectroException ex)
        {
            Avisos.Error(ex.Message);
        }
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F1 || keyData == (Keys.Control | Keys.K))
        {
            AlternarAsistente(!_asistente.Visible);
            return true;
        }
        if (keyData == Keys.F5)
        {
            RefrescarActual();
            Avisos.Info("Datos actualizados desde SQLite.");
            return true;
        }
        if ((keyData & Keys.Modifiers) == Keys.Control)
        {
            Keys tecla = keyData & Keys.KeyCode;
            if (tecla >= Keys.D1 && tecla <= Keys.D9)
            {
                MostrarModulo(tecla - Keys.D1);
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Muestra u oculta el asistente; al abrirlo deja el cursor listo para escribir.</summary>
    public void AlternarAsistente(bool visible)
    {
        _asistente.Visible = visible;
        if (visible)
        {
            _asistente.Enfocar();
        }
    }

    /// <summary>Hace una pregunta al asistente y lo abre (lo usan la captura de pantallas y las pruebas manuales).</summary>
    public void PreguntarAlAsistente(string pregunta)
    {
        AlternarAsistente(true);
        _asistente.Preguntar(pregunta);
    }

    private void MostrarAviso(string mensaje, TipoAviso tipo)
    {
        if (IsDisposed)
        {
            return;
        }
        (Color fondo, Color texto, string icono) = tipo switch
        {
            TipoAviso.Exito => (Tema.ExitoSuave, Tema.Exito, "✔"),
            TipoAviso.Error => (Tema.PeligroSuave, Tema.Peligro, "⚠"),
            _ => (Tema.PrimarioSuave, Tema.Info, "ℹ")
        };
        string linea = mensaje.Replace("\r\n", " · ", StringComparison.Ordinal).Replace("\n", " · ", StringComparison.Ordinal);
        _aviso.BackColor = fondo;
        _avisoIcono.ForeColor = texto;
        _avisoIcono.Text = icono;
        _avisoTexto.ForeColor = texto;
        _avisoTexto.Text = linea;
        _aviso.AccessibleName = (tipo == TipoAviso.Error ? "Error: " : "Aviso: ") + linea;
        Ayudas.Asignar(_avisoTexto, mensaje);
        _aviso.Visible = true;
        _estado.Text = linea;

        _avisoReloj.Stop();
        if (tipo == TipoAviso.Error)
        {
            SystemSounds.Exclamation.Play();
        }
        else
        {
            _avisoReloj.Start();
        }
    }

    private void OcultarAviso()
    {
        _avisoReloj.Stop();
        _aviso.Visible = false;
    }

    /// <inheritdoc />
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Avisos.Publicado -= MostrarAviso;
        _avisoReloj.Dispose();
        base.OnFormClosed(e);
    }
}
