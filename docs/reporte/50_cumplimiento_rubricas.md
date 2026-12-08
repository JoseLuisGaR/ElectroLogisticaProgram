<!-- Ruta: docs/reporte/50_cumplimiento_rubricas.md · Responsable: A (Stephanny Elizabeth Torres Romo) -->

# Anexo: cumplimiento de las rúbricas (nivel Excelente)

Relación entre cada criterio del nivel Excelente de la guía (sección 6) y los archivos, secciones del reporte y pruebas que lo cubren.

## Rúbrica 1: Estructura de Datos (100 puntos)

| Criterio (puntos) | Exigencia del nivel Excelente | Evidencia |
|---|---|---|
| **1. Estructuras lineales y no lineales (30)** | Pila, cola de prioridad (montículo), ABB y grafo ponderado desde cero, sin colecciones nativas | `Estructuras/Lineales/PilaArreglo.cs`, `Estructuras/Monticulo/MonticuloBinario.cs`, `Estructuras/Arboles/ArbolBinarioBusqueda.cs`, `Grafos/GrafoLogistico.cs`; además `ColaCircular`, `ListaEnlazadaCola`, `ArregloDinamico`. Secciones «Estructuras lineales y buffer», «Despacho priorizado…», «Catálogo e indexación…», «Red logística y ruteo» |
| | Sin colecciones nativas | `ArquitecturaTests.Core_NoUsaColeccionesNativasNiLinqEnElCodigoFuente` y `Core_NingunCampoEsUnaColeccionDelFramework`; `ImplicitUsings` desactivado (`Directory.Build.props`) |
| | Sin referencias retenidas | Casillas en `null` y enlaces rotos al retirar; `MemoriaTests`, pruebas con `WeakReference` de cada estructura; sección «Memoria dinámica, recursos y calidad del código»; `docs/memoria/Procedimiento_Diagnostico_VS.md` |
| | Recursos SQLite liberados con `using` | Todo `Datos/**/*.cs` usa `using`; `FabricaConexiones` sin pool; `MemoriaTests.SistemaCompleto_NoDejaConexionesAbiertas` |
| | Sin desbordamientos | ABB, montículo y Dijkstra iterativos; QuickSort con recursión en la partición menor; tabla de profundidades máximas (sección «Memoria dinámica…»); pruebas con 100,000 elementos ordenados y árbol degenerado de 20,000 |
| **2. Ruteo, búsqueda y ordenamiento (25)** | Dijkstra correcto con reconstrucción del camino | `Grafos/Dijkstra.cs` (montículo de B, inserción perezosa), `Caminos/ReconstructorCamino.cs` (recursivo, inalcanzables explícitos); traza del DML en la sección «Red logística y ruteo»; `DijkstraTests`, `ReconstructorCaminoTests`, `RutaDaoTests.TrazaDijkstraSobreElDml…` |
| | Búsqueda en ABB O(log n) por la construcción balanceada | `ConstruirBalanceado` (central recursivo desde `ORDER BY sku`); traza de construcción de los 24 SKU; `ConstruccionBalanceadaTests` (altura = ⌈log₂(n+1)⌉ hasta 100,000) |
| | QuickSort y MergeSort O(n log n) funcionales | `Ordenamiento/QuickSort3Vias.cs` (mediana de tres, 3 vías), `Ordenamiento/MergeSort.cs` (estable); `QuickSort3ViasTests`, `MergeSortTests` |
| | Extras del enunciado | Vecino más cercano, ruteo dinámico exacto (`RuteadorDinamico`), First-Fit Decreasing (`Asignacion/FirstFitDecreasing.cs`) |
| **3. Eficiencia y banco de pruebas (20)** | Benchmark con 10,000 a 100,000 registros | `Rendimiento/BancoBenchmarks.cs`, `BenchmarkBusquedaAbb.cs`, `Datos/Rendimiento/BenchmarkCargaMasiva.cs`, `BenchmarkIndices.cs`; comandos `--bench-orden`, `--bench-abb` y `--bench-sqlite` (Release, calentamiento, 5 corridas, semilla fija, promedio y desviación) |
| | Complejidad teórica en tiempo y espacio | Tablas de complejidad en cada sección del bloque de Estructura de Datos (arreglo dinámico, buffers, montículo, pila, FFD, ABB, grafo, Dijkstra, ordenamientos) |
| | Gráficas teóricas contra empíricas | `ExportadorCsv` (curvas n log n, n², n y log n escaladas al primer punto) y `scripts/graficas.py`; figuras de la sección «Ordenamiento masivo y rendimiento» y del benchmark del ABB |
| **4. Calidad de código, SQLite y POO (15)** | Código modular y encapsulado | Cuatro proyectos; namespaces por perfil; contrato técnico (`docs/00-Contrato.md`); SOLID (Tabla 25) |
| | Sincronizado con SQLite según la sección 3 | `EjecutorTransaccional` (BEGIN → SQL → COMMIT → memoria); `EstadoMemoria.Aplicar*` después del COMMIT; `CargadorMemoria` reconstruye todo al iniciar; `CargaMemoriaTests`, `DeshacerPersistenteTests`, `RecuperacionTransaccionTests` |
| | La app de ventana y la consola comparten la misma biblioteca | `SistemaElectro` como fachada única; `ArquitecturaTests.App_NoReferenciaSqliteYAmbasInterfacesCompartenCore`; `--ruteo-dinamico` es el mismo escenario de la pestaña Rutas |
| | Manejo de excepciones y transacciones | Jerarquía `ElectroException` (`Comun/Excepciones.cs`); ROLLBACK automático; `Ejecutor_SiFallaUnaSentencia_RevierteTodaLaTransaccion`, `RevertirCancelacion_SinStockSuficiente_RevierteTodo` |
| **Fase 8 · Revisión y correcciones** | Lista de verificación del proyecto | Red modificable (`ConectarTramo`, `MatrizAdyacencia`), capacidad de almacenes (`ServicioAlmacen`, `ck_almacenes_capacidad`), pila de auditoría (`BitacoraAuditoria`), HeapSort y RadixSort con gráfica log-log, formato numérico fijo; sección «Red modificable, capacidades, auditoría y ordenamientos eficientes», `docs/fases/Desglose_Fases_Rubrica.md` y `docs/fases/Uso_Estructuras.md`; `tests/Electro.Tests/Fase8` |
| **5. Explicación en video (10)** | Dominio de las estructuras, la memoria dinámica y el flujo con SQLite; video fluido con cámara visible | `docs/video/Guion_Video.md` (tiempos, reparto entre los tres integrantes, qué mostrar en pantalla, requisitos de 1080p y cámara en la esquina inferior derecha, lista de comprobación) |

