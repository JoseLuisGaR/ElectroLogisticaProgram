<!-- Ruta: docs/reporte/15_plan_pruebas_resultados.md · Responsable: B (Bárbara Sofía Pérez Romo) · Fase 7 -->

## Plan de pruebas y resultados

### Estrategia

Las pruebas siguen los niveles de Sommerville (2016) y la regla 6 de la guía: **cada fase de código entrega sus pruebas unitarias junto con el módulo**, y la Fase 7 completa las de integración y casos límite. Todas son automáticas, con **xUnit** (Microsoft, s. f.-d) en el proyecto `Electro.Tests`, que referencia `Electro.Core` y `Electro.Consola`, y se ejecutan con `dotnet test`.

**Tabla 30**  
*Niveles de prueba*

| Nivel | Qué verifica | Cómo |
|---|---|---|
| Unitarias | Cada estructura y algoritmo de forma aislada: pila, buffers, montículo, ABB, grafo, Dijkstra, reconstrucción, vecino más cercano, FFD, QuickSort, MergeSort | Datos sintéticos, casos borde y propiedades (por ejemplo, el montículo se mantiene válido tras cada eliminación) |
| De datos | Esquema, restricciones CHECK, llaves foráneas, índices, vistas y datos del DML | Una base temporal por prueba (`BaseDatosTemporal`) creada con DDL y DML; se intenta violar cada regla |
| De integración | Servicios + SQLite + memoria: venta, cancelación, deshacer tras reabrir, asignación, rutas, ruteo dinámico, respaldo | `SistemaElectro.Abrir` sobre una base temporal; se compara la memoria con la base |
| De recuperación | Cierre abrupto a mitad de una transacción | Un proceso aparte (`Electro.Consola --transaccion-interrumpida`) se mata antes del COMMIT |
| De arquitectura | Que App no tenga SQL ni lógica, que Core no use colecciones nativas ni LINQ y que ambas interfaces compartan Core | Análisis del código fuente y reflexión sobre el ensamblado |
| De memoria | Que los nodos retirados se liberen y no queden conexiones abiertas | `WeakReference` + `GC.Collect()`; mover el archivo de la base tras operar |

**Criterios de aceptación.** El 100 % de las pruebas debe pasar antes de cada merge a `main`. Los resultados se documentan con la salida de `dotnet test` y la captura del Explorador de pruebas.

### Pruebas por fase

**Tabla 31**  
*Inventario de pruebas automáticas (casos ejecutados, contando cada `InlineData` de una `Theory`)*

| Fase | Archivos | Casos | Contenido principal |
|---|---|---:|---|
| 2 · Arquitectura, BD y TDA | ArregloDinamico, ColaCircular, ListaEnlazadaCola, DominioLogistica, DominioVentas, EsquemaSqlite | 71 | Buffers (lleno, vuelta circular, memoria medida vs. estimada), TDA, esquema y restricciones, rollback de `EjecutorTransaccional` |
| 3 · Despacho, ventas y auditoría | PilaArreglo, MonticuloBinario, ColaDespacho, PilaDeshacer, FirstFitDecreasing, RegistroVentasDao, DeshacerPersistente | 71 | Montículo con eliminación O(log n), prioridad (ESC-05), FFD (ESC-06), ventas e inversas, deshacer tras reabrir (ESC-03), pila vacía (ESC-04) |
| 4 · Catálogo e ABB | ArbolBinarioBusqueda, ConstruccionBalanceada, CatalogoDao, BenchmarkBusquedaAbb | 45 | Tres casos de eliminación, recorridos, altura ⌈log₂(n+1)⌉ hasta 100,000, traza del DML, consultas parametrizadas, plan de consulta con índice, ABB de guías |
| 5 · Red y ruteo | GrafoLogistico, Dijkstra, ReconstructorCamino, VecinoMasCercano, RuteadorDinamico, RutaDao | 41 | Dijkstra con inserción perezosa, grafo no conexo, rejilla de 3,600 nodos, criterio exacto de rutas afectadas, persistencia de rutas, traza del DML |
| 6 · Ordenamiento y rendimiento | Comparadores, QuickSort3Vias, MergeSort, InsertionSort, EstadisticaCsv, BenchmarkSqlite | 36 | 100,000 elementos ordenados, invertidos y con 5 claves; profundidad ≤ log₂ n; estabilidad de MergeSort; CSV con curvas escaladas |
| 7 · Integración y cierre | CasosLimite, IntegracionFlujoCompleto, Arquitectura, Memoria, CargaMemoria, IntegridadReferencial, RestriccionesCheck, RecuperacionTransaccion, Respaldo | 89 | 35 CHECK con nombre, 18 casos de llaves foráneas, recuperación tras matar el proceso, respaldo y restauración, ciclo de vida completo, casos límite de la guía |
| 8 · Revisión y correcciones | RedModificable, CapacidadAlmacen, OrdenamientosEficientes, BitacoraAuditoria (+ 1 CHECK nuevo en RestriccionesCheck) | 22 | Conectar tramos y editar la matriz de adyacencia, capacidad de almacenes con rechazo y desborde, HeapSort y RadixSort en los 4 criterios, pila de auditoría |
| **Total** | 43 archivos (+ 3 de infraestructura y datos de prueba) | **437** | Incluye además las pruebas del asistente |

