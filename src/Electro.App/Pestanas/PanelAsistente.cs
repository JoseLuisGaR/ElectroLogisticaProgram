// Ruta: src/Electro.App/Pestanas/PanelAsistente.cs · Responsable: C
using System;
using System.Drawing;
using System.Windows.Forms;
using Electro.App.Diseno;
using Electro.Core.Asistente;
using Electro.Core.Servicios;

namespace Electro.App.Pestanas;

/// <summary>
/// Panel lateral del asistente: conversación, respuestas rápidas, enlace a la sección relacionada y
/// caja de texto. Está disponible desde cualquier sección (F1 o Ctrl+K). Toda la lógica está en
/// <see cref="AsistenteElectro"/> (Electro.Core); aquí solo se muestra la conversación.
/// </summary>
public sealed class PanelAsistente : UserControl
{
    private readonly AsistenteElectro _asistente;
    private readonly ConversacionVista _conversacion = new ConversacionVista { Dock = DockStyle.Fill };
    private readonly TextBox _entrada = new TextBox
    {
        PlaceholderText = "Escriba su pregunta…",
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.FixedSingle,
        AccessibleName = "Pregunta para el asistente"
    };
    private string _ultimoMensaje = "";

    /// <summary>Crea el panel sobre el sistema abierto.</summary>
    public PanelAsistente(SistemaElectro sistema)
    {
        _asistente = new AsistenteElectro(sistema);
        BackColor = Tema.Superficie;
        Width = 390;

        Controls.Add(_conversacion);
        Controls.Add(CrearEntrada());
        Controls.Add(CrearEncabezado());
        Controls.Add(new Panel { Dock = DockStyle.Left, Width = 1, BackColor = Tema.Divisor });

        Mostrar(_asistente.Bienvenida());
    }

    /// <summary>Se pide abrir una sección de la aplicación (por su título).</summary>
    public event Action<string>? SeccionSolicitada;

    /// <summary>Se pulsó cerrar.</summary>
    public event Action? CierreSolicitado;

    /// <summary>Pone el cursor en la caja de texto.</summary>
    public void Enfocar() => _entrada.Focus();

    /// <summary>Envía una pregunta como si el usuario la hubiera escrito (por ejemplo, desde F1).</summary>
    public void Preguntar(string pregunta)
    {
        if (string.IsNullOrWhiteSpace(pregunta))
        {
            return;
        }
        _conversacion.QuitarSugerencias();
        _conversacion.Agregar(new Burbuja(pregunta.Trim(), deUsuario: true, DateTime.Now));
        _ultimoMensaje = pregunta.Trim();
        Mostrar(_asistente.Responder(pregunta));
    }

    private Control CrearEncabezado()
    {
        Panel encabezado = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Superficie, Padding = new Padding(Tema.EspacioM, 10, Tema.EspacioS, 0) };
        FlowLayoutPanel textos = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        textos.Controls.Add(new Label { Text = "💬 Asistente", Font = Tema.TituloSeccion, AutoSize = true, Margin = new Padding(0) });
        textos.Controls.Add(new Label
        {
            Text = "Guía de uso y consultas en vivo · solo lectura",
            Font = Tema.FuenteNota,
            ForeColor = Tema.TextoSecundario,
            AutoSize = true,
            Margin = new Padding(2, 2, 0, 0)
        });

        Button nueva = BotonIcono("⟲", "Nueva conversación", () =>
        {
            _asistente.Contexto.Reiniciar();
            _conversacion.Limpiar();
            Mostrar(_asistente.Bienvenida());
            _entrada.Focus();
        });
        Button cerrar = BotonIcono("✕", "Cerrar asistente (F1 o Ctrl+K)", () => CierreSolicitado?.Invoke());
        FlowLayoutPanel botones = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
        botones.Controls.Add(nueva);
        botones.Controls.Add(cerrar);

