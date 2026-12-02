// Ruta: src/Electro.Core/Asistente/AsistenteElectro.cs · Responsable: C
using System;
using System.Globalization;
using System.Text;
using Electro.Core.Comun;
using Electro.Core.Servicios;

namespace Electro.Core.Asistente;

/// <summary>
/// Asistente conversacional de ElectroLogística. Recibe un mensaje en lenguaje natural y responde con
/// una guía de uso o con datos en vivo del sistema.
/// </summary>
/// <remarks>
/// <para>Flujo por mensaje (el de los asistentes de los sistemas de gestión):</para>
/// <list type="number">
/// <item>Normalizar el texto (minúsculas, sin acentos ni signos).</item>
/// <item>Extraer entidades: folio, guía, SKU, placa, nodos, tramo, estado, cliente o producto.</item>
/// <item>Clasificar la intención por palabras clave ponderadas con tolerancia a errores de escritura.</item>
/// <item>Completar con el contexto de la conversación lo que falte («¿y su historial?»).</item>
/// <item>Consultar los servicios de Core y redactar la respuesta con respuestas rápidas sugeridas.</item>
/// </list>
/// <para>
/// Es de <b>solo lectura</b>: ninguna ruta del asistente llama a métodos que escriben en SQLite. Las
/// acciones se hacen en su sección, a la que la respuesta ofrece un enlace. Funciona sin conexión.
/// </para>
/// </remarks>
public sealed partial class AsistenteElectro
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");
    private readonly SistemaElectro _sistema;

    /// <summary>Crea el asistente sobre el sistema abierto.</summary>
    public AsistenteElectro(SistemaElectro sistema)
    {
        _sistema = sistema ?? throw new ArgumentNullException(nameof(sistema));
    }

    /// <summary>Memoria de la conversación actual.</summary>
    public ContextoConversacion Contexto { get; } = new ContextoConversacion();

    /// <summary>Mensaje de bienvenida con las preguntas más útiles.</summary>
    public RespuestaAsistente Bienvenida() => new RespuestaAsistente(Intencion.Saludo,
        "¡Hola! Soy el asistente de ElectroLogística.\n\n" +
        "Puedo explicarle cómo usar la aplicación y consultar al instante pedidos, envíos, rutas, vehículos, inventario, ventas y costos. " +
        "Escriba su pregunta con sus palabras o elija una sugerencia.",
        new[] { "Dame un resumen general", "¿Qué sigue en la cola de despacho?", "¿Qué rutas están activas?", "¿Cómo registro una venta?", "¿Qué puedes hacer?" });

    /// <summary>Responde un mensaje del usuario.</summary>
    public RespuestaAsistente Responder(string? mensaje)
    {
        string normalizado = NormalizadorTexto.Normalizar(mensaje);
        if (normalizado.Length == 0)
        {
            return new RespuestaAsistente(Intencion.Desconocida, "Escriba una pregunta, por ejemplo «¿cómo va el pedido 3?».", SugerenciasMenu());
        }

        Contexto.Mensajes++;
        EntidadesMensaje entidades = ExtractorEntidades.Extraer(normalizado, _sistema);
        Clasificacion clasificacion = ClasificadorIntenciones.Clasificar(normalizado, entidades);
        Intencion intencion = clasificacion.Intencion;
        if (intencion == Intencion.Desconocida)
        {
            intencion = InferirPorEntidades(entidades, normalizado);
        }
        CompletarConContexto(intencion, entidades);

        RespuestaAsistente respuesta;
        try
        {
            respuesta = intencion == Intencion.Desconocida ? NoEntendido(clasificacion) : Atender(intencion, entidades);
        }
        catch (EntidadNoEncontradaException ex)
        {
            respuesta = new RespuestaAsistente(intencion, "No encontré ese dato: " + ex.Message, SugerenciasMenu());
        }
        catch (ElectroException ex)
        {
            respuesta = new RespuestaAsistente(intencion, "No pude completar la consulta: " + ex.Message, SugerenciasMenu());
        }

        if (respuesta.EsFallback)
        {
            Contexto.FallosSeguidos++;
        }
        else
        {
            Contexto.FallosSeguidos = 0;
            Contexto.UltimaIntencion = respuesta.Intencion;
            Contexto.Completar(entidades);
        }
        return respuesta;
    }

    /// <summary>Sin palabras clave, el dato mencionado decide la intención («PED-000003» → estado del pedido).</summary>
    private Intencion InferirPorEntidades(EntidadesMensaje e, string normalizado)
    {
        if (e.Guia != null) { return Intencion.RastrearGuia; }
        if (e.IdPedido.HasValue) { return Intencion.EstadoPedido; }
        if (e.Sku != null) { return Intencion.Producto; }
        if (e.CantidadNodos >= 2) { return Intencion.CaminoEntreNodos; }
        if (e.Vehiculo != null)
        {
            return Contexto.UltimaIntencion == Intencion.RutaVehiculo ? Intencion.RutaVehiculo : Intencion.Vehiculos;
        }
        if (e.Cliente != null) { return Intencion.Clientes; }
        if (e.EstadoPedido.HasValue) { return Intencion.PedidosPorEstado; }
        if (e.IdTramo.HasValue) { return Intencion.TramosCerrados; }
        if (e.TerminoProducto != null) { return Intencion.Producto; }
        // «¿y ahora?» o «otra vez»: repetir la última consulta con datos actualizados.
        if (normalizado is "y ahora" or "otra vez" or "de nuevo" or "actualiza" or "repite" && Contexto.UltimaIntencion != Intencion.Desconocida)
        {
            return Contexto.UltimaIntencion;
        }
        return Intencion.Desconocida;
    }

    private void CompletarConContexto(Intencion intencion, EntidadesMensaje e)
    {
        switch (intencion)
        {
            case Intencion.EstadoPedido or Intencion.HistorialPedido when !e.IdPedido.HasValue:
                e.IdPedido = Contexto.IdPedido;
                break;
            case Intencion.RastrearGuia when e.Guia == null:
                e.Guia = Contexto.Guia;
                break;
            case Intencion.RutaVehiculo when e.Vehiculo == null:
                e.Vehiculo = Contexto.Vehiculo;
                break;
            case Intencion.Producto when e.Sku == null && e.TerminoProducto == null:
                e.Sku = Contexto.Sku;
                break;
        }
    }

    private RespuestaAsistente Atender(Intencion intencion, EntidadesMensaje e) => intencion switch
    {
        Intencion.Saludo => new RespuestaAsistente(intencion, "¡Hola! ¿En qué le ayudo? Puedo explicarle la aplicación o consultar datos al momento.", SugerenciasMenu()),
        Intencion.Agradecimiento => new RespuestaAsistente(intencion, "¡Con gusto! Si necesita algo más, aquí estoy.", new[] { "Dame un resumen general", "¿Qué puedes hacer?" }),
        Intencion.Despedida => new RespuestaAsistente(intencion, "¡Hasta luego! Puede volver a abrirme con F1 o Ctrl+K.", Array.Empty<string>()),
        Intencion.Capacidades => new RespuestaAsistente(intencion, BaseConocimiento.Capacidades, SugerenciasMenu()),

        Intencion.GuiaGeneral => Guia(intencion, BaseConocimiento.General, null, "¿Cómo registro una venta?", "¿Cómo asigno un lote de pedidos?", "¿Qué atajos de teclado hay?"),
        Intencion.GuiaVentas => Guia(intencion, BaseConocimiento.Ventas, "Ventas", "¿Cómo deshago una operación?", "Pedidos pendientes", "¿Cuánto hemos vendido?"),
        Intencion.GuiaDespacho => Guia(intencion, BaseConocimiento.Despacho, "Despacho", "¿Cómo se calcula la prioridad?", "¿Qué es First-Fit Decreasing?", "¿Qué sigue en la cola de despacho?"),
        Intencion.GuiaInventario => Guia(intencion, BaseConocimiento.Inventario, "Inventario", "¿Qué productos tienen stock bajo?", "¿Para qué sirve el ABB?"),
        Intencion.GuiaRutas => Guia(intencion, BaseConocimiento.Rutas, "Rutas", "¿Qué es Dijkstra?", "¿Qué rutas están activas?", "¿Hay tramos cerrados?"),
        Intencion.GuiaDeshacer => Guia(intencion, BaseConocimiento.Deshacer, "Despacho", "¿Cuál fue la última operación?"),
        Intencion.GuiaAtajos => Guia(intencion, BaseConocimiento.Atajos, null, "¿Cómo funciona la aplicación?"),
        Intencion.ConceptoPrioridad => Guia(intencion, BaseConocimiento.Prioridad, "Despacho", "¿Qué sigue en la cola de despacho?"),
        Intencion.ConceptoFfd => Guia(intencion, BaseConocimiento.Ffd, "Despacho", "¿Cómo está la carga de los vehículos?"),
        Intencion.ConceptoDijkstra => Guia(intencion, BaseConocimiento.Dijkstra, "Rutas", "¿Cuánto tarda de ALM-NTE a DOM-05?", "¿Qué rutas están activas?"),
        Intencion.ConceptoAbb => Guia(intencion, BaseConocimiento.Abb, "Inventario", "Precio y existencias de LAV-BRI-001"),
        Intencion.ConceptoSqlite => Guia(intencion, BaseConocimiento.Sqlite, "Estado", "¿Cuántos registros tiene la base?"),

        Intencion.ResumenGeneral => ResumenGeneral(),
        Intencion.EstadoPedido => ConsultarPedido(e.IdPedido),
        Intencion.HistorialPedido => HistorialPedido(e.IdPedido),
        Intencion.PedidosPorEstado => PedidosPorEstado(e.EstadoPedido),
        Intencion.RastrearGuia => RastrearGuia(e.Guia),
        Intencion.EnviosRealizados => EnviosRealizados(),
        Intencion.ColaDespacho => ColaDespacho(),
        Intencion.Vehiculos => Vehiculos(e.Vehiculo),
        Intencion.RutaVehiculo => RutaVehiculo(e.Vehiculo),
        Intencion.RutasActivas => RutasActivas(),
        Intencion.CaminoEntreNodos => CaminoEntreNodos(e),
        Intencion.TramosCerrados => TramosCerrados(e.IdTramo),
        Intencion.Producto => Producto(e.Sku, e.TerminoProducto),
        Intencion.StockBajo => StockBajo(),
        Intencion.Ventas => VentasEIngresos(),
        Intencion.Costos => Costos(),
        Intencion.Clientes => Clientes(e.Cliente),
        Intencion.UltimaOperacion => UltimaOperacion(),
        Intencion.EstadoBaseDatos => EstadoBaseDatos(),
        _ => NoEntendido(new Clasificacion(null, 0, null, 0))
    };

    private static RespuestaAsistente Guia(Intencion intencion, string texto, string? seccion, params string[] sugerencias) =>
        new RespuestaAsistente(intencion, texto, sugerencias, seccion);

    /// <summary>
    /// Respuesta de respaldo: ofrece las dos interpretaciones más probables y, tras dos fallos seguidos,
    /// el menú completo (guía de Microsoft para diseñar respuestas de respaldo en asistentes).
    /// </summary>
    private RespuestaAsistente NoEntendido(Clasificacion clasificacion)
    {
        bool segundoFallo = Contexto.FallosSeguidos >= 1;
        StringBuilder texto = new StringBuilder();
        string[] sugerencias;
        if (clasificacion.Mejor != null && !segundoFallo)
        {
            texto.Append("No estoy seguro de haber entendido. ¿Quiso decir alguna de estas?");
            sugerencias = clasificacion.Segunda != null && clasificacion.PuntajeSegunda > 0
                ? new[] { clasificacion.Mejor.Ejemplo, clasificacion.Segunda.Ejemplo, "¿Qué puedes hacer?" }
                : new[] { clasificacion.Mejor.Ejemplo, "¿Qué puedes hacer?" };
        }
        else if (!segundoFallo)
        {
            texto.Append("No entendí la pregunta. Pruebe con otras palabras o mencione un dato concreto: un folio (PED-000003), una guía, un SKU, una placa (CLM-101) o dos puntos de la red (ALM-NTE y DOM-05).");
            sugerencias = SugerenciasMenu();
        }
        else
        {
            texto.Append("Sigo sin entender, disculpe. Estas son las cosas en las que sí puedo ayudar:\n\n").Append(BaseConocimiento.Capacidades);
            sugerencias = SugerenciasMenu();
        }
        return new RespuestaAsistente(Intencion.Desconocida, texto.ToString(), sugerencias);
    }

    private static string[] SugerenciasMenu() => new[]
    {
        "Dame un resumen general", "¿Qué envíos se han hecho?", "¿Qué rutas están activas?", "¿Qué productos tienen stock bajo?", "¿Cómo funciona la aplicación?"
    };

    // ── Formato ──
    private static string Dinero(decimal monto) => monto.ToString("C2", Mx);

    private static string Numero(double valor, string formato = "0.##") => valor.ToString(formato, CultureInfo.InvariantCulture);

    /// <summary>Barra de 10 bloques para porcentajes (el número va siempre al lado: la barra solo refuerza).</summary>
    private static string Barra(double fraccion)
    {
        int llenos = (int)Math.Round(Math.Clamp(fraccion, 0, 1) * 10, MidpointRounding.AwayFromZero);
        return new string('▰', llenos) + new string('▱', 10 - llenos);
    }
}
