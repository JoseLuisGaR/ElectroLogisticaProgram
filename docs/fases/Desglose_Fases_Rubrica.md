<!-- Ruta: docs/fases/Desglose_Fases_Rubrica.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 8 -->

# Desglose de fases por rúbrica

Cada fase indica qué criterio de las dos rúbricas cubre, qué se entrega, quién lo hace, dónde está en el repositorio y qué prueba lo verifica. Las fases 1 a 7 siguen el Gantt (`docs/diagramas/gantt.md`); la Fase 8 es la **revisión y corrección** posterior, hecha contra la lista de verificación del proyecto.

Rúbricas: **ED** = Estructura de Datos (100 puntos) · **IS** = Ingeniería de Software (100 puntos).

## Resumen

| Fase | Nombre | Criterios de rúbrica | Entregable principal | Pruebas |
|---|---|---|---|---|
| 1 | Viabilidad, requisitos y gestión | IS-1 Viabilidad y gestión (20), IS-2 Riesgos (15), IS-3 Requerimientos (parte) | Estudio de viabilidad, costo/beneficio, RF/RNF, casos de uso, matriz de riesgos, Gantt | — (documental) |
| 2 | Arquitectura, BD y TDA | IS-3 SQLite y UML (25), ED-1 Estructuras lineales (parte), ED-4 Calidad y POO (parte) | Solución de 4 proyectos, DDL/DML, `electro.db`, TDA, buffers | `tests/Electro.Tests/Fase2` |
| 3 | Despacho, ventas y auditoría | ED-1 Pila y cola de prioridad, ED-2 Extras (FFD), ED-4 Transacciones | Montículo, cola de despacho, pila de deshacer persistente, FFD, DAO transaccional | `Fase3` |
| 4 | Catálogo e indexación con ABB | ED-1 ABB, ED-2 Búsqueda O(log n), ED-3 Benchmark ABB | ABB balanceado de SKU y guías, índices SQLite, benchmark ABB vs. secuencial | `Fase4` |
| 5 | Red logística y ruteo | ED-1 Grafo, ED-2 Dijkstra y reconstrucción, extras de ruteo | Grafo con lista de adyacencia, Dijkstra con traza, vecino más cercano, ruteo dinámico | `Fase5` |
| 6 | Ordenamiento y rendimiento | ED-2 QuickSort/MergeSort, ED-3 Eficiencia y banco de pruebas (20) | QuickSort 3 vías, MergeSort, banco de benchmarks, CSV y gráficas | `Fase6` |
| 7 | Integración y cierre | ED-1 Memoria, ED-4 Calidad (15), IS-4 Pruebas (20), IS-5 Repositorio y reporte (20) | Pruebas de integración, arquitectura, memoria, recuperación, respaldo, README, reporte | `Fase7` |
| **8** | **Revisión y correcciones** | ED-1, ED-2, ED-3, ED-4, IS-3, IS-4 (ver detalle) | Red modificable (tramos + matriz), capacidad de almacenes, pila de auditoría, HeapSort y RadixSort, gráfica log-log, formato numérico | `Fase8` |
| — | Entrega | ED-5 Video (10), IS-5 Reporte | README, reporte APA en PDF, video | — |

## Fase 1 · Viabilidad, requisitos y gestión

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| A | Viabilidad técnica, económica, operativa y legal; costo/beneficio (ROI, VPN, B/C) | `docs/reporte/10_viabilidad_costo_beneficio.md` | IS-1 |
| B | RF-01…RF-26, RNF-01…RNF-15, casos de uso | `docs/reporte/11_requerimientos_casos_uso.md`, `docs/diagramas/casos_uso.md` | IS-3 |
| C | Reglas de integridad, matriz de riesgos P × I, Gantt con dependencias | `docs/reporte/12_integridad_riesgos_gantt.md`, `docs/diagramas/gantt.md` | IS-1, IS-2 |

Hito H1: plan aprobado.

## Fase 2 · Arquitectura, base de datos y TDA

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| A | UML de clases y arquitectura; contratos (`IPila`, `IColaPrioridad`, `IArbolBusqueda`, `IOrdenador`); TDA logísticos | `docs/diagramas/*.md`, `src/Electro.Core/Contratos`, `Dominio/Logistica` | IS-3, ED-4 |
| B | TDA de ventas; `ArregloDinamico`, `ColaCircular`, `ListaEnlazadaCola` (buffer de recepción) | `Dominio/Ventas`, `Estructuras/Lineales` | ED-1 |
| C | Modelo E-R normalizado (3FN), DDL con CHECK y FK, DML, `electro.db` | `sql/`, `datos/electro.db`, `docs/reporte/14_modelo_relacional.md` | IS-3 |

Hito H2: solución compilable y esquema funcional.