### Casos límite exigidos por la guía

**Tabla 32**  
*Casos límite y la prueba que los cubre*

| Caso | Prueba | Resultado esperado |
|---|---|---|
| Grafo no conexo | `CasosLimiteTests.GrafoNoConexo_…`, `DijkstraTests.GrafoNoConexo_…` | DOM-09 inalcanzable con resultado explícito y motivo |
| Pila vacía | `CasosLimiteTests.PilaVacia_…`, `DeshacerPersistenteTests.Esc04_…` | `EstructuraVaciaException`; `PuedeDeshacer = false` |
| Cola vacía | `CasosLimiteTests.ColaVacia_…` | Excepción en la estructura; el servicio devuelve null y el lote asigna 0 |
| ABB vacío y con un nodo | `CasosLimiteTests.AbbVacioYDeUnNodo_…`, `ArbolBinarioBusquedaTests.ArbolVacio_YDeUnNodo` | Altura 0 y 1; búsquedas y recorridos vacíos; eliminar el único nodo deja el árbol vacío |
| Falta de stock | `CasosLimiteTests.FaltaDeStock_…`, `RegistroVentasDaoTests.RegistrarVenta_SinStock_…` | `StockInsuficienteException`; nada se escribe ni cambia en memoria |
| Entradas inválidas | `CasosLimiteTests.EntradasInvalidas_*` | `DatosInvalidosException` antes o durante la transacción, sin cambios |
| Datos que violan reglas | `RestriccionesCheckTests`, `IntegridadReferencialTests` | SQLite rechaza y el mensaje nombra la restricción |
| Cierre abrupto | `RecuperacionTransaccionTests` | Sin datos a medias; integridad correcta; memoria coherente |

### Resultados

Ejecución de referencia: 8 de diciembre de 2026 (tras la Fase 8), Windows 11, .NET SDK 10.0.401, configuración Debug, con `dotnet test ElectroLogistica.sln`.

**Tabla 33**  
*Resultado de la suite*

| Total | Correctas | Con error | Omitidas | Duración |
|---:|---:|---:|---:|---:|
| 437 | 437 | 0 | 0 | ≈ 22 s |

**Figura 5**  
*Explorador de pruebas de Visual Studio con la suite completa*

[PEGAR RESULTADO: capturas/pruebas_explorador.png (ejecute «Ejecutar todas las pruebas» en Visual Studio y capture)]

**Defectos encontrados durante el desarrollo y su corrección** (evidencia de que las pruebas cumplen su función):

- **Asignación entre almacenes.** El escenario `--ffd` asignaba pedidos de un almacén a vehículos de otro. Se corrigió agrupando el lote por almacén de origen y se agregaron `FiltroPorAlmacen_…` y `AsignarLote_PorAlmacen…`.
- **Recálculo innecesario de rutas.** El ruteo dinámico recalculaba rutas que no dependían del tramo cambiado. El criterio se hizo exacto (camino a los destinos y Dijkstra desde el extremo del tramo) y se agregaron las pruebas `RuteadorDinamicoTests`.
- **Profundidad de QuickSort.** Se registraba profundidad al entrar a rangos vacíos. Se corrigió y la prueba `TodosIguales_UnaSolaParticion` lo cubre.
