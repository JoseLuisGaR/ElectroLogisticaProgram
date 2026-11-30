<!-- Ruta: docs/reporte/24_ordenamiento_rendimiento.md · Responsables: A (Stephanny Elizabeth Torres Romo) — banco de benchmarks y gráficas; B (Bárbara Sofía Pérez Romo) — QuickSort y comparadores; C (José Luis García Robinson) — MergeSort y benchmarks de SQLite · Fase 6 -->

## Ordenamiento masivo y rendimiento

### Comparador genérico

Los tres algoritmos implementan `IOrdenador<T>` y reciben un `IComparador<T>` propio, así que ordenan cualquier tipo por cualquier criterio sin modificarse (principio abierto/cerrado). `FabricaComparadores.Crear(criterio, descendente)` entrega el comparador de pedidos por **precio**, **peso**, **código postal** (ordinal, para agrupar entregas por zona) o **urgencia**. `ComparadorInverso<T>` invierte el sentido.

### QuickSort con mediana de tres y partición en tres vías

1. **Pivote por mediana de tres.** Se ordenan entre sí los elementos inicial, central y final del rango y se toma el central. Con datos ya ordenados o invertidos, un pivote fijo (el primero o el último) produce particiones de tamaño n − 1 y 0, es decir, O(n²). La mediana de tres toma el centro real en esos casos.
2. **Partición en tres vías** (Dijkstra, «bandera holandesa»). Un recorrido deja tres zonas: menores, **iguales** y mayores que el pivote. La zona de iguales ya está en su lugar definitivo y no se vuelve a procesar.

**Por qué tres vías para la urgencia.** La urgencia tiene **pocos valores distintos (1 a 5) y muchísimos repetidos**: en 100,000 pedidos, cada valor aparece unas 20,000 veces. Con una partición de dos vías, los bloques de claves iguales se siguen dividiendo una y otra vez. Esquemas como el de Lomuto, que mandan los iguales a un solo lado, generan particiones extremadamente desbalanceadas y se degradan hacia O(n²). Con tres vías, cada partición fija de golpe todas las copias del pivote: con k claves distintas el costo es O(n·k) (cinco pasadas lineales para la urgencia), y con claves casi todas distintas sigue siendo O(n log n) esperado (Sedgewick y Wayne, 2011). La prueba `CienMilPedidosPorUrgencia_CincoClavesMuyRepetidas` comprueba que la profundidad de recursión no pasa de 5 con 100,000 pedidos.

**Sin desbordamiento de pila.** Tras cada partición se hace recursión solo sobre la parte **menor** y se itera sobre la mayor. Así cada llamada recursiva recibe a lo más la mitad del rango y la profundidad queda acotada por ⌊log₂ n⌋ (≤ 17 para 100,000), incluso con datos ordenados o invertidos. Lo verifican `CienMilOrdenados_ProfundidadLogaritmica` y `CienMilInvertidos_SinDesbordamiento`.

### MergeSort

Divide el rango a la mitad, ordena cada mitad recursivamente y las **mezcla** usando un único búfer auxiliar de n elementos, reservado una vez por llamada. Su costo es Θ(n log n) en **todos** los casos, porque siempre divide igual y mezcla todo. Es **estable**: a igualdad toma el elemento de la izquierda, así que pedidos con la misma urgencia conservan su orden de llegada (lo comprueba `EsEstable_ConservaElOrdenDeLosIguales`). La recursión tiene profundidad ⌈log₂ n⌉.

### Inserción como referencia

`InsertionSort` es Θ(n²) en promedio y Θ(n) con datos ya ordenados. Solo se usa como curva de referencia cuadrática y se limita a **10,000 elementos**; por encima lanza una excepción y el banco lo omite.

**Tabla 52**  
*Complejidad de los algoritmos de ordenamiento*

| Algoritmo | Mejor caso | Promedio | Peor caso | Espacio adicional | Estable |
|---|---|---|---|---|---|
| QuickSort (mediana de 3, 3 vías) | O(n) (todas las claves iguales) | O(n log n); O(n·k) con k claves distintas | O(n²) (muy improbable con mediana de tres) | O(log n) de pila | No |
| MergeSort | Θ(n log n) | Θ(n log n) | Θ(n log n) | O(n) búfer + O(log n) de pila | Sí |
| InsertionSort | Θ(n) (ya ordenado) | Θ(n²) | Θ(n²) | O(1) | Sí |

### Banco de pruebas

`BancoBenchmarks` (A) mide QuickSort, MergeSort e InsertionSort (solo n ≤ 10,000) con **10,000, 50,000 y 100,000 pedidos** aleatorios (semilla 2026) y ya ordenados, por **urgencia** (5 claves muy repetidas) y por **precio** (claves casi todas distintas). El protocolo:

- Compilación Release.
- 1 corrida de calentamiento para el JIT y 5 corridas medidas con `Stopwatch`.
- Antes de cada corrida se copia el arreglo base; la copia no se cronometra.
- Se reportan el promedio y la desviación estándar muestral.
- Tras la primera corrida se verifica que el resultado quedó ordenado.