## Fase 3 · Despacho, ventas y auditoría

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| B | Montículo binario con posición indexada; cola de despacho por prioridad | `Estructuras/Monticulo/MonticuloBinario.cs`, `Despacho/ColaDespacho.cs` | ED-1 |
| B | Pila de deshacer persistente (`bitacora_operaciones`) | `Despacho/PilaDeshacer.cs` | ED-1 |
| C | DAO transaccional de ventas, cancelaciones, devoluciones y reversiones | `Datos/Dao/RegistroVentasDao.cs`, `Datos/EjecutorTransaccional.cs` | ED-4 |
| A | First-Fit Decreasing con restricción doble (volumen y peso) | `Asignacion/FirstFitDecreasing.cs` | ED-2 (extras) |

Hito H3: ventas y despacho integrados.

## Fase 4 · Catálogo e indexación con ABB

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| B | ABB genérico (iterativo) para SKU y número de guía; construcción balanceada | `Estructuras/Arboles/ArbolBinarioBusqueda.cs` | ED-1, ED-2 |
| C | Índices SQLite, filtros parametrizados, carga ordenada al ABB | `Datos/Dao/CatalogoDao.cs`, `Datos/Rendimiento/BenchmarkIndices.cs` | IS-3, ED-3 |
| A | Benchmark ABB vs. búsqueda secuencial | `Rendimiento/BenchmarkBusquedaAbb.cs` | ED-3 |

Hito H4: catálogo indexado.

## Fase 5 · Red logística y ruteo

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| A | Grafo ponderado con lista de adyacencia; Dijkstra con montículo y traza | `Grafos/GrafoLogistico.cs`, `Grafos/Dijkstra.cs` | ED-1, ED-2 |
| B | Reconstrucción recursiva del camino y hoja de ruta | `Caminos/ReconstructorCamino.cs`, `Caminos/GeneradorHojaDeRuta.cs` | ED-2 |
| C | Tablas `rutas` y `ruta_paradas`, DAO de ruteo | `Datos/Dao/RutaDao.cs` | IS-3 |
| A | Vecino más cercano y ruteo dinámico (recalcular solo las rutas afectadas) | `Grafos/VecinoMasCercano.cs`, `Grafos/RuteadorDinamico.cs` | ED-2 (extras) |

Hito H5: ruteo dinámico operativo.

## Fase 6 · Ordenamiento y rendimiento

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| B | QuickSort 3 vías con mediana de tres; comparadores por criterio | `Ordenamiento/QuickSort3Vias.cs`, `Ordenamiento/ComparadoresPedido.cs` | ED-2 |
| C | MergeSort estable; benchmark de carga masiva e índices | `Ordenamiento/MergeSort.cs`, `Datos/Rendimiento/*` | ED-2, ED-3 |
| A | Banco de benchmarks (calentamiento, 5 corridas, semilla fija), CSV con curvas teóricas, gráficas | `Rendimiento/BancoBenchmarks.cs`, `Rendimiento/ExportadorCsv.cs`, `scripts/graficas.py` | ED-3 |

Hito H6: reporte de rendimiento.

## Fase 7 · Integración y cierre

| Integrante | Tarea | Archivos | Criterio |
|---|---|---|---|
| B | Casos límite e integración del flujo completo | `tests/Electro.Tests/Fase7/CasosLimiteTests.cs`, `IntegracionFlujoCompletoTests.cs` | IS-4 |
| C | Integridad referencial, CHECK, recuperación ante transacción interrumpida, respaldo | `RestriccionesCheckTests.cs`, `RecuperacionTransaccionTests.cs`, `Datos/Respaldo` | IS-3, IS-4 |
| A | Revisión SOLID, memoria (sin referencias retenidas) y reglas de arquitectura | `ArquitecturaTests.cs`, `MemoriaTests.cs`, `docs/reporte/25_memoria_recursos.md` | ED-1, ED-4 |

Hito H7: repositorio listo.

## Fase 8 · Revisión y correcciones

La revisión comparó el proyecto contra la lista de verificación (conectar tramos, matriz de adyacencia, tamaños de lote, ordenamientos eficientes con gráfica logarítmica, formato numérico, restricciones de peso, grafos, capacidad de almacén y camiones, auditoría con pila). Se dividió en dos subfases.

### 8.1 Revisión (hallazgos)

| # | Hallazgo | Severidad | Criterio afectado |
|---|---|---|---|
| R-1 | La red no permitía agregar tramos: solo abrir, cerrar o cambiar costo | Alta | ED-2 (ruteo), IS-3 (RF de rutas) |
| R-2 | No había matriz de adyacencia ni forma de editar la red en bloque | Alta | ED-1 (grafo) |
| R-3 | Los almacenes no tenían capacidad: el inventario podía crecer sin límite | Alta | ED-4, IS-3 (integridad) |
| R-4 | La auditoría dependía de la pila de deshacer, que pierde el rastro al hacer *pop* y no registra rechazos | Media | ED-1 (pila) |
| R-5 | Solo dos ordenamientos O(n log n); faltaban uno O(1) en espacio y uno lineal | Media | ED-2, ED-3 |
| R-6 | La comparativa de ordenamientos solo se graficaba en escala lineal y fuera de la app | Media | ED-3 |
| R-7 | Columnas numéricas con decimales variables; «Km» y «Costo» mal alineadas en algunos casos; dinero como texto | Baja | ED-4 (calidad), IS (usabilidad) |
| R-8 | La política «qué pasa si no cabe» (almacén y camiones) no se explicaba en pantalla | Baja | IS-3 |

