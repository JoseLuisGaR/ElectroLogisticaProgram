<!-- Ruta: docs/reporte/23_grafo_dijkstra_ruteo.md · Responsables: A (Stephanny Elizabeth Torres Romo) — grafo, Dijkstra, vecino más cercano y ruteo dinámico; B (Bárbara Sofía Pérez Romo) — reconstrucción del camino; C (José Luis García Robinson) — tablas de ruteo · Fase 5 -->

## Red logística y ruteo

### Grafo ponderado con lista de adyacencia

La red de Monclova del DML es un **grafo dirigido y ponderado** con 14 nodos (2 almacenes centrales, 3 centros de acopio y 9 domicilios) y 42 tramos. El peso de cada tramo es su costo en minutos; además guarda los kilómetros. Es dirigido porque el costo de ida y el de vuelta pueden diferir (por ejemplo, ACO-CEN → DOM-01 cuesta 3 min y DOM-01 → ACO-CEN cuesta 4) y porque un tramo puede cerrarse en un solo sentido.

Se eligió **lista de adyacencia** en lugar de matriz porque la red es dispersa (E = 42 ≪ V² = 196): ocupa O(V + E) memoria y recorrer los vecinos de un nodo cuesta O(grado) en lugar de O(V). Cada `NodoDistribucion` es la cabeza de una lista simplemente enlazada de `AristaVial` (memoria dinámica por referencias). Los ids de SQLite se traducen a índices densos 0…V−1 con un ABB construido balanceado, y los tramos se localizan con otro ABB por id. No se usan tablas hash.

**Enlace con SQLite.** `CargadorMemoria.CargarGrafo` lee `nodos_red` y **todos** los tramos con su costo actual y su estado. Los cerrados quedan con `Habilitada = false` y Dijkstra los ignora: el grafo efectivo es el de tramos habilitados, y reabrir un tramo no exige recargar.

**Tabla 46**  
*Complejidad del grafo*

| Operación | Tiempo | Espacio |
|---|---|---|
| Agregar nodo / arista | O(log V) / O(log E) por los ABB | O(1) |
| Índice de un id, buscar tramo | O(log V), O(log E) | — |
| Recorrer salidas de un nodo | O(grado) | O(1) |
| Total del grafo | — | O(V + E) |

### Dijkstra con el montículo de B e inserción perezosa

Dijkstra calcula los caminos de menor costo desde un origen cuando todos los costos son positivos (Dijkstra, 1959; Cormen et al., 2022). Extrae siempre el nodo no definitivo de menor distancia tentativa y **relaja** sus salidas: si d(u) + c(u, v) < d(v), actualiza d(v) y el predecesor de v.

La cola de prioridad es el `MonticuloBinario<T>` de la Fase 3 con **inserción perezosa**. Al mejorar d(v) no se busca la entrada vieja de v para disminuir su clave; se inserta una entrada nueva (v, d′). Al extraer, una entrada se descarta como **obsoleta** si su nodo ya es definitivo o si su distancia ya no coincide con d(v). Cada relajación exitosa inserta a lo más una entrada, así que el montículo guarda O(E) entradas y el costo total es **O((V + E) log E) = O(E log V)**, con espacio O(V + E). Además de las distancias y los predecesores, el resultado registra `TramoPredecesor`, el tramo por el que se llega a cada nodo, que usa el ruteo dinámico.

**Traza sobre los datos del DML.** La tabla es la salida de `Electro.Consola --traza-dijkstra` desde ALM-NTE (exportada a `resultados/traza_dijkstra_ALM-NTE.md` y `.csv`) y la verifica la prueba `RutaDaoTests.TrazaDijkstraSobreElDml_DesdeAlmacenNorte`. Las relajaciones aparecen en el orden de la lista de adyacencia, que es el inverso al de inserción.

**Tabla 47**  
*Traza de Dijkstra desde ALM-NTE*

