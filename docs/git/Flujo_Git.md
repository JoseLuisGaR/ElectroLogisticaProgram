<!-- Ruta: docs/git/Flujo_Git.md · Responsable: A (Stephanny Elizabeth Torres Romo) -->

# Flujo de Git, ramas y pull requests

## 1. Modelo de ramas

| Rama | Propósito | Quién integra |
|---|---|---|
| `main` | Versión entregable. Protegida: sin push directo; solo merge desde `develop` al cerrar cada fase, con etiqueta `fase-N` | A, tras aprobación de B |
| `develop` | Integración continua de las ramas de trabajo | El autor del PR, tras la aprobación |
| `feature/f<N>-<perfil>-<tema>` | Trabajo de una persona en una fase, por ejemplo `feature/f3-B-monticulo` | Su autor |
| `fix/<tema>` | Corrección detectada en revisión o en pruebas | El autor del código original |

**Reglas de protección** (Settings → Branches en GitHub):

- `main` y `develop` exigen PR con una aprobación.
- Las conversaciones deben quedar resueltas.
- Hay que actualizar la rama con su base antes del merge.
- El merge se hace con *squash* a `develop` y *merge commit* de `develop` a `main`.

## 2. Revisión de código (regla 7 de la guía)

1. El autor abre el PR hacia `develop` con su plantilla: qué cambia, qué pruebas agrega y la salida de `dotnet test`.
2. **A revisa los PR de B y de C; B revisa los PR de A** (nadie aprueba su propio PR).
3. El revisor **solo comenta**: Clean Code, SOLID, regla 8 de memoria, uso de `using` y transacciones.
4. **El autor corrige su propio código** en la misma rama y responde cada comentario. Al final no hay reescritura de código ajeno.
5. Criterios mínimos de aprobación: compila sin advertencias (`TreatWarningsAsErrors`), `dotnet test` en verde, el encabezado `// Ruta: … · Responsable: X` coincide con el autor y no aparecen colecciones de .NET en `Electro.Core` (lo valida `ArquitecturaTests`).

## 3. Convención de mensajes

`tipo(ámbito): descripción en presente`

- **Tipos:** `feat` (funcionalidad), `test`, `docs`, `fix`, `refactor` y `chore` (configuración).
- **Cuerpo opcional:** el porqué del cambio y la referencia al requerimiento (`RF-xx`) o regla (`RI-xx`).

Ejemplo: `feat(monticulo): eliminar un elemento concreto en O(log n) con posición indexada`.

## 4. Puesta en marcha (una sola vez, A)

```powershell
git clone https://github.com/<usuario>/ElectroLogistica.git
```

```powershell
git switch -c develop
```

```powershell
git push -u origin develop
```

Cada integrante configura su identidad para que sus commits cuenten como suyos:

```powershell
git config user.name "Nombre Apellido"
```

```powershell
git config user.email "correo-del-integrante@dominio"
```

Para trabajar una tarea:

```powershell
git switch develop
```

```powershell
git pull
```

```powershell
git switch -c feature/f3-B-monticulo
```

## 5. Orden de los commits

El historial del proyecto se sube en este orden sobre la rama principal, por turnos: cada integrante hace sus commits con su propia identidad de Git y su propia cuenta de GitHub, y avisa al siguiente después del `git push`. Los capítulos del reporte que escriben varias personas (21 a 24) se suben por partes: cada autor agrega su sección y el último deja el capítulo completo.

### Fase 1 · Viabilidad, requisitos y gestión

| # | Autor | Mensaje |
|---|---|---|
| 1 | A | `chore(repo): reglas de .gitignore y .gitattributes` |
| 2 | A | `docs(contrato): contrato técnico de la Entrega 0` |
| 3 | A | `docs(viabilidad): estudio técnico, económico, operativo y legal con costo/beneficio en MXN` |
| 4 | B | `docs(requerimientos): RF y RNF con trazabilidad y catálogo de casos de uso` |
| 5 | B | `docs(casos-uso): diagrama de casos de uso` |
| 6 | C | `docs(gestion): reglas de integridad, máquina de estados y matriz de riesgos 5×5` |
| 7 | C | `docs(gantt): cronograma con dependencias entre tareas` |

### Fase 2 · Arquitectura, base de datos y TDA

