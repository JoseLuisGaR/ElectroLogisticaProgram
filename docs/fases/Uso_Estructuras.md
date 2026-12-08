<!-- Ruta: docs/fases/Uso_Estructuras.md · Responsable: B (Bárbara Sofía Montalvo Ontiveros) · Fase 8 -->

# Cómo se usan las estructuras para resolver los problemas

Todas las estructuras están hechas desde cero en `src/Electro.Core` (sin `List<T>`, `Dictionary`, `Queue`, `Stack` ni LINQ; lo verifica `ArquitecturaTests`). La tabla va del problema del negocio a la estructura que lo resuelve y por qué es la adecuada.

## Mapa problema → estructura

| Problema del negocio | Estructura | Por qué esa y no otra | Operación clave y costo | Archivo |
|---|---|---|---|---|
| Recibir solicitudes de venta en ráfagas sin perder ninguna ni cambiar su orden | **Cola circular** (capacidad fija) y **cola enlazada** (sin límite) | FIFO respeta el orden de llegada; la circular reutiliza el arreglo sin mover elementos y avisa cuando está llena (la solicitud se rechaza, no se pierde en silencio) | Encolar / desencolar O(1) | `Estructuras/Lineales/ColaCircular.cs`, `ListaEnlazadaCola.cs` |
| Guardar colecciones que crecen (pedidos, tramos, resultados) | **Arreglo dinámico** | Acceso por índice O(1) y crecimiento por duplicación | Agregar O(1) amortizado | `Estructuras/Lineales/ArregloDinamico.cs` |
| Despachar primero lo más urgente | **Montículo binario** (cola de prioridad) con posición indexada | Extraer el máximo y reordenar en O(log n); la posición indexada permite sacar un pedido cancelado sin recorrer todo | Encolar, extraer, eliminar O(log n) | `Estructuras/Monticulo/MonticuloBinario.cs`, `Despacho/ColaDespacho.cs` |
| Deshacer la última venta, cancelación o reasignación | **Pila** (`PilaArreglo`) persistida en `bitacora_operaciones` | La última operación es la primera que se revierte: LIFO puro | Apilar / desapilar O(1) | `Despacho/PilaDeshacer.cs` |
| Auditar todo lo que pasa, incluidos los rechazos | **Pila de solo apilar** (`BitacoraAuditoria`) | La consulta natural es «lo más reciente primero» (tope); nunca se hace *pop*, así que deshacer también queda registrado | Registrar O(1); ver k recientes O(k) | `Auditoria/BitacoraAuditoria.cs` |
| Buscar un producto por SKU o un envío por guía al instante | **Árbol binario de búsqueda** balanceado | Búsqueda O(log n) en memoria sin ir a disco; se construye balanceado desde `ORDER BY` (altura ⌈log₂(n+1)⌉) y el recorrido inorden da el catálogo ordenado | Buscar, insertar, eliminar O(log n) | `Estructuras/Arboles/ArbolBinarioBusqueda.cs` |
| Representar calles y tramos entre almacenes, centros y domicilios | **Grafo ponderado dirigido con lista de adyacencia** | La red es dispersa (E ≈ 3V): la lista ocupa O(V + E) y recorre solo los vecinos reales | Recorrer salidas O(grado) | `Grafos/GrafoLogistico.cs` |
| Ver y editar toda la red como una tabla; saber al instante si existe i → j | **Matriz de adyacencia** (vista V × V) | Consulta O(1) y es la forma natural de editar celda por celda; se construye desde la lista cuando se necesita | Construir O(V² + E); consultar O(1) | `Grafos/MatrizAdyacencia.cs` |
| Conectar dos nodos con un tramo nuevo | Inserción al inicio de la **lista enlazada de salidas** + **ABB** de tramos por id | Enlazar es O(1); el ABB evita ids duplicados en O(log E) | Agregar arista O(log E) | `GrafoLogistico.AgregarArista`, `ServicioRutas.ConectarTramo` |
| Camino más corto entre dos puntos | **Dijkstra** con el **montículo** | Costos no negativos; el montículo da siempre el nodo más cercano pendiente | O((V + E) log V) | `Grafos/Dijkstra.cs` |
| Reconstruir el camino a partir de los predecesores | **Recursión** sobre el arreglo de predecesores | El camino sale en orden natural al volver de la recursión | O(longitud del camino) | `Caminos/ReconstructorCamino.cs` |
| Ordenar las paradas de un camión | **Vecino más cercano** sobre árboles de Dijkstra | Heurística rápida y explicable para el TSP | O(k · (V + E) log V) | `Grafos/VecinoMasCercano.cs` |
| Recalcular solo las rutas afectadas cuando cambia un tramo | Árboles de Dijkstra guardados por ruta | Si el tramo no está en el árbol (empeora) ni acorta un destino (mejora), la ruta no cambia | Detección O(R · A · k · V) | `Grafos/RuteadorDinamico.cs` |
| Cargar los paquetes en los camiones sin rebasar volumen ni peso | **First-Fit Decreasing** sobre la **lista enlazada de la flota** | Acomodar primero lo grande reduce vehículos usados; doble restricción en `Vehiculo.Cabe` | O(n log n + n · m) | `Asignacion/FirstFitDecreasing.cs`, `Dominio/Logistica/FlotaVehicular.cs` |
| No rebasar la capacidad de un almacén | Agregado SQL Σ(stock × volumen) dentro de la transacción + **MergeSort** de almacenes por espacio libre | La validación en la misma transacción impide carreras; ordenar por espacio libre da la sugerencia de desborde | Validar O(inventario del almacén); ordenar O(a log a) | `Servicios/ServicioAlmacen.cs` |
| Ordenar pedidos por precio, peso, CP o urgencia | **QuickSort 3 vías**, **MergeSort**, **HeapSort**, **RadixSort LSD** | Quick: rápido en promedio y O(n) con muchas claves iguales; Merge: estable; Heap: O(n log n) garantizado con O(1) de memoria; Radix: lineal con clave numérica | Ver tabla de complejidad | `Ordenamiento/*` |