| Iteración | Nodo extraído | Distancia | Estado | Relajaciones (nodo: anterior → nueva) |
|---:|---|---:|---|---|
| 1 | ALM-NTE | 0 | definitivo | ACO-ORI: ∞→13; DOM-08: ∞→8; DOM-03: ∞→6; ACO-CEN: ∞→10 |
| 2 | DOM-03 | 6 | definitivo | — |
| 3 | DOM-08 | 8 | definitivo | — |
| 4 | ACO-CEN | 10 | definitivo | ACO-PON: ∞→20; DOM-02: ∞→14; DOM-01: ∞→13; ALM-SUR: ∞→21 |
| 5 | ACO-ORI | 13 | definitivo | DOM-04: ∞→18 |
| 6 | DOM-01 | 13 | definitivo | — |
| 7 | DOM-02 | 14 | definitivo | — |
| 8 | DOM-04 | 18 | definitivo | — |
| 9 | ACO-PON | 20 | definitivo | DOM-07: ∞→27; DOM-06: ∞→26 |
| 10 | ALM-SUR | 21 | definitivo | DOM-05: ∞→26 |
| 11 | DOM-05 | 26 | definitivo | — |
| 12 | DOM-06 | 26 | definitivo | — |
| 13 | DOM-07 | 27 | definitivo | — |

**Tabla 48**  
*Distancias y predecesores finales desde ALM-NTE*

| Nodo | Distancia | Predecesor | Nodo | Distancia | Predecesor |
|---|---:|---|---|---:|---|
| ALM-NTE | 0 | — | DOM-03 | 6 | ALM-NTE |
| ALM-SUR | 21 | ACO-CEN | DOM-04 | 18 | ACO-ORI |
| ACO-CEN | 10 | ALM-NTE | DOM-05 | 26 | ALM-SUR |
| ACO-ORI | 13 | ALM-NTE | DOM-06 | 26 | ACO-PON |
| ACO-PON | 20 | ACO-CEN | DOM-07 | 27 | ACO-PON |
| DOM-01 | 13 | ACO-CEN | DOM-08 | 8 | ALM-NTE |
| DOM-02 | 14 | ACO-CEN | DOM-09 | ∞ | — |

Lectura de la traza:

- **Desempate determinista.** En la iteración 5, ACO-ORI y DOM-01 empatan con 13; sale primero ACO-ORI porque el comparador desempata por el índice menor.
- **Relajaciones que no mejoran.** Al extraer DOM-08 (iteración 3), la salida DOM-08 → ACO-ORI daría 8 + 7 = 15 > 13, así que no se modifica nada.
- **Sin entradas obsoletas en esta red.** Desde ALM-NTE ninguna distancia mejora después de fijarse por primera vez; el mecanismo de inserción perezosa se ejercita en `DijkstraTests.InsercionPerezosa_DescartaEntradasObsoletas`, donde B entra con 4 y luego mejora a 3.
- **Destino inalcanzable.** DOM-09 termina en ∞: su única entrada, el tramo 41 desde ACO-PON, está cerrada.

### Reconstrucción recursiva del camino e inalcanzables

`ReconstructorCamino.Reconstruir` aplica la definición recursiva del camino: el camino a x es el camino al predecesor de x seguido de x. La recursión baja hasta el origen y, al regresar, escribe los nodos de origen a destino sin tener que invertir la lista. Su profundidad es el número de nodos del camino, ≤ V (4 para ALM-NTE → ACO-CEN → ALM-SUR → DOM-05, con 26 min y 10.5 km). Para una red urbana de cientos de nodos queda muy lejos del límite de la pila de .NET. Si los predecesores formaran un ciclo por datos corruptos, la profundidad superaría V; eso se detecta y se informa en lugar de desbordar la pila.

Un destino con distancia ∞ devuelve un `ResultadoCamino` explícito con `Alcanzable = false`, camino vacío y un motivo. Así la interfaz y la hoja de ruta pueden mostrarlo («DOM-09 · INALCANZABLE») en lugar de fallar.

### Varias paradas: vecino más cercano

Ordenar las paradas de un vehículo para minimizar el recorrido total es el **problema del viajante** (TSP), NP-difícil. Se usa la heurística del **vecino más cercano** sobre las distancias de Dijkstra:

1. Partir del almacén base del vehículo.
2. Ejecutar Dijkstra desde la posición actual y elegir el destino pendiente de menor costo.
3. Avanzar a ese destino y repetir. Los destinos sin camino se reportan como inalcanzables.

