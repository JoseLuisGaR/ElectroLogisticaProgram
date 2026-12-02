// Ruta: src/Electro.Core/Asistente/BaseConocimiento.cs · Responsable: C
namespace Electro.Core.Asistente;

/// <summary>
/// Guía de la aplicación: textos breves y con pasos numerados (la documentación debe ser concreta y
/// centrada en la tarea, heurística 10 de Nielsen). Cada texto corresponde a una intención de guía.
/// </summary>
public static class BaseConocimiento
{
    /// <summary>Qué es la aplicación y cómo está organizada.</summary>
    public const string General =
        "ElectroLogística administra la venta, el almacén, el despacho y las rutas de entrega de una distribuidora de electrodomésticos en Monclova.\n\n" +
        "Secciones (Ctrl+1 a Ctrl+5):\n" +
        "1. Ventas: carrito, registro de la venta, cancelación, devolución e historial.\n" +
        "2. Despacho: cola por prioridad, asignación de lotes a vehículos, entregas y deshacer.\n" +
        "3. Inventario: búsqueda por SKU o guía, filtros, alta, cambio de precio y baja.\n" +
        "4. Rutas: camino mínimo con traza de Dijkstra, ruta de cada vehículo y cierre o apertura de tramos.\n" +
        "5. Estado: filas por tabla de la base de datos.\n\n" +
        "Todo se guarda primero en SQLite y después se actualiza la memoria, así que los datos sobreviven a un cierre inesperado.";

    /// <summary>Cómo vender, cancelar y devolver.</summary>
    public const string Ventas =
        "Para registrar una venta (sección Ventas):\n" +
        "1. Elija el cliente y el almacén de origen.\n" +
        "2. Indique la urgencia (1 a 5) y el tipo de entrega.\n" +
        "3. Escriba el SKU (se autocompleta), la cantidad y pulse Agregar o Enter. Repita por cada producto.\n" +
        "4. Revise el total estimado y pulse «Registrar venta».\n\n" +
        "La venta se guarda en una sola transacción: descuenta el stock, genera el folio y la guía y encola el pedido para despacho. Si falta stock, no se guarda nada.\n\n" +
        "Para cancelar o devolver: seleccione el pedido en la tabla, pulse «Cancelar pedido» o «Registrar devolución» y escriba el motivo. Ambas se pueden deshacer desde Despacho.";

    /// <summary>Cómo despachar.</summary>
    public const string Despacho =
        "En la sección Despacho:\n" +
        "1. La cola muestra los pedidos pendientes en orden de prioridad.\n" +
        "2. Indique el tamaño del lote y pulse «Asignar lote»: los pedidos de mayor prioridad se acomodan en los vehículos de su almacén con First-Fit Decreasing.\n" +
        "3. Para mover un envío a otro vehículo, escriba su número, elija el vehículo y pulse «Reasignar».\n" +
        "4. Registre el avance con «Marcar en ruta» y «Marcar entregado» indicando el número de pedido.\n" +
        "5. «Deshacer última operación» revierte la operación del tope de la pila, incluso después de cerrar la aplicación.";

    /// <summary>Cómo usar el inventario.</summary>
    public const string Inventario =
        "En la sección Inventario:\n" +
        "• Buscar: escriba un SKU o un número de guía y pulse Buscar o Rastrear (usa el índice ABB en memoria).\n" +
        "• Filtrar: combine precio, marca, categoría y parte del nombre; pulse Filtrar (consulta en SQLite). «Limpiar filtros» vuelve al catálogo completo.\n" +
        "• Al seleccionar una fila verá su detalle con las existencias por almacén (⚠ marca las que están bajo el mínimo).\n" +
        "• «Agregar producto…» abre un formulario con un campo por dato.\n" +
        "• «Cambiar precio…» guarda el precio anterior en el historial.\n" +
        "• «Dar de baja» pide confirmación y quita el producto del índice.";

    /// <summary>Cómo usar las rutas.</summary>
    public const string Rutas =
        "En la sección Rutas:\n" +
        "1. Camino mínimo: elija origen y destino y pulse «Calcular camino». Verá el recorrido, el costo en minutos, los kilómetros y la traza de Dijkstra paso a paso.\n" +
        "2. Ruta de un vehículo: elija el vehículo y pulse «Planificar ruta». Las paradas se ordenan con la heurística del vecino más cercano y se guarda la hoja de ruta.\n" +
        "3. Ruteo dinámico: seleccione un tramo y pulse «Cerrar tramo», «Abrir tramo» o «Cambiar costo». Solo se recalculan las rutas afectadas.\n\n" +
        "Un destino sin camino aparece como INALCANZABLE en lugar de causar un error.";

    /// <summary>Cómo deshacer.</summary>
    public const string Deshacer =
        "Cada venta, cancelación, devolución, asignación y reasignación queda registrada en la bitácora de SQLite (la pila de deshacer).\n\n" +
        "Para revertir la última: sección Despacho → «Deshacer última operación» (Alt+D). Se aplica la operación inversa en su propia transacción y solo después se quita de la pila, así que funciona aunque haya cerrado la aplicación. Puede deshacer varias veces seguidas, de la más reciente a la más antigua.";