### 8.2 Correcciones (fixes)

| Hallazgo | Corrección | Responsable | Archivos | Prueba |
|---|---|---|---|---|
| R-1 | `ServicioRutas.ConectarTramo`, `RedDao.InsertarTramo`, `TipoCambioTramo.Conexion`, botón «Conectar tramo» | A | `Servicios/ServicioRutas.cs`, `Datos/Dao/RedDao.cs`, `Grafos/RuteadorDinamico.cs`, `Pestanas/PestanaRutas.cs` | `RedModificableTests` |
| R-2 | `MatrizAdyacencia`, `GrafoLogistico.BuscarTramoEntre`, `ServicioRutas.ModificarCeldaMatriz`, editor de la matriz | A | `Grafos/MatrizAdyacencia.cs`, `Pestanas/PestanaRutas.cs` | `RedModificableTests` |
| R-3 | Columna `capacidad_m3` + `ck_almacenes_capacidad`, migración idempotente, `ServicioAlmacen`, pestaña «Capacidades» | C | `sql/*.sql`, `Datos/InicializadorBaseDatos.cs`, `Servicios/ServicioAlmacen.cs`, `Pestanas/PestanaAlmacenes.cs` | `CapacidadAlmacenTests`, `RestriccionesCheckTests` |
| R-4 | `BitacoraAuditoria` (pila de solo apilar) conectada a todos los servicios, pestaña «Auditoría» | B | `Auditoria/*.cs`, `Servicios/*.cs`, `Pestanas/PestanaAuditoria.cs` | `BitacoraAuditoriaTests` |
| R-5 | `HeapSort` y `RadixSortLsd` con fichas de complejidad | B y C | `Ordenamiento/HeapSort.cs`, `Ordenamiento/RadixSortLsd.cs`, `Ordenamiento/ComplejidadOrdenamiento.cs` | `OrdenamientosEficientesTests`, `EstadisticaCsvTests` |
| R-6 | Pestaña «Ordenamiento» con gráfica log-log; `ordenamiento_comparacion_log.png` en el script | A | `Pestanas/PestanaOrdenamiento.cs`, `Diseno/GraficaLogaritmica.cs`, `scripts/graficas.py` | Manual (ver guion del video) |
| R-7 | `Tema.FormatoNumerico`: dinero `C2`, enteros `N0`, peso `N1`, volumen/ms `N3`, resto `N2`; todo número a la derecha | A | `Diseno/Tema.cs`, `PestanaVentas.cs`, `PestanaInventario.cs` | Manual |
| R-8 | Texto de política en «Capacidades»; escenario de consola `--red-capacidades` | C | `Pestanas/PestanaAlmacenes.cs`, `Electro.Consola/Escenarios/EscenarioRedYCapacidades.cs` | Ejecución del escenario |

Resultado: compila sin advertencias (`TreatWarningsAsErrors`) y `dotnet test` pasa **437 de 437** (415 previas + 22 nuevas). Las reglas de arquitectura siguen en verde: sin colecciones de .NET ni LINQ en `Electro.Core`, sin SQL en la app.

### 8.3 Verificación pendiente (integrantes)

- Abrir la app y revisar visualmente las pestañas Rutas (matriz), Capacidades, Ordenamiento y Auditoría.
- Correr `--bench-orden` en Release y `python scripts/graficas.py`, y pegar las figuras en el reporte (marcas `[PEGAR RESULTADO]`).
- Agregar al video una demostración de 1 minuto: conectar un tramo desde la matriz y ver la ruta recalculada; rechazo por capacidad; pila de auditoría.

## Relación con la rúbrica (puntos)

| Criterio | Puntos | Fases que lo cubren |
|---|---:|---|
| ED-1 Estructuras lineales y no lineales | 30 | 2, 3, 4, 5, 7, 8 |
| ED-2 Ruteo, búsqueda y ordenamiento | 25 | 3, 4, 5, 6, 8 |
| ED-3 Eficiencia y banco de pruebas | 20 | 4, 6, 8 |
| ED-4 Calidad de código, SQLite y POO | 15 | 2, 3, 7, 8 |
| ED-5 Explicación en video | 10 | Entrega |
| IS-1 Viabilidad y gestión | 20 | 1 |
| IS-2 Riesgos | 15 | 1 |
| IS-3 SQLite, requerimientos y UML | 25 | 1, 2, 5, 7, 8 |
| IS-4 Pruebas | 20 | 2–8 |
| IS-5 Repositorio y reporte | 20 | 7, 8, Entrega |