        encabezado.Controls.Add(textos);
        encabezado.Controls.Add(botones);
        encabezado.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Tema.Divisor });
        return encabezado;
    }

    private Control CrearEntrada()
    {
        Panel zona = new Panel { Dock = DockStyle.Bottom, Height = 92, Padding = new Padding(Tema.EspacioM, Tema.EspacioS + 4, Tema.EspacioM, 0), BackColor = Tema.Fondo };
        Button enviar = Tema.Boton("Enviar", EstiloBoton.Primario, Enviar, "Enviar pregunta (Enter)");
        enviar.Dock = DockStyle.Right;
        enviar.Margin = new Padding(0);
        _entrada.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Enviar();
            }
            else if (e.KeyCode == Keys.Up && _entrada.TextLength == 0 && _ultimoMensaje.Length > 0)
            {
                e.SuppressKeyPress = true;
                _entrada.Text = _ultimoMensaje;
                _entrada.SelectionStart = _entrada.TextLength;
            }
        };

        Panel fila = new Panel { Dock = DockStyle.Top, Height = Tema.AltoControl };
        Panel caja = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, Tema.EspacioS, 0) };
        caja.Controls.Add(_entrada);
        fila.Controls.Add(caja);
        fila.Controls.Add(enviar);

        Label ayuda = Tema.Nota("Enter envía · ↑ recupera su último mensaje · no modifica datos");
        ayuda.Dock = DockStyle.Top;
        ayuda.Margin = new Padding(0);
        ayuda.Padding = new Padding(0, 6, 0, 0);

        zona.Controls.Add(ayuda);
        zona.Controls.Add(fila);
        zona.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Tema.Divisor });
        return zona;
    }

    private void Enviar()
    {
        string texto = _entrada.Text;
        _entrada.Clear();
        Preguntar(texto);
        _entrada.Focus();
    }

    /// <summary>Muestra la respuesta, el enlace a la sección relacionada y las respuestas rápidas.</summary>
    private void Mostrar(RespuestaAsistente respuesta)
    {
        _conversacion.Agregar(new Burbuja(respuesta.Texto, deUsuario: false, DateTime.Now));

        FlowLayoutPanel acciones = new FlowLayoutPanel { WrapContents = true, Tag = "sugerencias", AutoSize = false, Margin = new Padding(0) };
        if (respuesta.Seccion != null)
        {
            string seccion = respuesta.Seccion;
            acciones.Controls.Add(Chip("Abrir " + seccion + " →", () => SeccionSolicitada?.Invoke(seccion), principal: true));
        }
        foreach (string sugerencia in respuesta.Sugerencias)
        {
            string pregunta = sugerencia;
            acciones.Controls.Add(Chip(sugerencia, () => Preguntar(pregunta), principal: false));
        }
        if (acciones.Controls.Count > 0)
        {
            _conversacion.Agregar(acciones);
        }
        else
        {
            acciones.Dispose();
        }
    }

    /// <summary>Botón de respuesta rápida, más pequeño que un botón normal; el enlace a la sección va en color primario.</summary>
    private static Button Chip(string texto, Action accion, bool principal)
    {
        Button chip = Tema.Boton(texto, principal ? EstiloBoton.Primario : EstiloBoton.Secundario, accion);
        chip.Font = principal ? new Font("Segoe UI Semibold", 9f) : Tema.FuenteNota;
        chip.MinimumSize = new Size(0, 28);
        chip.Padding = new Padding(6, 0, 6, 0);
        chip.Margin = new Padding(0, 0, 6, 6);
        if (!principal)
        {
            chip.ForeColor = Tema.Info;
        }
        return chip;
    }

    private static Button BotonIcono(string icono, string descripcion, Action accion)
    {
        Button boton = new Button
        {
            Text = icono,
            Width = 34,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Symbol", 11f),
            AccessibleName = descripcion,
            Margin = new Padding(0, 0, 2, 0)
        };
        boton.FlatAppearance.BorderSize = 0;
        boton.FlatAppearance.MouseOverBackColor = Tema.PrimarioSuave;
        boton.Click += (_, _) => accion();
        Ayudas.Asignar(boton, descripcion);
        return boton;
    }
}
