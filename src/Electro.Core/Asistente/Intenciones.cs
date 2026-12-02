// Ruta: src/Electro.Core/Asistente/Intenciones.cs · Responsable: C
using System;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Asistente;

/// <summary>Lo que el usuario quiere lograr con su mensaje.</summary>
public enum Intencion
{
    /// <summary>No se reconoció; se responde con sugerencias.</summary>
    Desconocida,

    // ── Conversación ──
    Saludo,
    Agradecimiento,
    Despedida,
    Capacidades,

    // ── Guía de la aplicación ──
    GuiaGeneral,
    GuiaVentas,
    GuiaDespacho,
    GuiaInventario,
    GuiaRutas,
    GuiaDeshacer,
    GuiaAtajos,
    ConceptoPrioridad,
    ConceptoFfd,
    ConceptoDijkstra,
    ConceptoAbb,
    ConceptoSqlite,

    // ── Consultas con datos en vivo ──
    ResumenGeneral,
    EstadoPedido,
    HistorialPedido,
    PedidosPorEstado,
    RastrearGuia,
    EnviosRealizados,
    ColaDespacho,
    Vehiculos,
    RutaVehiculo,
    RutasActivas,
    CaminoEntreNodos,
    TramosCerrados,
    Producto,
    StockBajo,
    Ventas,
    Costos,
    Clientes,
    UltimaOperacion,
    EstadoBaseDatos
}

/// <summary>Una palabra clave con su peso; las frases de varias palabras se buscan como subcadena.</summary>
public readonly struct PalabraClave
{
    /// <summary>Crea la palabra clave (ya normalizada: minúsculas y sin acentos).</summary>
    public PalabraClave(string texto, double peso)
    {
        Texto = texto;
        Peso = peso;
        EsFrase = texto.IndexOf(' ', StringComparison.Ordinal) >= 0;
    }

    /// <summary>Palabra o frase normalizada.</summary>
    public string Texto { get; }

    /// <summary>Puntos que suma al aparecer en el mensaje.</summary>
    public double Peso { get; }

    /// <summary>Contiene espacios: se compara contra el texto completo.</summary>
    public bool EsFrase { get; }
}

/// <summary>Una intención, sus palabras clave, si es de guía (explica) o de datos (consulta) y una pregunta de ejemplo.</summary>
public sealed class DefinicionIntencion
{
    /// <summary>Crea la definición.</summary>
    public DefinicionIntencion(Intencion intencion, bool esGuia, string ejemplo, PalabraClave[] claves)
    {
        Intencion = intencion;
        EsGuia = esGuia;
        Ejemplo = ejemplo;
        Claves = claves;
    }

    /// <summary>Intención que representa.</summary>
    public Intencion Intencion { get; }

    /// <summary>Explica cómo usar la app (true) o consulta datos (false).</summary>
    public bool EsGuia { get; }

    /// <summary>Pregunta de ejemplo: se ofrece como sugerencia cuando el mensaje es ambiguo.</summary>
    public string Ejemplo { get; }

    /// <summary>Palabras clave y su peso.</summary>
    public PalabraClave[] Claves { get; }
}

/// <summary>Resultado de clasificar un mensaje: la mejor intención y la segunda para desambiguar.</summary>
public sealed class Clasificacion
{
    /// <summary>Crea el resultado.</summary>
    public Clasificacion(DefinicionIntencion? mejor, double puntaje, DefinicionIntencion? segunda, double puntajeSegunda)
    {
        Mejor = mejor;
        Puntaje = puntaje;
        Segunda = segunda;
        PuntajeSegunda = puntajeSegunda;
    }

    /// <summary>Intención con mayor puntaje (null si ninguna sumó puntos).</summary>
    public DefinicionIntencion? Mejor { get; }

    /// <summary>Puntaje de la mejor.</summary>
    public double Puntaje { get; }

    /// <summary>Segunda intención con más puntos.</summary>
    public DefinicionIntencion? Segunda { get; }

