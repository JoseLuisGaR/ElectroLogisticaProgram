<!-- Ruta: docs/reporte/24_ordenamiento_rendimiento.md · Responsables: A (Stephanny Elizabeth Torres Romo) — banco de benchmarks y gráficas; B (Bárbara Sofía Pérez Romo) — QuickSort y comparadores; C (José Luis García Robinson) — MergeSort y benchmarks de SQLite · Fase 6 -->

## Ordenamiento masivo y rendimiento

### Comparador genérico

Los tres algoritmos implementan `IOrdenador<T>` y reciben un `IComparador<T>` propio, así que ordenan cualquier tipo por cualquier criterio sin modificarse (principio abierto/cerrado). `FabricaComparadores.Crear(criterio, descendente)` entrega el comparador de pedidos por **precio**, **peso**, **código postal** (ordinal, para agrupar entregas por zona) o **urgencia**. `ComparadorInverso<T>` invierte el sentido.

### QuickSort con mediana de tres y partición en tres vías

1. **Pivote por mediana de tres.** Se ordenan entre sí los elementos inicial, central y final del rango y se toma el central. Con datos ya ordenados o invertidos, un pivote fijo (el primero o el último) produce particiones de tamaño n − 1 y 0, es decir, O(n²). La mediana de tres toma el centro real en esos casos.
2. **Partición en tres vías** (Dijkstra, «bandera holandesa»). Un recorrido deja tres zonas: menores, **iguales** y mayores que el pivote. La zona de iguales ya está en su lugar definitivo y no se vuelve a procesar.

**Por qué tres vías para la urgencia.** La urgencia tiene **pocos valores distintos (1 a 5) y muchísimos repetidos**: en 100,000 pedidos, cada valor aparece unas 20,000 veces. Con una partición de dos vías, los bloques de claves iguales se siguen dividiendo una y otra vez. Esquemas como el de Lomuto, que mandan los iguales a un solo lado, generan particiones extremadamente desbalanceadas y se degradan hacia O(n²). Con tres vías, cada partición fija de golpe todas las copias del pivote: con k claves distintas el costo es O(n·k) (cinco pasadas lineales para la urgencia), y con claves casi todas distintas sigue siendo O(n log n) esperado (Sedgewick y Wayne, 2011). La prueba `CienMilPedidosPorUrgencia_CincoClavesMuyRepetidas` comprueba que la profundidad de recursión no pasa de 5 con 100,000 pedidos.

**Sin desbordamiento de pila.** Tras cada partición se hace recursión solo sobre la parte **menor** y se itera sobre la mayor. Así cada llamada recursiva recibe a lo más la mitad del rango y la profundidad queda acotada por ⌊log₂ n⌋ (≤ 17 para 100,000), incluso con datos ordenados o invertidos. Lo verifican `CienMilOrdenados_ProfundidadLogaritmica` y `CienMilInvertidos_SinDesbordamiento`.