## Rúbrica 2: Ingeniería de Software (100 puntos)

| Criterio (puntos) | Exigencia del nivel Excelente | Evidencia |
|---|---|---|
| **1. Viabilidad y gestión (20)** | Viabilidad técnica, económica, operativa y legal | Sección «Estudio de viabilidad» (cuatro dictámenes) |
| | Costo/beneficio fundamentado | Supuestos con fuente y forma de verificarlos, horas por fase y perfil, inversión, beneficios, recuperación, ROI, VPN, relación B/C y sensibilidad (Tablas 3 a 8) |
| | Gantt realista con dependencias | Sección «Cronograma» y `docs/diagramas/gantt.md`: 7 fases del 25/10 al 25/11/2026, dependencias `after`, hitos, ruta crítica y carga por integrante |
| **2. Riesgos (15)** | Matriz cuantitativa con riesgos tecnológicos y operativos (stock, envíos) y mitigación | Sección «Matriz de riesgos»: 16 riesgos P × I (1–5), inherente y residual, mitigación, contingencia, dueño y mapa de calor (incluye R-08 stock, R-09 y R-10 envíos) |
| **3. SQLite, requerimientos y UML (25)** | Esquema normalizado con llaves y restricciones | `sql/DDL.sql`, `sql/ESQUEMA_FINAL.sql`; sección «Modelo relacional» (1FN a 3FN); `docs/esquema/Esquema_SQLite.md`; `RestriccionesCheckTests` (35 CHECK), `IntegridadReferencialTests` |
| | Requerimientos consistentes con el código | RF-01 a RF-26 y RNF-01 a RNF-15 con la clase que implementa y la prueba que verifica cada uno |
| | UML consistente con el código | Casos de uso (`docs/diagramas/casos_uso.md`), clases (`docs/diagramas/clases.md`, versión final con los nombres reales), arquitectura y E-R |
| **4. Pruebas (20)** | Pruebas unitarias por fase, de integración y de datos, con casos límite y resultados documentados | `tests/Electro.Tests/Fase2` … `Fase8` (437 casos); sección «Plan de pruebas y resultados» (inventario por fase, casos límite de la guía, resultado 437/437, defectos encontrados) |
| **5. Repositorio y reporte (20)** | Commits equilibrados de A, B y C | Un dueño por archivo (encabezado `Responsable`); `docs/git/Flujo_Git.md` (ramas, revisión cruzada, 67 commits sugeridos y equilibrio ≈ 34 / 32 / 34 %) |
| | Reporte profesional en formato APA | Portada, resumen, bloques de Ingeniería de Software y de Estructura de Datos, conclusiones de equipo e individuales, referencias APA 7 y este anexo; PDF con Pandoc (`00_portada.md`) |

## Entregables obligatorios (sección 5 de la guía)

| Entregable | Estado |
|---|---|
| Solución completa y compilable con Core, App, Consola y Tests | `ElectroLogistica.sln`; compila sin advertencias |
| Scripts DDL y DML y archivo de base de datos | `sql/` y `datos/electro.db` (versionado; `.gitignore` solo excluye bases temporales) |
| README con requerimientos, arquitectura, esquema, `dotnet build`, `dotnet test`, ejecución de la app y la consola | `README.md` |
| Historial de commits equilibrado con ramas y PR | Plan en `docs/git/Flujo_Git.md`; **lo ejecutan los integrantes** |
| Documento técnico en PDF | `docs/reporte/*` + Pandoc; **sustituir las marcas `[PEGAR RESULTADO]` con las mediciones propias** |
| Video en YouTube | Guion en `docs/video/Guion_Video.md`; **lo graban y publican los integrantes** |
