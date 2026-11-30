<!-- Ruta: docs/reporte/22_abb_catalogo.md · Responsables: B (Bárbara Sofía Pérez Romo) — ABB; C (José Luis García Robinson) — índices y consultas; A (Stephanny Elizabeth Torres Romo) — benchmark · Fase 4 -->

## Catálogo e indexación con Árbol Binario de Búsqueda

### Estructura

Un Árbol Binario de Búsqueda (ABB) guarda en cada nodo una clave, un valor y dos enlaces. Todas las claves del subárbol izquierdo son menores que la del nodo y todas las del derecho, mayores (Cormen et al., 2022). `ArbolBinarioBusqueda<TClave, TValor>` es genérico y recibe un `IComparador<TClave>`. El sistema mantiene dos instancias en memoria:

- **Índice de SKU** (`EstadoMemoria.IndiceSku`): productos activos. Las claves se normalizan a mayúsculas y se comparan de forma ordinal.
- **Índice de guías** (`EstadoMemoria.IndiceGuias`): envíos no cancelados por número de guía. Una venta inserta su guía; cancelar o deshacer una venta la elimina; deshacer una cancelación la vuelve a insertar.

### Construcción balanceada desde SQLite

`ORDER BY sku` devuelve las claves en el orden del índice `ux_electrodomesticos_sku`, con la intercalación BINARY, que coincide con el comparador ordinal del ABB. Insertar esa lista ordenada una por una produciría un árbol degenerado: cada clave quedaría como hijo derecho de la anterior y la altura sería n.

`ConstruirBalanceado` elige como raíz el elemento central del arreglo y construye recursivamente el subárbol izquierdo con la mitad inferior y el derecho con la superior. Cada nivel divide el rango a la mitad, así que la altura resultante es la mínima posible para n nodos, ⌈log₂(n + 1)⌉, y la construcción cuesta O(n). Es la **única** operación recursiva del ABB. Su profundidad máxima es esa misma altura: 17 llamadas anidadas para 100,000 claves, registradas en `ProfundidadMaximaUltimaConstruccion`.

**Traza de construcción con los datos del DML.** Los 24 SKU activos ordenados ocupan las posiciones 0–23. La tabla es la salida del algoritmo; se reproduce con `Electro.Consola --catalogo` (que exporta `resultados/traza_abb.csv`) y la verifica la prueba `ConstruccionBalanceadaTests.TrazaConLosSkuDelDml`.

**Tabla 43**  
*Traza de la construcción balanceada del índice de SKU (medio = inicio + ⌊(fin − inicio)/2⌋)*

| Paso | Profundidad | Rango | Medio | SKU | Lado | Padre |
|---:|---:|---|---:|---|---|---|
| 1 | 1 | [0, 23] | 11 | LAV-HOG-002 | raíz | — |
| 2 | 2 | [0, 10] | 5 | COC-CUL-003 | izquierdo | LAV-HOG-002 |
| 3 | 3 | [0, 4] | 2 | CLI-NOR-003 | izquierdo | COC-CUL-003 |
| 4 | 4 | [0, 1] | 0 | CLI-BRI-001 | izquierdo | CLI-NOR-003 |
| 5 | 5 | [1, 1] | 1 | CLI-BRI-002 | derecho | CLI-BRI-001 |
| 6 | 4 | [3, 4] | 3 | CLI-TEC-004 | derecho | CLI-NOR-003 |
| 7 | 5 | [4, 4] | 4 | COC-CUL-001 | derecho | CLI-TEC-004 |
| 8 | 3 | [6, 10] | 8 | LAV-BRI-001 | derecho | COC-CUL-003 |
| 9 | 4 | [6, 7] | 6 | COC-HOG-002 | izquierdo | LAV-BRI-001 |
| 10 | 5 | [7, 7] | 7 | COC-TEC-004 | derecho | COC-HOG-002 |
| 11 | 4 | [9, 10] | 9 | LAV-BRI-003 | derecho | LAV-BRI-001 |
| 12 | 5 | [10, 10] | 10 | LAV-FRE-004 | derecho | LAV-BRI-003 |
| 13 | 2 | [12, 23] | 17 | PEQ-CUL-001 | derecho | LAV-HOG-002 |
| 14 | 3 | [12, 16] | 14 | PAN-TEC-001 | izquierdo | PEQ-CUL-001 |
| 15 | 4 | [12, 13] | 12 | PAN-FRE-004 | izquierdo | PAN-TEC-001 |
| 16 | 5 | [13, 13] | 13 | PAN-HOG-003 | derecho | PAN-FRE-004 |
| 17 | 4 | [15, 16] | 15 | PAN-TEC-002 | derecho | PAN-TEC-001 |
| 18 | 5 | [16, 16] | 16 | PEQ-BRI-004 | derecho | PAN-TEC-002 |
| 19 | 3 | [18, 23] | 20 | REF-FRE-002 | derecho | PEQ-CUL-001 |
| 20 | 4 | [18, 19] | 18 | PEQ-CUL-002 | izquierdo | REF-FRE-002 |
| 21 | 5 | [19, 19] | 19 | PEQ-TEC-003 | derecho | PEQ-CUL-002 |
| 22 | 4 | [21, 23] | 22 | REF-NOR-001 | derecho | REF-FRE-002 |
| 23 | 5 | [21, 21] | 21 | REF-HOG-003 | izquierdo | REF-NOR-001 |
| 24 | 5 | [23, 23] | 23 | REF-NOR-004 | derecho | REF-NOR-001 |