## Recorrido de un pedido por las estructuras

1. **Recepción.** La solicitud entra a la **cola circular** de recepción. Si está llena se rechaza y se informa.
2. **Venta.** Al procesarla, `RegistroVentasDao` descuenta stock en SQLite dentro de una transacción. Tras el COMMIT, el pedido entra al **montículo** (cola de despacho), su guía al **ABB de guías** y la operación a la **pila de deshacer**; el evento va a la **pila de auditoría**.
3. **Despacho por lotes.** Se toman del **montículo** los *k* pedidos de mayor prioridad (tamaño de lote). Se agrupan por almacén y se acomodan con **FFD** en los vehículos de ese almacén, respetando volumen **y** peso. Lo que no cabe se queda en el montículo para el siguiente lote.
4. **Ruta.** Para cada camión, **Dijkstra** (con el **montículo**) sobre el **grafo** calcula distancias; el **vecino más cercano** ordena las paradas; la **recursión** reconstruye cada tramo del recorrido.
5. **Cambio en la red.** Cerrar, abrir, cambiar el costo o **conectar** un tramo (o editar la **matriz de adyacencia**) actualiza SQLite, luego la **lista de adyacencia**, y el **ruteador dinámico** recalcula solo las rutas afectadas.
6. **Errores y reversión.** Si hay que cancelar, la **pila de deshacer** revierte la última operación; la **pila de auditoría** conserva ambas (la original y la reversión).
7. **Consulta.** Buscar un SKU o una guía es una búsqueda en el **ABB** (O(log n), sin disco). Los reportes ordenan con el algoritmo adecuado al criterio.

## Por qué la memoria siempre coincide con SQLite

SQLite es la fuente de verdad. Toda escritura sigue el orden **BEGIN → SQL → COMMIT → actualizar la estructura en memoria**; si algo falla hay ROLLBACK y la memoria no se toca. Al iniciar, `CargadorMemoria` reconstruye el montículo, la pila de deshacer, la flota, los ABB, el grafo y las rutas desde la base, y la pila de auditoría se siembra con `bitacora_operaciones`.