No garantiza el orden óptimo, pero cada tramo entre paradas sí es un camino mínimo. Cuesta k ejecuciones de Dijkstra para k destinos: O(k · E log V).

La ruta se guarda en `rutas` y en **`ruta_paradas`**: cada parada con su orden, nodo, envío, distancia y costo estimados desde la anterior, costo acumulado y estado de entrega. Los destinos inalcanzables se guardan al final con estado `INALCANZABLE`. Al iniciar, las rutas activas se reconstruyen respetando el orden guardado (`VecinoMasCercano.ReconstruirConOrden`).

**Tabla 49**  
*Hojas de ruta tras asignar los pendientes del DML (`--ruteo-dinamico`, paso 1)*

| Vehículo | Orden de paradas | Costo | Distancia | Inalcanzables |
|---|---|---:|---:|---|
| CLM-101 (ALM-NTE) | DOM-03 → DOM-08 → DOM-01 → DOM-02 | 32 min | 12.2 km | — |
| CLM-201 (ALM-SUR) | DOM-05 → DOM-07 → DOM-06 → DOM-04 | 47 min | 17.7 km | DOM-09 (guía EL261105000006) |

### Ruteo dinámico

Al cerrar un tramo, reabrirlo o cambiar su costo, el sistema **persiste el cambio**, actualiza el grafo y **recalcula solo las rutas afectadas**. Cada ruta conserva los árboles de Dijkstra que usó, uno por punto de partida. Como el vecino más cercano solo depende de las distancias desde esos puntos hacia los destinos de la ruta, si ninguna de ellas cambia la ruta sería idéntica. El criterio es exacto:

- **Cierre o aumento de costo:** la ruta se afecta si el camino mínimo de alguno de sus árboles hacia alguno de sus destinos pasa por el tramo (se recorren los predecesores).
- **Apertura o disminución de costo** del tramo u → v: se ejecuta Dijkstra una vez desde v, y la ruta se afecta si para algún árbol s y destino x se cumple d_s(u) + c′ + d_v(x) < d_s(x).
- **Árboles desactualizados:** las rutas no afectadas cuyos árboles sí cambian (el tramo estaba en el árbol, pero no en el camino hacia un destino) se refrescan en memoria con el mismo orden, para que los árboles guardados sigan siendo exactos.

**Persistencia en dos transacciones.** (1) Se guarda el tramo y, tras el COMMIT, se actualiza el grafo. (2) Las rutas recalculadas se insertan como rutas nuevas con `id_ruta_anterior` (trazabilidad) y las anteriores pasan a `RECALCULADA`; tras el COMMIT se reemplazan en memoria. La aplicación de ventana ofrece estas acciones en la pestaña Rutas y la consola ejecuta el mismo escenario (`--ruteo-dinamico`).

**Tabla 50**  
*Escenario de ruteo dinámico sobre el DML*

| Paso | Cambio | Rutas evaluadas | Recalculadas | Efecto |
|---|---|---:|---:|---|
| 2 | Cerrar tramo 3 (ALM-NTE → DOM-03), primer tramo de la ruta de CLM-101 | 2 | 1 | CLM-101 pasa de 32 a 35 min: visita DOM-08 antes que DOM-03. CLM-201 no se toca. |
| 3 | Subir 30 min el costo del tramo 16 (ACO-PON → ALM-SUR), que ninguna ruta usa | 2 | 0 | Ninguna ruta cambia |
| 4 | Reabrir tramo 41 (ACO-PON → DOM-09) | 2 | 1 | CLM-201 incorpora DOM-09 (inalcanzables 1 → 0); su costo sube de 47 a 83 min porque ahora visita una parada más |

**Tabla 51**  
*Complejidad del ruteo*

| Operación | Tiempo |
|---|---|
| Dijkstra | O(E log V) |
| Reconstrucción del camino | O(L), recursión de profundidad L ≤ V |
| Vecino más cercano con k destinos | O(k · E log V + k²) |
| Detectar rutas afectadas (R rutas, A árboles, k destinos) | O(R · A · k · V) + un Dijkstra en las mejoras |
| Recalcular una ruta afectada | O(k · E log V) |