    /// <summary>Atajos de teclado.</summary>
    public const string Atajos =
        "Atajos de teclado:\n" +
        "• Ctrl+1 … Ctrl+5: cambiar de sección.\n" +
        "• F5: actualizar la sección actual desde SQLite.\n" +
        "• F1 o Ctrl+K: abrir o cerrar este asistente.\n" +
        "• Alt + la letra subrayada de un botón: pulsarlo (por ejemplo, Alt+R registra la venta).\n" +
        "• Enter en los campos de SKU o guía: agregar o buscar.\n" +
        "• En los diálogos, Enter acepta y Esc cancela.\n" +
        "• En el asistente, ↑ recupera su último mensaje.";

    /// <summary>Cálculo de prioridad.</summary>
    public const string Prioridad =
        "La prioridad de despacho es: urgencia × 10 + tipo de entrega (Express 3, Estándar 2, Programada 1).\n\n" +
        "Ejemplo: urgencia 5 con entrega Express = 53 puntos; urgencia 3 Estándar = 32. Sale primero el mayor puntaje; si empatan, el pedido más antiguo.\n\n" +
        "La cola es un montículo binario: obtener el siguiente cuesta O(1) y sacar o reubicar un pedido O(log n).";

    /// <summary>First-Fit Decreasing.</summary>
    public const string Ffd =
        "First-Fit Decreasing (FFD) acomoda los paquetes de un lote en los vehículos:\n" +
        "1. Ordena los paquetes de mayor a menor volumen.\n" +
        "2. Mete cada uno en el primer vehículo de su almacén donde quepa por volumen y por peso.\n" +
        "3. Lo que no cabe se queda en la cola para el siguiente lote.\n\n" +
        "El acomodo óptimo es un problema NP-difícil; FFD es rápido (O(n log n + n·v)) y usa a lo más 11/9 del óptimo + 6/9 vehículos.";

    /// <summary>Dijkstra y vecino más cercano.</summary>
    public const string Dijkstra =
        "Dijkstra calcula el camino de menor costo (minutos) desde un origen a todos los nodos de la red:\n" +
        "1. Toma el nodo no definitivo con menor distancia (montículo binario).\n" +
        "2. Relaja sus tramos abiertos: si pasar por él mejora la distancia de un vecino, la actualiza.\n" +
        "3. Repite hasta fijar todos los alcanzables. Costo: O(E log V).\n\n" +
        "Para varias paradas se usa el vecino más cercano: desde la posición actual se visita el destino pendiente más barato, y se repite. Los tramos cerrados se ignoran, por eso un domicilio puede quedar inalcanzable.";

    /// <summary>Árbol binario de búsqueda.</summary>
    public const string Abb =
        "El ABB (árbol binario de búsqueda) es el índice en memoria de SKU y de números de guía.\n\n" +
        "• Se construye balanceado desde SQLite (ORDER BY sku), con altura mínima: 24 productos → altura 5.\n" +
        "• Buscar cuesta O(log n) comparaciones, en lugar de revisar todo el catálogo.\n" +
        "• Recorridos: inorden = orden alfabético; preorden = raíz primero; postorden = raíz al final.\n\n" +
        "En Inventario puede elegir el recorrido y ver la altura actual del índice.";

    /// <summary>Persistencia en SQLite.</summary>
    public const string Sqlite =
        "Los datos viven en el archivo SQLite datos/electro.db, que es la fuente de verdad:\n" +
        "• Cada operación se ejecuta en una transacción (BEGIN → SQL → COMMIT) y solo después se actualiza la memoria. Si algo falla, se hace ROLLBACK y no cambia nada.\n" +
        "• Al iniciar, la aplicación reconstruye desde SQLite el ABB, la cola, la pila de deshacer y el grafo.\n" +
        "• Las restricciones de la base (CHECK, llaves foráneas) impiden, por ejemplo, stock negativo.\n" +
        "• La consola tiene un escenario de respaldo y restauración (--respaldo).";

    /// <summary>Qué sabe hacer el asistente.</summary>
    public const string Capacidades =
        "Puedo ayudarle de dos maneras:\n\n" +
        "📘 Guía de uso: cómo registrar una venta, despachar, usar el inventario y las rutas, deshacer, atajos, y qué son la prioridad, FFD, Dijkstra o el ABB.\n\n" +
        "📊 Consultas rápidas con datos en vivo:\n" +
        "• Resumen general del negocio.\n" +
        "• Estado e historial de un pedido (folio o número).\n" +
        "• Rastreo de guías y envíos realizados.\n" +
        "• Cola de despacho y carga de vehículos.\n" +
        "• Ruta de un vehículo, rutas activas y camino entre dos puntos.\n" +
        "• Tramos cerrados, precios, existencias y stock bajo.\n" +
        "• Ventas, ingresos, costos de rutas y pedidos por cliente.\n\n" +
        "Solo consulto: nunca modifico datos. Escriba con sus palabras, por ejemplo «¿cómo va el pedido 3?».";
}
