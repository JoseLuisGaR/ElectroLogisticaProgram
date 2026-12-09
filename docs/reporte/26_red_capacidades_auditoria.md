<!-- Ruta: docs/reporte/26_red_capacidades_auditoria.md · Responsables: A (Stephanny Elizabeth Torres Romo) — red modificable y ordenamientos; B (Bárbara Sofía Montalvo Ontiveros) — pila de auditoría y HeapSort; C (José Luis García Robinson) — capacidad de almacenes y RadixSort · Fase 8 -->

## Red modificable, capacidades, auditoría y ordenamientos eficientes

Esta sección documenta la Fase 8 (revisión y correcciones), que completa los puntos de la lista de verificación del proyecto que no estaban cubiertos o lo estaban solo en parte.

| Punto de la lista | Estado antes de la Fase 8 | Qué se agregó | Dónde |
|---|---|---|---|
| Conectar tramos para modificar rutas | Solo abrir, cerrar o cambiar costo de tramos existentes | `ServicioRutas.ConectarTramo` (SQLite → grafo → recálculo de rutas) y botón «Conectar tramo» | `Servicios/ServicioRutas.cs`, `Datos/Dao/RedDao.cs`, pestaña Rutas |
| Matriz de adyacencia modificable | No existía (el grafo es lista de adyacencia) | `MatrizAdyacencia` (vista V × V) y editor de celdas | `Grafos/MatrizAdyacencia.cs`, `ServicioRutas.ModificarCeldaMatriz`, pestaña Rutas → «Matriz de adyacencia…» |
| Tamaños de lote | Ya existía | Documentado y auditado | `ServicioAsignacion.AsignarSiguienteLote`, pestaña Despacho |
| Ordenamientos más eficientes (complejidad y gráficas) | QuickSort, MergeSort, InsertionSort | HeapSort y RadixSort LSD, fichas de complejidad | `Ordenamiento/HeapSort.cs`, `Ordenamiento/RadixSortLsd.cs`, `Ordenamiento/ComplejidadOrdenamiento.cs` |
| Ejecutar ordenamientos con gráfica comparativa logarítmica | Solo por consola + script lineal | Pestaña «Ordenamiento» con gráfica log-log y `ordenamiento_comparacion_log.png` | `Pestanas/PestanaOrdenamiento.cs`, `Diseno/GraficaLogaritmica.cs`, `scripts/graficas.py` |
| Números y dinero alineados a la derecha, decimales fijos | Alineación parcial; decimales variables | Formato fijo por tipo y columna, como Excel | `Diseno/Tema.cs` (`FormatoNumerico`) |
| Restricciones de pesos | Ya existía (volumen **y** peso por vehículo) | Visible en la pestaña «Capacidades» | `Dominio/Logistica/Vehiculo.cs`, `Asignacion/FirstFitDecreasing.cs` |
| Red y rutas por grafos | Ya existía | Se suma la matriz y la conexión de tramos | `Grafos/*` |
| Capacidad del almacén | No existía | Columna `almacenes.capacidad_m3`, `ServicioAlmacen` y migración | `sql/DDL.sql`, `Servicios/ServicioAlmacen.cs`, pestaña «Capacidades» |
| Capacidad de camiones y qué pasa si no caben | Ya existía (FFD); sin explicación en pantalla | Política mostrada en la pestaña «Capacidades» | `ServicioAsignacion`, `PestanaAlmacenes.cs` |
| Auditoría (pila) | Pila de deshacer (hace *pop*) | `BitacoraAuditoria`: pila de solo apilar con éxitos y rechazos | `Auditoria/*.cs`, pestaña «Auditoría» |

### Conectar tramos y matriz de adyacencia

El grafo sigue guardándose como **lista de adyacencia** (O(V + E), ideal para Dijkstra en una red dispersa: 14 nodos y 42 tramos, densidad 23.1 %). La matriz es una **vista densa** que se construye bajo demanda en O(V² + E) y responde «¿hay tramo i → j y cuánto cuesta?» en O(1).