| # | Autor | Mensaje |
|---|---|---|
| 8 | A | `chore(solucion): cuatro proyectos y Directory.Build.props` |
| 9 | A | `feat(contratos): interfaces abstractas, validaciones y excepciones de negocio` |
| 10 | A | `feat(logistica): TDA nodo, almacén, arista vial, vehículo y flota enlazada` |
| 11 | A | `test(logistica): pruebas del dominio logístico` |
| 12 | A | `feat(app): punto de entrada y contrato de las pestañas` |
| 13 | A | `feat(consola): menú de escenarios y contexto compartido` |
| 14 | A | `docs(arquitectura): diagramas de clases y de arquitectura` |
| 15 | B | `feat(ventas): TDA electrodoméstico, cliente, pedido, línea y paquete` |
| 16 | B | `feat(buffers): arreglo dinámico, cola circular y lista enlazada con medición de memoria` |
| 17 | B | `test(fase2): proyecto de pruebas, buffers, arreglo dinámico y dominio de ventas` |
| 18 | B | `docs(buffers): estructuras lineales y comparación de buffers` |
| 19 | C | `feat(sql): DDL de las tablas STRICT con CHECK, FK e índices` |
| 20 | C | `feat(sql): DML coherente y base entregable datos/electro.db` |
| 21 | C | `feat(datos): fábrica de conexiones, ejecutor transaccional e inicializador de la base` |
| 22 | C | `test(esquema): restricciones, vistas y rollback sobre una base temporal` |
| 23 | C | `docs(modelo): diagrama entidad-relación y modelo relacional` |

### Fase 3 · Despacho, ventas y auditoría

| # | Autor | Mensaje |
|---|---|---|
| 24 | B | `feat(pila): pila sobre arreglo que libera el hueco al desapilar` |
| 25 | B | `feat(monticulo): montículo binario con eliminación en O(log n) por posición indexada` |
| 26 | B | `feat(despacho): cola de despacho priorizada con índice directo` |
| 27 | B | `feat(deshacer): pila de deshacer y cargas útiles JSON` |
| 28 | B | `feat(servicios): deshacer, despacho y recepción` |
| 29 | B | `feat(app): pestaña Despacho` |
| 30 | B | `test(fase3): pila, montículo, cola de despacho y deshacer persistente` |
| 31 | B | `docs(despacho): montículo, cola de despacho y pila de auditoría` |
| 32 | C | `feat(dao): DAO de clientes, inventario, pedidos, envíos, flota y bitácora` |
| 33 | C | `feat(dao): registro de ventas transaccional y operaciones inversas` |
| 34 | C | `feat(sincronizacion): carga de cola, pila y flota desde SQLite` |
| 35 | C | `feat(servicios): servicio de ventas` |
| 36 | C | `feat(app): pestaña Ventas` |
| 37 | C | `test(fase3): registro de ventas y operaciones inversas` |
| 38 | A | `feat(asignacion): First-Fit Decreasing con volumen y peso` |
| 39 | A | `feat(servicios): asignación por lote agrupada por almacén y fachada SistemaElectro` |
| 40 | A | `test(fase3): First-Fit Decreasing` |
| 41 | A | `docs(asignacion): First-Fit Decreasing en el capítulo de despacho` |

### Fase 4 · Catálogo e ABB

| # | Autor | Mensaje |
|---|---|---|
| 42 | B | `feat(abb): inserción, búsqueda, eliminación, recorridos iterativos y construcción balanceada` |
| 43 | B | `feat(app): pestaña Inventario` |
| 44 | B | `test(fase4): ABB y construcción balanceada` |
| 45 | B | `docs(abb): estructura, construcción balanceada y operaciones del ABB` |
| 46 | C | `feat(catalogo): consultas parametrizadas, filtros por precio y marca y carga de los ABB` |
| 47 | C | `test(fase4): consultas de catálogo` |
| 48 | C | `docs(catalogo): índices y consultas de catálogo en SQLite` |
| 49 | A | `feat(rendimiento): estadística, CSV y benchmark ABB frente a búsqueda secuencial` |
| 50 | A | `test(fase4): benchmark de búsqueda en el ABB` |
| 51 | A | `docs(benchmark): ABB frente a búsqueda secuencial` |

### Fase 5 · Red logística y ruteo

| # | Autor | Mensaje |
|---|---|---|
| 52 | A | `feat(grafo): grafo dirigido con lista de adyacencia` |
| 53 | A | `feat(dijkstra): Dijkstra con inserción perezosa y traza exportable` |
| 54 | A | `feat(ruteo): vecino más cercano y ruteo dinámico exacto` |
| 55 | A | `feat(app): pestaña Rutas con escenario de ruteo dinámico` |
| 56 | A | `test(fase5): grafo, Dijkstra, vecino más cercano y ruteo dinámico` |
| 57 | A | `docs(ruteo): grafo, Dijkstra, vecino más cercano y ruteo dinámico` |
| 58 | B | `feat(caminos): reconstrucción recursiva del camino, inalcanzables y hoja de ruta` |
| 59 | B | `test(fase5): reconstrucción del camino` |
| 60 | B | `docs(caminos): reconstrucción recursiva del camino e inalcanzables` |
| 61 | C | `feat(dao): red vial, tramos, rutas y paradas` |
| 62 | C | `test(fase5): persistencia de rutas` |