    /// <summary>Puntaje de la segunda.</summary>
    public double PuntajeSegunda { get; }

    /// <summary>Intención elegida o Desconocida si no alcanza el umbral.</summary>
    public Intencion Intencion => Mejor != null && Puntaje >= ClasificadorIntenciones.Umbral ? Mejor.Intencion : Intencion.Desconocida;
}

/// <summary>
/// Clasificador de intenciones por palabras clave ponderadas (enfoque clásico de los asistentes de
/// sistemas de gestión: intención + entidades). Cada intención suma el peso de sus palabras que aparecen
/// en el mensaje, con tolerancia a errores de escritura; las entidades detectadas (folio, guía, SKU,
/// placa, nodos) suman puntos a las intenciones que las usan.
/// </summary>
/// <remarks>Costo: O(I · K · P) para I intenciones, K claves por intención y P palabras del mensaje (todas pequeñas).</remarks>
public static class ClasificadorIntenciones
{
    /// <summary>Puntaje mínimo para aceptar una intención.</summary>
    public const double Umbral = 1.5;

    private static PalabraClave C(string texto, double peso = 1.0) => new PalabraClave(texto, peso);

    /// <summary>Catálogo de intenciones con sus palabras clave (normalizadas).</summary>
    public static readonly DefinicionIntencion[] Definiciones =
    {
        // Conversación
        new DefinicionIntencion(Intencion.Saludo, false, "Hola", new[] { C("hola", 2), C("buenos dias", 2), C("buenas tardes", 2), C("buenas noches", 2), C("buenas", 1.5), C("que tal", 1.5), C("hey", 1.5) }),
        new DefinicionIntencion(Intencion.Agradecimiento, false, "Gracias", new[] { C("gracias", 2.5), C("muchas gracias", 1), C("excelente", 1), C("perfecto", 1), C("genial", 1) }),
        new DefinicionIntencion(Intencion.Despedida, false, "Adiós", new[] { C("adios", 2.5), C("hasta luego", 2.5), C("bye", 2), C("nos vemos", 2.5) }),
        new DefinicionIntencion(Intencion.Capacidades, false, "¿Qué puedes hacer?", new[] { C("que puedes hacer", 3), C("que sabes hacer", 3), C("en que me ayudas", 3), C("ayuda", 1.6), C("ayudame", 1.6), C("opciones", 1.5), C("funciones", 1.2), C("menu", 1.5), C("comandos", 1.5) }),

        // Guía
        new DefinicionIntencion(Intencion.GuiaGeneral, true, "¿Cómo funciona la aplicación?", new[] { C("aplicacion", 1.5), C("programa", 1.5), C("sistema", 1), C("app", 1.5), C("electrologistica", 1.5), C("como funciona", 1.5), C("como se usa", 1.5), C("secciones", 1.2), C("tutorial", 1.5), C("guia", 1.5), C("empezar", 1.2) }),
        new DefinicionIntencion(Intencion.GuiaVentas, true, "¿Cómo registro una venta?", new[] { C("registr", 1), C("venta", 1.5), C("vender", 1.5), C("carrito", 1.5), C("renglon", 1.2), C("cancelar", 1), C("devolucion", 1.2), C("devolver", 1.2) }),
        new DefinicionIntencion(Intencion.GuiaDespacho, true, "¿Cómo asigno un lote de pedidos?", new[] { C("despach", 1.5), C("asign", 1.5), C("lote", 1.5), C("reasign", 1.5), C("marcar", 1), C("entregado", 0.8), C("en ruta", 1) }),
        new DefinicionIntencion(Intencion.GuiaInventario, true, "¿Cómo agrego un producto?", new[] { C("agreg", 1), C("producto", 1), C("alta", 1.2), C("baja", 1.2), C("cambiar precio", 2), C("cambi", 0.8), C("precio", 1), C("filtr", 1.5), C("inventario", 1.5), C("catalogo", 1.2) }),
        new DefinicionIntencion(Intencion.GuiaRutas, true, "¿Cómo planifico la ruta de un vehículo?", new[] { C("planific", 1.5), C("ruta", 1), C("cerrar tramo", 2), C("abrir tramo", 2), C("tramo", 1), C("recalcul", 1.5), C("hoja de ruta", 1.5) }),
        new DefinicionIntencion(Intencion.GuiaDeshacer, true, "¿Cómo deshago una operación?", new[] { C("deshac", 2), C("revert", 1.5), C("me equivoque", 2.5), C("error", 0.8), C("regresar", 1) }),
        new DefinicionIntencion(Intencion.GuiaAtajos, true, "¿Qué atajos de teclado hay?", new[] { C("atajo", 2), C("teclado", 2), C("tecla", 1.5), C("shortcut", 2), C("ctrl", 1.5) }),
        new DefinicionIntencion(Intencion.ConceptoPrioridad, true, "¿Cómo se calcula la prioridad?", new[] { C("prioridad", 2), C("puntaje", 1.5), C("urgencia", 1), C("orden de la cola", 2), C("quien sale primero", 2) }),
        new DefinicionIntencion(Intencion.ConceptoFfd, true, "¿Qué es First-Fit Decreasing?", new[] { C("ffd", 2.5), C("first fit", 2.5), C("first-fit", 2.5), C("bin packing", 2.5), C("empaquet", 1.5), C("acomoda", 1.2) }),
        new DefinicionIntencion(Intencion.ConceptoDijkstra, true, "¿Qué es Dijkstra?", new[] { C("dijkstra", 2.5), C("camino minimo", 1.5), C("traza", 1.5), C("grafo", 1.5), C("vecino mas cercano", 2.5) }),
        new DefinicionIntencion(Intencion.ConceptoAbb, true, "¿Para qué sirve el ABB?", new[] { C("abb", 2.5), C("arbol", 2), C("inorden", 2), C("preorden", 2), C("postorden", 2), C("indice", 1.2) }),
        new DefinicionIntencion(Intencion.ConceptoSqlite, true, "¿Dónde se guardan los datos?", new[] { C("sqlite", 2), C("base de datos", 1.5), C("guardan", 1.5), C("donde se guarda", 3), C("donde se guardan", 3), C("datos", 0.6), C("transaccion", 2), C("respaldo", 1.5), C("fuente de verdad", 2.5) }),

        // Consultas
        new DefinicionIntencion(Intencion.ResumenGeneral, false, "Dame un resumen general", new[] { C("resumen", 2.5), C("como vamos", 2.5), C("panorama", 2), C("estado general", 2.5), C("indicadores", 2), C("dashboard", 2), C("situacion", 1.5) }),
        new DefinicionIntencion(Intencion.EstadoPedido, false, "¿Cómo va el pedido PED-000003?", new[] { C("pedido", 1.2), C("folio", 1.5), C("orden", 0.8), C("estatus", 1), C("estado del", 1) }),
        new DefinicionIntencion(Intencion.HistorialPedido, false, "Historial del pedido 3", new[] { C("historial", 2.5), C("cambios", 1.2), C("movimientos", 1.2), C("bitacora del pedido", 2) }),
        new DefinicionIntencion(Intencion.PedidosPorEstado, false, "¿Qué pedidos están pendientes?", new[] { C("pedidos", 1.2), C("pendiente", 1.2), C("asignado", 1.2), C("cancelado", 1.2), C("devuelto", 1.2), C("cuantos pedidos", 2), C("lista de pedidos", 2), C("por estado", 2) }),
        new DefinicionIntencion(Intencion.RastrearGuia, false, "Rastrear guía EL261105000006", new[] { C("guia", 1.5), C("rastre", 2), C("tracking", 2), C("donde esta", 1.5), C("paquete", 1.2) }),
        new DefinicionIntencion(Intencion.EnviosRealizados, false, "¿Qué envíos se han hecho?", new[] { C("envio", 2), C("enviado", 1.5), C("entregas", 1.5), C("entregados", 1.5), C("hechos", 1), C("realizados", 1), C("transito", 1.5) }),
        new DefinicionIntencion(Intencion.ColaDespacho, false, "¿Qué sigue en la cola de despacho?", new[] { C("cola", 2), C("siguiente", 1.5), C("que sigue", 2.5), C("proximo", 1.5), C("por despachar", 2.5), C("primero en salir", 2) }),
        new DefinicionIntencion(Intencion.Vehiculos, false, "¿Cómo está la carga de los vehículos?", new[] { C("vehiculo", 1.5), C("camion", 1.5), C("camioneta", 1.5), C("flota", 2), C("carga", 1.5), C("ocupacion", 2), C("capacidad", 1.5), C("unidades", 1.2), C("detalle", 1.5), C("datos de", 1) }),
        new DefinicionIntencion(Intencion.RutaVehiculo, false, "¿Cuál es la ruta de CLM-101?", new[] { C("ruta de", 1.5), C("hoja de ruta", 2), C("paradas", 2), C("recorrido", 1.5), C("itinerario", 2) }),
        new DefinicionIntencion(Intencion.RutasActivas, false, "¿Qué rutas están activas?", new[] { C("rutas", 1.5), C("activas", 1.5), C("planificadas", 1.5), C("todas las rutas", 2.5) }),
        new DefinicionIntencion(Intencion.CaminoEntreNodos, false, "¿Cuánto tarda de ALM-NTE a DOM-05?", new[] { C("camino", 1.5), C("cuanto tarda", 2), C("distancia", 1.5), C("cuanto se hace", 2), C("como llego", 2), C("de ida", 1) }),
        new DefinicionIntencion(Intencion.TramosCerrados, false, "¿Hay tramos cerrados?", new[] { C("cerrado", 2), C("bloqueado", 2), C("tramos", 1.5), C("calles", 1.2), C("vialidad", 1.5) }),
        new DefinicionIntencion(Intencion.Producto, false, "Precio y existencias de LAV-BRI-001", new[] { C("precio", 1.5), C("cuesta", 1.5), C("existencia", 1.5), C("stock de", 1.5), C("hay de", 1.2), C("producto", 1), C("sku", 1.5), C("articulo", 1.2) }),
        new DefinicionIntencion(Intencion.StockBajo, false, "¿Qué productos tienen stock bajo?", new[] { C("stock bajo", 3), C("poco stock", 3), C("bajo el minimo", 3), C("agotado", 2.5), C("reabastec", 2.5), C("surtir", 2), C("faltante", 2), C("minimo", 1.2) }),
        new DefinicionIntencion(Intencion.Ventas, false, "¿Cuánto hemos vendido?", new[] { C("vendido", 2), C("ventas", 1.5), C("ingreso", 2), C("facturado", 2), C("cuanto vendimos", 2.5), C("ticket promedio", 2.5), C("dinero", 1.2) }),
        new DefinicionIntencion(Intencion.Costos, false, "¿Cuánto cuestan las rutas?", new[] { C("costo", 2), C("gasto", 1.5), C("kilometro", 1.5), C("minutos", 1.2), C("cuanto cuestan", 2) }),
        new DefinicionIntencion(Intencion.Clientes, false, "Pedidos del cliente Ana", new[] { C("cliente", 2), C("comprador", 1.5), C("clientes", 1) }),
        new DefinicionIntencion(Intencion.UltimaOperacion, false, "¿Cuál fue la última operación?", new[] { C("ultima operacion", 3), C("pila", 1.5), C("que se puede deshacer", 3), C("bitacora", 2), C("que hice", 2) }),
        new DefinicionIntencion(Intencion.EstadoBaseDatos, false, "¿Cuántos registros tiene la base?", new[] { C("registros", 1.5), C("tablas", 2), C("filas", 1.5), C("tamano de la base", 2.5) })
    };