| Edición de la celda [i, j] | Operación sobre la red | Recálculo de rutas |
|---|---|---|
| Celda vacía → costo c | `ConectarTramo(i, j, km ≈ c × 0.5, c)` | Como una apertura: solo las rutas cuyo destino se acorta (`d_s(u) + c + d_v(x) < d_s(x)`) |
| Costo c → costo c′ | `CambiarCostoTramo` | Aumento: rutas cuyo camino usa el tramo. Disminución: rutas que mejoran |
| Costo → vacía | `CerrarTramo` | Rutas cuyo camino usa el tramo |
| Celda en rojo (cerrado) → costo | `AbrirTramo` + `CambiarCostoTramo` si cambió | Rutas que mejoran |

Cada cambio sigue la regla de sincronización: **persistir en SQLite → COMMIT → actualizar el grafo → recalcular las rutas afectadas en una segunda transacción**. El nuevo tipo `TipoCambioTramo.Conexion` se trata como una apertura de un tramo que antes costaba ∞. La unicidad (origen, destino) ya la garantizaba `ux_tramos_origen_destino`; el servicio la valida antes para dar un mensaje claro, y el intento rechazado queda en la auditoría.

### Capacidad del almacén y de los camiones

**Almacén.** La capacidad es volumétrica (m³), porque es lo que limita físicamente un almacén de electrodomésticos. La ocupación es Σ (stock × volumen unitario) y la calcula SQLite con un `JOIN` agregado.

| Almacén | Capacidad | Ocupación con el DML | % |
|---|---:|---:|---:|
| ALM-NTE | 120.000 m³ | 90.250 m³ | 75.2 % |
| ALM-SUR | 120.000 m³ | 93.860 m³ | 78.2 % |
| SUC-CEN | 20.000 m³ | 11.440 m³ | 57.2 % |

¿Qué pasa si ya no cabe?

1. La entrada (`ServicioAlmacen.Reabastecer` o el stock inicial de un alta en el catálogo) se valida **dentro de la misma transacción** que la escribe, de modo que dos entradas simultáneas no pueden rebasar la capacidad.
2. Si no cabe, se **rechaza completa** (nunca se acepta a medias) con `CapacidadAlmacenExcedidaException`, que indica cuántas piezas sí caben y sugiere el almacén con mayor volumen libre que admite el lote completo (desborde). Los almacenes se ordenan por espacio libre con MergeSort.
3. El rechazo queda en la pila de auditoría.
4. Las devoluciones y cancelaciones no se bloquean: regresan mercancía que salió del mismo almacén. Si por entradas intermedias se supera el 100 %, la pestaña lo marca en rojo para redistribuir.

**Camiones.** Cada vehículo tiene doble restricción (volumen **y** peso). Los pedidos se asignan así:

1. Se toma de la cola de prioridad (montículo) un **lote** del tamaño elegido en Despacho.
2. El lote se agrupa por almacén de origen; cada grupo solo usa los vehículos con base en ese almacén.
3. First-Fit Decreasing: paquetes de mayor a menor volumen, cada uno al primer vehículo donde quepan a la vez su volumen y su peso (`Vehiculo.Cabe`).
4. Un paquete que no cabe en ningún vehículo **no se pierde**: queda en `ResultadoAsignacion.NoAsignados`, sigue en la cola con su prioridad y entra en el siguiente lote, cuando se liberen vehículos.
5. Todas las asignaciones del lote se guardan en una transacción; la memoria (cola y carga de los vehículos) cambia solo después del COMMIT.

### Auditoría con pila

`BitacoraAuditoria` guarda `EventoAuditoria` (secuencia, fecha, área, acción, detalle y resultado) en una `PilaArreglo<T>`. La consulta recorre del **tope** (lo más reciente) al fondo, que es el orden natural de una auditoría.

| Pila | Operaciones | Para qué |
|---|---|---|
| Pila de deshacer (`PilaDeshacer`) | Apilar al vender o cancelar; **desapilar** al revertir | Deshacer la última operación |
| Pila de auditoría (`BitacoraAuditoria`) | **Solo apilar** (append-only) | Rastro completo: ventas, deshacer, despacho, asignación, rutas, almacén y catálogo, incluidos los intentos **rechazados** |

Al iniciar, la pila se siembra con las operaciones aplicadas de `bitacora_operaciones`, de modo que la historia persistida sobrevive al reinicio. Registrar es O(1) amortizado, consultar los k más recientes es O(k) y filtrar es O(n).

