<!-- Ruta: docs/reporte/20_estructuras_lineales_buffer.md · Responsable: B (Bárbara Sofía Pérez Romo) · Fase 2 -->

# Bloque de Estructura de Datos

## Estructuras lineales y buffer de recepción

### Arreglo dinámico como sustituto de `List<T>`

La guía prohíbe las colecciones de .NET en `Electro.Core`. Donde el sistema necesita una secuencia de tamaño variable (resultados de los DAO, trazas de Dijkstra, renglones de un pedido) se usa `ArregloDinamico<T>`: un arreglo `T[]` que, al llenarse, se copia a mano en otro del doble de tamaño. Cada duplicación copia los n elementos existentes, pero ocurre solo cada n inserciones, de modo que el costo **amortizado** de `Agregar` es O(1) (Cormen et al., 2022). Al eliminar, la casilla liberada se pone en `default` para no retener referencias (regla 8).

**Tabla 34**  
*Complejidad del arreglo dinámico*

| Operación | Tiempo | Espacio adicional |
|---|---|---|
| Indexar / asignar | O(1) | — |
| `Agregar` | O(1) amortizado; O(n) en la duplicación | O(n) temporal al crecer |
| `InsertarEn` / `EliminarEn` | O(n) por el corrimiento | — |
| Enumerar (`yield`) | O(n) | O(1) |
| Total | — | O(capacidad), con capacidad < 2n tras crecer |

### Buffer de recepción: cola circular frente a lista enlazada

Las solicitudes de venta (`SolicitudVenta`) pueden llegar más rápido de lo que se confirman en SQLite. El buffer de recepción las retiene en orden de llegada (FIFO) hasta que `ServicioRecepcion` las procesa. Se implementan dos versiones detrás de la misma interfaz `IBufferPedidos<T>`:

- **`ColaCircular<T>`:** arreglo estático de capacidad fija. El frente avanza módulo la capacidad y el final se calcula como `(frente + cantidad) mod capacidad`, así que no se mueve ningún elemento.
- **`ListaEnlazadaCola<T>`:** lista simplemente enlazada con referencias a frente y final. Cada elemento ocupa un nodo `NodoSimple<T>` nuevo.

**Comportamiento con el buffer lleno.** La cola circular **rechaza**: `Encolar` devuelve `false`, incrementa `Rechazados` y no sobrescribe nada. Se descartó la política de «sobrescribir el más antiguo» que se usa en búferes de telemetría porque aquí cada elemento es una venta: perderla en silencio es inaceptable. El rechazo se informa al llamador, que puede reintentar o avisar al usuario. La lista enlazada nunca se llena: su límite es la memoria disponible.

**Tabla 35**  
*Complejidad temporal de ambos buffers*

| Operación | Cola circular | Lista enlazada |
|---|---|---|
| `Encolar` | O(1) | O(1) (una asignación en el heap) |
| `Desencolar` | O(1) | O(1) |
| `VerFrente` | O(1) | O(1) |
| `Limpiar` | O(n) (libera casillas) | O(n) (rompe enlaces) |
| Asignaciones de memoria | 1, al construir | 1 por elemento encolado |

### Consumo de memoria

El consumo se estima con el modelo de objetos de .NET en 64 bits: cabecera de objeto de 16 B, cabecera de arreglo de 24 B y referencias de 8 B, con tamaños alineados a 8 B. Las estimaciones cuentan solo la memoria **estructural**; las solicitudes apuntadas son las mismas en ambos buffers.

- **Cola circular:** M(c) = 48 + (24 + 8c) bytes, **constante** respecto al número de elementos n. Una cola de capacidad 1,000 ocupa 8,072 B vacía o llena.
- **Lista enlazada:** M(n) = 40 + 32n bytes. Cada nodo suma cabecera (16 B), referencia al valor (8 B) y enlace (8 B).

Las dos curvas se cruzan cuando 48 + 24 + 8c = 40 + 32n, es decir, cuando n ≈ c/4. Si el buffer suele estar ocupado a menos de una cuarta parte de su capacidad, la lista consume menos; por encima de eso, la cola circular es más compacta y además no presiona al recolector con una asignación por elemento.

**Tabla 36**  
*Memoria estructural estimada (bytes) según la capacidad c y los elementos n*

| c | n | Cola circular (estimada) | Lista enlazada (estimada) | Más compacta |
|---:|---:|---:|---:|---|
| 1,000 | 100 | 8,072 | 3,240 | Lista |
| 1,000 | 500 | 8,072 | 16,040 | Circular |
| 1,000 | 1,000 | 8,072 | 32,040 | Circular |
| 10,000 | 1,000 | 80,072 | 32,040 | Lista |
| 10,000 | 10,000 | 80,072 | 320,040 | Circular |
| 100,000 | 10,000 | 800,072 | 320,040 | Lista |
| 100,000 | 100,000 | 800,072 | 3,200,040 | Circular |

La medición real se hace con `GC.GetAllocatedBytesForCurrentThread()`, que cuenta exactamente los bytes que el hilo pidió al heap administrado (Microsoft, s. f.-a). Se ejecuta con `Electro.Consola --buffers` y se exporta a `resultados/buffers_memoria.csv`.

**Tabla 37**  
*Memoria medida (bytes)*

[PEGAR RESULTADO: buffers_memoria.csv]

*Análisis esperado:* las columnas medidas deben coincidir con las estimadas de la Tabla 36 en un runtime de 64 bits. La cola circular debe mantenerse constante para una misma capacidad y la lista debe crecer en 32 B por elemento. Una diferencia indicaría asignaciones ocultas (por ejemplo, de cierres o del JIT), que el medidor evita con un calentamiento previo.

### Decisión para el sistema

`ServicioRecepcion` usa por omisión la **cola circular**. Su capacidad acota la memoria y la latencia: si se llena, el sistema está recibiendo más ventas de las que puede confirmar y conviene avisar en lugar de acumular sin límite. Además, su memoria es contigua y se reserva una sola vez. La lista enlazada queda disponible (`TipoBuffer.Enlazado`) para escenarios de ráfagas impredecibles en los que rechazar sea peor que consumir memoria.

### Enlace con SQLite

El buffer es la única estructura **no persistida**, y es intencional: una solicitud en el buffer todavía no es una venta. Solo se convierte en pedido cuando su transacción hace COMMIT en SQLite, momento en que pasa a la cola de despacho, al ABB de guías y a la pila de deshacer. Si la aplicación se cierra con solicitudes en el buffer, esas solicitudes no existen para el negocio (no se cobraron ni se descontó stock). Así se respeta que SQLite sea la única fuente de verdad.