    private static readonly string[] Explicativas =
    {
        "como", "explica", "explicame", "que es", "para que", "pasos", "tutorial", "ensename", "funciona", "hago", "puedo", "se hace", "sirve", "significa"
    };

    /// <summary>Indica si el mensaje pide una explicación («cómo…», «qué es…») en lugar de un dato.</summary>
    public static bool PideExplicacion(string normalizado)
    {
        string conEspacios = " " + normalizado + " ";
        foreach (string marca in Explicativas)
        {
            if (conEspacios.Contains(" " + marca + " ", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Clasifica un mensaje normalizado con sus entidades ya extraídas.</summary>
    public static Clasificacion Clasificar(string normalizado, EntidadesMensaje entidades)
    {
        ArregloDinamico<string> palabras = NormalizadorTexto.Tokenizar(normalizado);
        string conEspacios = " " + normalizado + " ";
        bool explicacion = PideExplicacion(normalizado);

        DefinicionIntencion? mejor = null, segunda = null;
        double puntajeMejor = 0, puntajeSegunda = 0;
        foreach (DefinicionIntencion definicion in Definiciones)
        {
            double puntaje = Puntuar(definicion, palabras, conEspacios) + BonoPorEntidades(definicion.Intencion, entidades);
            if (puntaje <= 0)
            {
                continue;
            }
            if (definicion.EsGuia)
            {
                // «¿Cómo registro una venta?» es guía; «ventas de hoy» es consulta.
                puntaje = explicacion ? puntaje + 1.0 : puntaje * 0.6;
            }
            else if (explicacion && !entidades.TieneAlguna)
            {
                puntaje *= 0.85;
            }
            if (puntaje > puntajeMejor)
            {
                segunda = mejor;
                puntajeSegunda = puntajeMejor;
                mejor = definicion;
                puntajeMejor = puntaje;
            }
            else if (puntaje > puntajeSegunda)
            {
                segunda = definicion;
                puntajeSegunda = puntaje;
            }
        }
        return new Clasificacion(mejor, puntajeMejor, segunda, puntajeSegunda);
    }

    /// <summary>Busca una definición por su intención.</summary>
    public static DefinicionIntencion? Definicion(Intencion intencion)
    {
        foreach (DefinicionIntencion d in Definiciones)
        {
            if (d.Intencion == intencion)
            {
                return d;
            }
        }
        return null;
    }

    private static double Puntuar(DefinicionIntencion definicion, ArregloDinamico<string> palabras, string conEspacios)
    {
        double total = 0;
        foreach (PalabraClave clave in definicion.Claves)
        {
            if (clave.EsFrase)
            {
                if (conEspacios.Contains(" " + clave.Texto + " ", StringComparison.Ordinal))
                {
                    total += clave.Peso;
                }
                continue;
            }
            double mejor = 0;
            for (int i = 0; i < palabras.Cantidad && mejor < 1.0; i++)
            {
                mejor = Math.Max(mejor, NormalizadorTexto.Coincidencia(palabras[i], clave.Texto));
            }
            total += mejor * clave.Peso;
        }
        return total;
    }

    private static double BonoPorEntidades(Intencion intencion, EntidadesMensaje e)
    {
        return intencion switch
        {
            Intencion.EstadoPedido => e.IdPedido.HasValue ? 2.0 : 0,
            Intencion.HistorialPedido => e.IdPedido.HasValue ? 2.0 : 0,
            Intencion.RastrearGuia => e.Guia != null ? 3.0 : 0,
            Intencion.Producto => e.Sku != null ? 3.0 : e.TerminoProducto != null ? 1.0 : 0,
            Intencion.RutaVehiculo => e.Vehiculo != null ? 1.0 : 0,
            Intencion.Vehiculos => e.Vehiculo != null ? 1.0 : 0,
            Intencion.CaminoEntreNodos => e.CantidadNodos >= 2 ? 3.0 : 0,
            Intencion.PedidosPorEstado => e.EstadoPedido.HasValue ? 1.5 : 0,
            Intencion.Clientes => e.Cliente != null ? 2.0 : 0,
            Intencion.TramosCerrados => e.IdTramo.HasValue ? 0.5 : 0,
            _ => 0
        };
    }
}
