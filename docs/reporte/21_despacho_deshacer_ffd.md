<!-- Ruta: docs/reporte/21_despacho_deshacer_ffd.md · Responsables: B (Bárbara Sofía Pérez Romo) — montículo, cola y pila; A (Stephanny Elizabeth Torres Romo) — First-Fit Decreasing · Fase 3 -->

## Despacho priorizado, auditoría y asignación de carga

### Cola de prioridad con montículo binario

Los pedidos pendientes se despachan por prioridad, no por orden de llegada. La cola usa un **montículo binario de mínimo** sobre un arreglo (Cormen et al., 2022): para el nodo i, su padre está en ⌊(i − 1)/2⌋ y sus hijos en 2i + 1 y 2i + 2. El «mínimo» lo define un comparador propio (`IComparador<T>`), así que el mismo montículo sirve para el despacho y, en la Fase 5, para Dijkstra.

**Prioridad.** El puntaje es urgencia × 10 + peso del tipo de entrega (Express 3, Estándar 2, Programada 1). La urgencia domina: cualquier pedido de urgencia 5 sale antes que uno de urgencia 4. Dentro de la misma urgencia, Express va primero. A igual puntaje sale el pedido más antiguo y, si también empatan en fecha, el de menor id. Este último criterio hace el orden total y determinista, de modo que las pruebas son reproducibles.

**Eliminar un pedido concreto.** Deshacer una venta debe sacar su pedido de la cola aunque no esté en el tope. Una búsqueda lineal costaría O(n). En su lugar, cada elemento implementa `IPosicionMonticulo` y guarda su índice actual en el arreglo, que se actualiza en cada intercambio. `ColaDespacho` localiza el elemento de un pedido en O(1) mediante un **arreglo de dirección directa** indexado por el id del pedido; no es una tabla hash, porque el id es la posición. Con el índice conocido, eliminar consiste en mover el último elemento al hueco y restaurar la propiedad con una subida o una bajada: O(log n).

**Tabla 38**  
*Complejidad del montículo binario y de la cola de despacho*

| Operación | Tiempo | Justificación |
|---|---|---|
| `Insertar` / `Encolar` | O(log n) | Una subida de a lo más ⌊log₂ n⌋ niveles |
| `Extraer` / `ExtraerSiguiente` | O(log n) | El último pasa a la raíz y baja |
| `VerTope` / `VerSiguiente` | O(1) | Raíz del arreglo |
| `Eliminar(e)` / `EliminarPedido(id)` | O(log n) | Posición guardada en el elemento + índice directo O(1) |
| `Reubicar(e)` | O(log n) | Subida o bajada desde la posición guardada |
| `Contiene` | O(1) | Comprueba que la posición guardada apunte al mismo objeto |
| `EnOrdenDePrioridad` | O(n log n) | Copia en un montículo auxiliar y extrae; la cola real no cambia |
| Espacio | O(n) + O(id máximo) | Arreglo del montículo e índice directo |

Subir y bajar son **iterativos**, así que el montículo no consume pila de llamadas. Al extraer o eliminar, la casilla liberada se pone en `null` y la posición del elemento en −1 (regla 8). La prueba `Extraer_NoRetieneElElemento` lo comprueba con `WeakReference`.

**Enlace con SQLite.** Al iniciar, `CargadorMemoria.CargarCola` lee `v_pedidos_pendientes` (filtrada por `ix_pedidos_estado`) y encola cada pedido: O(n log n). Una venta se encola solo después del COMMIT de su transacción, y una asignación saca los pedidos de la cola también después del COMMIT.

### Pila de auditoría y deshacer persistente

Cada operación revertible (venta, cancelación, devolución y reasignación) se registra en dos lugares: en `bitacora_operaciones` dentro de la misma transacción que la operación, y en una `PilaArreglo<T>` en memoria después del COMMIT. El id de bitácora crece con cada operación; la pila exige ids crecientes del fondo al tope, de modo que su orden LIFO coincide con el de la base.

**Tabla 39**  
*Operaciones revertibles y su inversa*

| Operación | Carga útil (JSON) | Operación inversa | No reversible si… |
|---|---|---|---|
| VENTA | pedido, envío, guía, almacén y renglones | Devuelve stock, pedido y envío → CANCELADO, anula la asignación vigente, sale de la cola y del ABB de guías | El pedido ya está EN_RUTA o ENTREGADO |
| CANCELACION | Lo anterior + estado previo + asignación anulada | Vuelve a descontar stock, restaura el estado y la asignación y reencola si estaba PENDIENTE | Ya no hay stock suficiente (ROLLBACK; la operación sigue en la pila) |
| DEVOLUCION | Pedido, envío, almacén y renglones | Vuelve a descontar stock; pedido y envío → ENTREGADO | Ya no hay stock suficiente |
| REASIGNACION | Asignaciones y vehículos anterior y nuevo | Anula la asignación nueva y reactiva la anterior | El envío ya salió o el vehículo anterior ya no tiene capacidad |

**Orden del deshacer.** (1) Se lee el tope sin sacarlo. (2) La inversa se ejecuta en su propia transacción, que además marca la fila como `REVERTIDA`; `BitacoraDao.MarcarRevertida` verifica en la base que sea la operación aplicada de mayor id. (3) Solo después del COMMIT se hace `pop` y se actualizan la cola y la carga de los vehículos. Si la inversa falla, la base no cambia (ROLLBACK) y la operación permanece en la pila, lista para reintentarse.