El CSV usa `CultureInfo.InvariantCulture` e incluye las curvas teóricas n log n, n², n y log n escaladas con un factor k = t₁ / f(n₁) ajustado al primer punto de cada serie, de modo que la curva teórica pasa por la primera medición y lo que se compara es la **forma** de crecimiento.

Comandos:

```powershell
dotnet run -c Release --project src/Electro.Consola -- --bench-orden
```

```powershell
python scripts/graficas.py
```

**Tabla 53**  
*Tiempos de ordenamiento (ms)*

[PEGAR RESULTADO: bench_ordenamiento.csv]

**Figura 9**  
*QuickSort vs. MergeSort por escenario*

[PEGAR RESULTADO: graficas/ordenamiento_comparacion.png]

**Figura 10**  
*Empírico vs. teórico, datos aleatorios por urgencia*

[PEGAR RESULTADO: graficas/ordenamiento_aleatorio_urgencia.png]

**Figura 11**  
*Empírico vs. teórico, datos ya ordenados por urgencia*

[PEGAR RESULTADO: graficas/ordenamiento_ordenado_urgencia.png]

**Figura 12**  
*Empírico vs. teórico, datos aleatorios y ordenados por precio*

[PEGAR RESULTADO: graficas/ordenamiento_aleatorio_precio.png y graficas/ordenamiento_ordenado_precio.png]

*Análisis esperado:*

- **MergeSort** debe seguir n log n en los cuatro escenarios con tiempos parecidos entre sí, porque su trabajo no depende del orden de los datos. De 10,000 a 100,000 elementos debe multiplicarse por cerca de 12.5 (100,000·log 100,000 ÷ 10,000·log 10,000).
- **QuickSort por urgencia** debe ser el más rápido y crecer casi linealmente: con 5 claves distintas, las tres vías lo reducen a unas cuantas pasadas de O(n), así que puede quedar por debajo de la curva n log n.
- **QuickSort por precio** debe seguir n log n. Con datos ya ordenados no debe degradarse, gracias a la mediana de tres; suele ser incluso más rápido que con datos aleatorios, porque las particiones salen balanceadas y hay pocos intercambios.
- **InsertionSort** debe crecer cuadráticamente con datos aleatorios (pegado a la curva n²) y ser casi instantáneo con datos ya ordenados (Θ(n)). Esto muestra por qué no se usa para 50,000 o 100,000 elementos.
- **Desviación estándar:** si en algún punto supera el 10 % del promedio, conviene repetir con más corridas y documentar la carga del equipo.

### Rendimiento en SQLite

**Carga masiva.** `BenchmarkCargaMasiva` (C) inserta n electrodomésticos en una base nueva (la creación no se cronometra) de dos maneras:

- **Fila por fila en autocommit:** cada INSERT es su propia transacción y se confirma en disco.
- **Por lote en una sola transacción:** con un comando preparado que se reutiliza, cambiando solo sus parámetros.

Fila por fila con 100,000 registros puede tardar minutos, porque cada confirmación espera la sincronización del archivo de diario. Por eso esa variante se mide con 3 corridas sin calentamiento, y así se declara en la tabla (columna `corridas`).

**Índices.** `BenchmarkIndices` (C) mide tres comparaciones:

- 200 consultas por SKU (índice único `ux_electrodomesticos_sku`; mitad existentes y mitad inexistentes), con el índice y después de eliminarlo.
- 200 consultas por categoría (`ix_electrodomesticos_categoria`), con el índice y después de eliminarlo.
- El costo de mantener los tres índices del catálogo durante una carga por lote.

Comando:

```powershell
dotnet run -c Release --project src/Electro.Consola -- --bench-sqlite
```

**Tabla 54**  
*Carga masiva (ms)*

[PEGAR RESULTADO: bench_carga_masiva.csv]

**Figura 13**  
*Carga masiva: fila por fila vs. por lote*

[PEGAR RESULTADO: graficas/carga_masiva.png]

**Tabla 55**  
*Efecto de los índices (ms por bloque de consultas o por carga)*

[PEGAR RESULTADO: bench_indices.csv]

**Figura 14**  
*Consultas e inserción con y sin índice*

[PEGAR RESULTADO: graficas/indices.png]

*Análisis esperado:*

- **Carga masiva:** ambas variantes deben crecer linealmente con n, pero la de fila por fila debe ser **uno o más órdenes de magnitud** más lenta. Cada fila paga una transacción completa con escritura del diario y sincronización a disco; el lote paga una sola. Por eso el DAO agrupa en una transacción todas las escrituras de una operación (por ejemplo, una venta con varios renglones).
- **Consultas por SKU:** con índice deben ser prácticamente constantes respecto a n (búsqueda en árbol B, O(log n)); sin índice deben crecer linealmente (recorrido completo, O(n)).
- **Consultas por categoría:** el índice ayuda menos, porque cada categoría abarca alrededor del 5 % de las filas y contar exige visitar todas las coincidencias, pero debe seguir ganando al recorrido completo.
- **Inserción con índices:** debe costar algo más que sin ellos, porque cada INSERT actualiza tres árboles B adicionales. Es el costo que se acepta a cambio de consultas rápidas.