El árbol resultante tiene altura 5 = ⌈log₂ 25⌉. Insertando la misma lista en orden se habría obtenido altura 24. Buscar cualquier SKU cuesta como máximo 5 comparaciones, contra 24 en el peor caso de una búsqueda secuencial.

**Figura 6**  
*Primeros tres niveles del índice de SKU*

```mermaid
flowchart TB
    R["LAV-HOG-002"] --> A["COC-CUL-003"]
    R --> B["PEQ-CUL-001"]
    A --> A1["CLI-NOR-003"]
    A --> A2["LAV-BRI-001"]
    B --> B1["PAN-TEC-001"]
    B --> B2["REF-FRE-002"]
```

### Operaciones

**Eliminación.** Se distinguen tres casos:

- **Hoja:** se desliga del padre.
- **Un hijo:** el hijo ocupa su lugar.
- **Dos hijos:** el nodo toma la clave y el valor de su **sucesor inorden** (el mínimo del subárbol derecho) y se elimina ese sucesor, que tiene a lo más un hijo derecho.

En los tres casos el nodo retirado queda sin enlaces y sin valor, para que el recolector de basura lo libere (regla 8; la prueba `EliminarNodo_NoRetieneElValor` lo comprueba con `WeakReference`). Dar de baja la raíz LAV-HOG-002 del catálogo es un caso de dos hijos: su sucesor es PAN-FRE-004, el elemento más a la izquierda del subárbol derecho.

**Operaciones iterativas.** Insertar, buscar, eliminar, medir la altura (por niveles, con una `ListaEnlazadaCola`) y los tres recorridos (con `PilaArreglo`) no usan recursión. Así, si inserciones posteriores degeneraran el árbol, no habría desbordamiento de pila. La prueba `InsercionesOrdenadas_ArbolDegenerado_SinDesbordarLaPila` inserta 20,000 claves ascendentes (altura 20,000) y recorre el árbol completo.

**Tabla 44**  
*Complejidad del ABB*

| Operación | Tiempo (tras la carga balanceada) | Peor caso | Espacio adicional |
|---|---|---|---|
| `ConstruirBalanceado` | O(n) | O(n) | O(log n) de pila de llamadas |
| `Buscar`, `Insertar`, `Eliminar` | O(log n) | O(n) (árbol degenerado) | O(1) |
| `Altura` | O(n) | O(n) | O(ancho del nivel) |
| `Inorden`, `Preorden`, `Postorden` | O(n) | O(n) | O(h) (O(n) en postorden con dos pilas) |
| Espacio total | O(n) | O(n) | — |

Las inserciones y eliminaciones posteriores a la carga son las de un ABB estándar y pueden alejar el árbol del balance. Como mejora opcional, la guía menciona AVL; aquí no se implementó, porque el índice se reconstruye balanceado cada vez que la aplicación inicia o recarga.

### Índices y consultas de catálogo en SQLite