**Persistencia.** Como el historial vive en SQLite, al reabrir la aplicación `CargadorMemoria.CargarPila` lee las filas `APLICADA` en orden ascendente y reconstruye la pila en O(n). La prueba `Esc03_DeshacerVentaDespuesDeCerrarYReabrir` registra una venta, abre un sistema nuevo sobre la misma base y la deshace. `DeshacerEnCadena_HastaUnaVentaYaEnRuta` revierte diez operaciones consecutivas de los datos de prueba y comprueba que la undécima, la venta de un pedido que ya va en ruta, se rechaza.

**Tabla 40**  
*Complejidad de la pila de deshacer*

| Operación | Tiempo | Espacio |
|---|---|---|
| `Apilar` | O(1) amortizado | O(n) |
| `Desapilar`, `VerTope` | O(1) | — |
| Reconstrucción al iniciar | O(n) | O(n) |
| Operación inversa | O(r) renglones + O(log n) para la cola | — |

### Asignación de carga con First-Fit Decreasing

**El problema.** Repartir los paquetes de un lote entre los vehículos sin exceder su capacidad es una variante del **problema de empaquetado** (*bin packing*). Decidir si n objetos caben en k contenedores es NP-completo, y minimizar el número de contenedores es NP-difícil (Garey y Johnson, 1979). En este sistema cada vehículo tiene **dos** capacidades, volumen y peso, por lo que es la versión vectorial de dos dimensiones, al menos igual de difícil. Ningún algoritmo conocido garantiza el óptimo en tiempo polinomial; con los tamaños de un lote (decenas de pedidos) una búsqueda exhaustiva explotaría combinatoriamente: hay mⁿ formas de repartir n paquetes en m vehículos.

**La heurística.** First-Fit Decreasing (FFD):

1. Ordenar los paquetes de **mayor a menor volumen**, con desempate por peso descendente y luego por id.
2. Recorrer los vehículos en el orden de la flota y colocar cada paquete en el **primero** en el que quepan a la vez su volumen y su peso.
3. Si no cabe en ninguno, queda sin asignar y permanece en la cola de despacho.

**Por qué esta heurística:**

- **Garantía conocida.** En una dimensión, FFD usa a lo más 11/9 · OPT + 6/9 contenedores, y esa cota es ajustada (Dósa, 2007): en el peor caso usa alrededor de un 22 % más que el óptimo. En dos dimensiones la cota teórica es más débil, pero el razonamiento que la hace funcionar se mantiene: colocar primero los objetos grandes deja los pequeños para rellenar huecos.
- **Por qué ordenar por volumen.** En electrodomésticos el volumen es el recurso que se agota primero. Una camioneta de 12 m³ y 3,500 kg admite unos 19 refrigeradores de 0.62 m³ por volumen, pero unos 60 por peso (58 kg cada uno). El peso se verifica igualmente en cada colocación.
- **Costo y simplicidad.** El orden cuesta O(n log n); se obtiene extrayendo de un `MonticuloBinario<T>`, porque QuickSort no se implementa hasta la Fase 6. La colocación cuesta O(n·m). El resultado es determinista y fácil de explicar al despachador.
- **Alternativas descartadas.** Next-Fit es más rápido pero desperdicia más espacio. Best-Fit tiene garantías similares pero exige buscar el mejor hueco en cada paso. La programación lineal entera da el óptimo, pero requiere un solucionador externo y su tiempo no está acotado.

**Integración con el despacho.** `ServicioAsignacion.AsignarSiguienteLote(k)` combina las dos estructuras:

1. Toma los k pedidos más prioritarios de una copia de la cola.
2. Los **agrupa por almacén de origen** y ejecuta FFD por grupo con los vehículos de base en ese almacén, porque un vehículo no puede cargar en otro almacén.
3. Persiste todas las asignaciones en una transacción, con los pedidos pasando a `ASIGNADO`.
4. Tras el COMMIT, los saca de la cola y suma la carga a cada vehículo.

`FirstFitDecreasing` no modifica la flota: simula con arreglos de capacidad libre, para respetar la regla 2.

**Tabla 41**  
*Complejidad de First-Fit Decreasing*

| Paso | Tiempo | Espacio |
|---|---|---|
| Ordenar n paquetes por volumen (montículo) | O(n log n) | O(n) |
| Colocar cada paquete en el primer vehículo con capacidad | O(n · m) | O(m) |
| Total | O(n log n + n · m) | O(n + m) |

**Verificación.** `FirstFitDecreasingTests` comprueba:

- Que ningún vehículo exceda su volumen ni su peso (ESC-06).
- Que un paquete pesado que cabe por volumen pase al siguiente vehículo.
- Que se respete la carga previa de cada vehículo y que no se modifiquen la flota ni la entrada.
- Que la instancia {0.7, 0.6, 0.5, 0.5, 0.5, 0.4, 0.2, 0.2, 0.1} con capacidad 1.0 use 4 vehículos, el óptimo, porque la suma es 3.7.

`DeshacerPersistenteTests.AsignarLote_PorAlmacenPersisteYActualizaMemoria` verifica el flujo completo contra SQLite.

**Tabla 42**  
*Lote de los datos de prueba (`Electro.Consola --ffd 10`)*

[PEGAR RESULTADO: salida de `--ffd 10` (asignaciones por vehículo y carga antes y después)]

*Análisis esperado:* los tres pedidos del Almacén Central Norte (1, 2 y 3) se asignan a CLM-101 y los tres del Almacén Central Sur (4, 5 y 6) a CLM-201, colocados de mayor a menor volumen. Ninguno queda sin lugar, porque el lote ocupa 1.36 m³ en el Norte y 0.75 m³ en el Sur, frente a 12 m³ de capacidad de cada camioneta. La cola queda vacía y la carga de cada vehículo aumenta exactamente en la suma de sus paquetes.