### Fase 6 · Ordenamiento y rendimiento

| # | Autor | Mensaje |
|---|---|---|
| 63 | B | `feat(ordenamiento): comparadores por precio, peso, CP y urgencia` |
| 64 | B | `feat(ordenamiento): QuickSort con mediana de tres y partición en tres vías` |
| 65 | B | `test(fase6): comparadores y QuickSort` |
| 66 | B | `docs(ordenamiento): comparador genérico y QuickSort` |
| 67 | C | `feat(ordenamiento): MergeSort estable` |
| 68 | C | `feat(bench-sqlite): carga masiva e índices` |
| 69 | C | `test(fase6): MergeSort y benchmarks de SQLite` |
| 70 | C | `docs(ordenamiento): MergeSort y rendimiento en SQLite` |
| 71 | A | `feat(rendimiento): banco de ordenamiento, curvas teóricas e inserción de referencia` |
| 72 | A | `feat(scripts): gráficas teóricas frente a empíricas con matplotlib` |
| 73 | A | `test(fase6): estadística, CSV e inserción` |
| 74 | A | `docs(rendimiento): inserción de referencia y banco de pruebas` |

### Fase 7 · Integración y cierre

| # | Autor | Mensaje |
|---|---|---|
| 75 | B | `test(integracion): casos límite y ciclo de vida completo` |
| 76 | B | `docs(pruebas): plan de pruebas y resultados` |
| 77 | C | `feat(respaldo): API de backup e integridad` |
| 78 | C | `test(recuperacion): transacción interrumpida, CHECK, FK, respaldo y carga en memoria` |
| 79 | C | `docs(esquema): script final y diccionario de datos` |
| 80 | A | `feat(app): pestaña Estado` |
| 81 | A | `test(arquitectura): App sin SQL, Core sin colecciones nativas y liberación de memoria` |
| 82 | A | `docs(memoria): procedimiento con herramientas de diagnóstico` |

### Entrega · Documentación, asistente y diseño

| # | Autor | Mensaje |
|---|---|---|
| 83 | B | `docs(readme): instrucciones de compilación, ejecución y flujo` |
| 84 | B | `docs(reporte): referencias APA` |
| 85 | C | `docs(reporte): portada, resumen ejecutivo, conclusiones y metadata` |
| 86 | C | `docs(video): guion y lista de comprobación` |
| 87 | C | `feat(asistente): normalización de texto y clasificador de intenciones con tolerancia a errores` |
| 88 | C | `feat(asistente): extracción de entidades, contexto y base de conocimiento` |
| 89 | C | `feat(asistente): consultas de solo lectura sobre pedidos, envíos, rutas, inventario y costos` |
| 90 | C | `feat(app): panel lateral del asistente con burbujas y respuestas rápidas` |
| 91 | C | `test(asistente): intenciones, entidades, contexto, respaldo, datos y solo lectura` |
| 92 | C | `docs(asistente): guía del asistente con capturas` |
| 93 | A | `feat(diseno): tema visual, componentes y diálogos accesibles` |
| 94 | A | `feat(app): ventana principal con navegación, avisos, atajos y acceso al asistente` |
| 95 | A | `docs(diseno): guía de diseño de la interfaz con capturas antes y después` |
| 96 | A | `docs(reporte): cumplimiento de rúbricas y flujo de Git` |

## 6. Equilibrio del historial

Cada archivo tiene un único dueño, declarado en su encabezado (`// Ruta: … · Responsable: X`), y su autor es quien hace los commits de ese archivo. El asistente conversacional (`src/Electro.Core/Asistente/`, su panel, sus pruebas y su guía) es tarea de C. Medido sobre el repositorio entregado (líneas de cada archivo de código, SQL, pruebas y documentos, sin imágenes, sin la base de datos y sin el contrato de la Entrega 0):

| Perfil | Commits | Líneas | Proporción |
|---|---:|---:|---:|
| A · Stephanny Elizabeth Torres Romo | 34 | ≈ 8,800 | ≈ 34 % |
| B · Bárbara Sofía Pérez Romo | 29 | ≈ 7,200 | ≈ 27 % |
| C · José Luis García Robinson | 33 | ≈ 10,300 | ≈ 39 % |

Para verificarlo en el repositorio:

```powershell
git shortlog -sne --all
```

## 7. Plantilla de pull request (`.github/pull_request_template.md`, opcional)

```markdown
## Qué cambia
- …
## Requerimientos / reglas
- RF-xx, RI-xx
## Pruebas
- [ ] dotnet build sin advertencias
- [ ] dotnet test en verde (pegar resumen)
- [ ] Pruebas nuevas: …
## Revisión
- Revisor asignado: A (para B y C) / B (para A)
```