**Búsquedas exactas y búsquedas por rango.** Las búsquedas exactas (SKU, guía) usan el ABB. Los filtros por rango de precio, marca, categoría o texto del nombre usan SQLite con consultas **parametrizadas**: `CatalogoDao.Filtrar` concatena solo fragmentos fijos del código y pasa cada valor como parámetro, y escapa los comodines `%` y `_` del texto del usuario. Agregar únicamente las condiciones presentes permite que el planificador use `ix_electrodomesticos_marca` o `ix_electrodomesticos_categoria`. La prueba `PlanDeConsulta_UsaElIndice` lo comprueba con `EXPLAIN QUERY PLAN` para SKU, marca, categoría, cliente y número de guía. `Filtrar_TextoMaliciosoNoAlteraLaConsulta` demuestra que una entrada como `x' OR '1'='1` no altera la consulta.

### Por qué un ABB en memoria si SQLite ya indexa con árboles B

SQLite implementa sus índices como árboles B+ paginados en disco (SQLite Consortium, s. f.). El ABB en memoria se justifica por cuatro razones:

1. **Búsqueda sin acceso a disco ni a la capa SQL.** Una búsqueda en el ABB recorre a lo más ⌈log₂(n+1)⌉ nodos ya presentes en memoria. Una consulta a SQLite debe preparar la sentencia, enlazar parámetros, recorrer páginas del árbol B (posiblemente leerlas del disco o de la caché) y materializar la fila como objeto.
2. **Mismos objetos que usa la lógica.** El ABB devuelve el `Electrodomestico` o el `Paquete` que el resto del sistema comparte. Por ejemplo, un cambio de precio se refleja en el objeto en cuanto se confirma en SQLite.
3. **Separación de responsabilidades.** SQLite sigue siendo la fuente de verdad y resuelve las consultas que un ABB por clave no puede resolver eficientemente (rangos de precio, filtros por marca); el ABB atiende las búsquedas exactas de alta frecuencia en el mostrador.
4. **Propósito académico.** La guía pide implementar y medir la estructura; el benchmark compara empíricamente su costo logarítmico contra el lineal.

### Benchmark: ABB frente a búsqueda secuencial

`BenchmarkBusquedaAbb` mide, para n = 10,000, 50,000 y 100,000 claves, el tiempo de 10,000 búsquedas por corrida (mitad claves existentes y mitad inexistentes, el peor caso de la búsqueda secuencial) en tres variantes:

- ABB con construcción balanceada.
- ABB construido insertando las claves en orden aleatorio.
- Búsqueda secuencial en un arreglo desordenado.

Se ejecuta en Release con 1 corrida de calentamiento y 5 medidas con `Stopwatch`, semilla 2026 (`Electro.Consola --bench-abb`), y exporta `resultados/bench_abb.csv`.

**Tabla 45**  
*Tiempo de 10,000 búsquedas y altura del árbol*

[PEGAR RESULTADO: bench_abb.csv]

**Figura 7**  
*Tiempo de búsqueda: ABB balanceado, ABB aleatorio y secuencial, con curvas teóricas log n y n*

[PEGAR RESULTADO: graficas/abb_vs_secuencial.png]

**Figura 8**  
*Altura del ABB frente a ⌈log₂(n+1)⌉*

[PEGAR RESULTADO: graficas/altura_abb.png]

*Análisis esperado:*

- **ABB balanceado:** la altura debe coincidir exactamente con ⌈log₂(n+1)⌉ (14, 16 y 17) y las comparaciones promedio deben ser cercanas a la altura. Su tiempo debe crecer muy lentamente, siguiendo log n: de 10,000 a 100,000 claves la altura solo pasa de 14 a 17.
- **ABB por inserción aleatoria:** debe quedar algo más alto, con una altura esperada de orden 2·ln n ≈ 1.39·log₂ n, pero sigue siendo logarítmico.
- **Búsqueda secuencial:** debe crecer linealmente. Al multiplicar n por 10, el tiempo se multiplica por cerca de 10, con unas n/2 comparaciones promedio en las búsquedas exitosas y n en las fallidas. La distancia entre las curvas crece con n, que es exactamente la diferencia entre O(log n) y O(n).