### Ordenamientos más eficientes

| Algoritmo | Mejor | Promedio | Peor | Espacio | Estable | Uso en el programa |
|---|---|---|---|---|---|---|
| QuickSort (mediana de 3, 3 vías) | O(n) | O(n log n) | O(n²) improbable | O(log n) | No | Ordenar pedidos en pantalla; con muchas claves repetidas (urgencia) la partición de 3 vías llega a O(n) |
| MergeSort | O(n log n) | O(n log n) | O(n log n) | O(n) | Sí | Cuando importa conservar el orden entre empates; almacenes por espacio libre |
| **HeapSort** (nuevo) | O(n log n) | O(n log n) | O(n log n) | O(1) | No | Peor caso garantizado sin memoria extra; es la idea del montículo de la cola de despacho |
| **RadixSort LSD** (nuevo) | O(d·(n + b)) | O(d·(n + b)) | O(d·(n + b)) | O(n + b) | Sí | El más rápido con n grande y clave numérica (precio, peso, CP, urgencia): no compara |
| InsertionSort (referencia) | O(n) | O(n²) | O(n²) | O(1) | Sí | Solo para mostrar el crecimiento cuadrático (n ≤ 10,000) |

RadixSort usa base b = 256 y a lo sumo d = 8 pasadas sobre una clave de 64 bits; omite las pasadas en las que todos los elementos comparten el byte (por ejemplo, la urgencia 1–5 se ordena en una sola pasada). Los reales no negativos (precio y peso) se convierten a su patrón de bits IEEE-754, que conserva el orden como entero sin signo.

**Gráfica comparativa logarítmica.** En escala log-log una curva c·n^k es una recta de pendiente k. Así se distinguen a simple vista RadixSort (pendiente ≈ 1), Quick, Merge y HeapSort (≈ 1.1, n log n) e InsertionSort (≈ 2) aunque sus tiempos difieran en órdenes de magnitud. La gráfica se genera de dos formas:

- En la app: pestaña **Ordenamiento** → elegir criterio, tamaños y corridas → «Ejecutar comparativa».
- Para el reporte: `dotnet run -c Release --project src/Electro.Consola -- --bench-orden` y después `python scripts/graficas.py` (produce `ordenamiento_comparacion_log.png`).

[PEGAR RESULTADO: figura `resultados/graficas/ordenamiento_comparacion_log.png` y tabla de tiempos de la pestaña Ordenamiento]

### Formato numérico

Todas las rejillas aplican el formato desde `Tema.FormatoNumerico`, según el tipo de la columna (como en una hoja de cálculo): el texto se alinea a la izquierda y los números a la derecha, con encabezado también a la derecha.

| Tipo de dato | Formato | Ejemplo |
|---|---|---|
| Dinero (`decimal`) | `C2` (es-MX) | $12,499.00 |
| Enteros | `N0` (ids sin separador) | 1,250 |
| Peso, porcentajes | `N1` | 78.2 |
| Volumen (m³), tiempos (ms) | `N3` | 93.860 |
| Otros reales (km, minutos) | `N2` | 12.50 |

### Pruebas de la Fase 8

`tests/Electro.Tests/Fase8` agrega 22 casos (el total pasa de 415 a 437, todos en verde):

- `RedModificableTests`: la matriz refleja el DML; conectar vuelve alcanzable un destino aislado (DOM-09) y persiste tras reiniciar; duplicados y lazos se rechazan y se auditan; edición de celdas (conectar, cambiar, cerrar, reabrir) y la diagonal no se edita.
- `CapacidadAlmacenTests`: ocupación, rechazo completo con sugerencia de desborde, aceptación hasta llenar y migración idempotente.
- `OrdenamientosEficientesTests`: HeapSort contra `Array.Sort` (0, 1, 2, 33 y 20,000 elementos), Heap y Radix en los cuatro criterios, estabilidad de Radix y el banco con 5 algoritmos.
- `BitacoraAuditoriaTests`: orden LIFO, filtros, siembra desde SQLite y deshacer registrado como evento nuevo.
- `RestriccionesCheckTests` suma `ck_almacenes_capacidad`.
