<!-- Ruta: docs/reporte/14_modelo_relacional.md · Responsable: C (José Luis García Robinson) · Fase 2 -->

## Modelo relacional en SQLite

### Esquema

El esquema tiene 16 tablas, 21 índices con nombre y 4 vistas (`sql/DDL.sql`). El diagrama entidad-relación completo está en `docs/diagramas/entidad_relacion.md` (Figura 4). Las tablas se agrupan en cinco áreas:

- **Red logística:** `nodos_red`, `almacenes`, `tramos`.
- **Catálogo e inventario:** `electrodomesticos`, `historial_precios`, `inventario`.
- **Ventas:** `clientes`, `pedidos`, `detalle_pedido`, `historial_estados_pedido`.
- **Envíos y flota:** `envios`, `vehiculos`, `asignaciones_envio`, `rutas`, `ruta_paradas`.
- **Auditoría:** `bitacora_operaciones`, respaldo persistente de la pila de deshacer.

**Figura 4**  
*Núcleo del modelo entidad-relación (versión completa en `docs/diagramas/entidad_relacion.md`)*

```mermaid
erDiagram
    clientes ||--o{ pedidos : realiza
    pedidos ||--|{ detalle_pedido : contiene
    electrodomesticos ||--o{ detalle_pedido : "se vende en"
    electrodomesticos ||--|{ historial_precios : "tiene precios"
    almacenes ||--o{ inventario : almacena
    electrodomesticos ||--o{ inventario : "existe en"
    pedidos ||--|| envios : "se envía como"
    envios ||--o{ asignaciones_envio : "se asigna en"
    vehiculos ||--o{ asignaciones_envio : recibe
    nodos_red ||--o{ tramos : conecta
    rutas ||--|{ ruta_paradas : ordena
```

### Normalización

**Tabla 26**  
*Verificación de formas normales*

| Forma normal | Criterio | Cómo se cumple |
|---|---|---|
| 1FN | Atributos atómicos, sin grupos repetidos | Los renglones de un pedido van en `detalle_pedido` (una fila por producto), no en columnas `producto1, producto2…`; las paradas van en `ruta_paradas` |
| 2FN | En llaves compuestas, ningún atributo depende de solo una parte | `inventario(id_almacen, id_electrodomestico)` guarda solo `stock` y `stock_minimo`, que dependen del par completo; `detalle_pedido` guarda `cantidad` y `precio_unitario_centavos` del par pedido–producto |
| 3FN | Sin dependencias transitivas | El precio vigente no se repite en `electrodomesticos`: se obtiene de `historial_precios` (fila con `vigente_hasta IS NULL`). Los totales, el peso y el volumen de un pedido no se guardan: se derivan del detalle en `v_resumen_pedidos`. El código postal de un pedido se obtiene del nodo destino de su envío |

El precio unitario del detalle **no** es una redundancia: registra un hecho distinto (el precio pactado en la venta, RI-04) que debe conservarse aunque cambie el precio de catálogo.

### Restricciones

Todas las restricciones tienen nombre (`ck_<tabla>_<regla>`, `fk_<tabla>_<referida>`), de modo que el mensaje de error de SQLite identifica la regla violada. La Tabla 18 relaciona cada regla de integridad con su restricción. Además:

- Las tablas son `STRICT`: SQLite rechaza un valor de tipo incorrecto en lugar de convertirlo en silencio.
- Las FK usan `ON DELETE RESTRICT`: la historia no se borra; las bajas son cambios de estado (RI-12).
- Cada conexión ejecuta `PRAGMA foreign_keys = ON` (`FabricaConexiones.Abrir`). SQLite lo tiene desactivado por omisión (SQLite Consortium, s. f.).
- Dos índices únicos parciales expresan reglas que un CHECK no puede verificar porque involucran varias filas: `ux_historial_precios_vigente` (un precio vigente por producto) y `ux_asignaciones_envio_vigente` (un vehículo vigente por envío).

### Índices

**Tabla 27**  
*Índices de consulta y su justificación*

| Índice | Consulta que acelera | Uso en el sistema |
|---|---|---|
| `ux_electrodomesticos_sku` | `ORDER BY sku`, `WHERE sku = @sku` | Carga ordenada al ABB de SKU; unicidad del SKU |
| `ix_electrodomesticos_categoria`, `ix_electrodomesticos_marca` | `WHERE categoria = @c`, `WHERE marca = @m` | Filtros del catálogo (Fase 4) y benchmark de índices (Fase 6) |
| `ix_pedidos_cliente` | Pedidos de un cliente | Consulta de historial por cliente |
| `ix_pedidos_estado` | `WHERE estado = 'PENDIENTE'` | Reconstrucción de la cola de despacho al iniciar |
| `ux_envios_numero_guia` | `WHERE numero_guia = @g`, `ORDER BY numero_guia` | Rastreo por guía y carga al ABB de guías |
| `ix_bitacora_estado_id` | `WHERE estado = 'APLICADA' ORDER BY id_operacion` | Reconstrucción de la pila de deshacer |
| `ux_tramos_origen_destino`, `ix_tramos_destino` | Tramos por nodo | Carga del grafo; evita tramos paralelos |

### Vistas

**Tabla 28**  
*Vistas del esquema*

| Vista | Contenido | Consumidor |
|---|---|---|
| `v_catalogo` | Producto con precio vigente y stock total | Consultas parametrizadas del catálogo y carga del ABB de SKU |
| `v_resumen_pedidos` | Totales, peso y volumen derivados del detalle | Consultas de pedidos en cualquier estado |
| `v_pedidos_pendientes` | `v_resumen_pedidos` filtrada a `PENDIENTE` | Reconstrucción de la cola de despacho |
| `v_paquetes` | Envío con peso, volumen, destino y urgencia | ABB de guías y First-Fit Decreasing |

### Datos de prueba

`sql/DML.sql` carga datos ficticios coherentes, diseñados para que cada traza del reporte tenga un caso (Tabla 29). La prueba `EsquemaSqliteTests` verifica sus cantidades, `PRAGMA integrity_check = ok`, cero violaciones de llave foránea y que el último estado del historial de cada pedido coincide con su estado actual.

**Tabla 29**  
*Contenido de los datos de prueba*

| Tabla | Filas | Caso que permite probar |
|---|---:|---|
| `nodos_red` | 14 | 2 almacenes centrales, 3 centros de acopio, 9 domicilios; DOM-09 aislado (destino inalcanzable) |
| `tramos` | 42 | Grafo dirigido con costos asimétricos; el tramo 41 está cerrado (ruteo dinámico al reabrirlo) |
| `electrodomesticos` / `historial_precios` | 24 / 28 | 6 marcas y 6 categorías; 4 productos con cambio de precio (RI-03) |
| `inventario` | 72 | Existencias por almacén; el dúplex sin stock en la sucursal (stock insuficiente) |
| `pedidos` | 12 | Los seis estados; 6 pendientes para la cola, uno de ellos hacia DOM-09 |
| `asignaciones_envio` | 6 | Una reasignación (una fila no vigente) |
| `bitacora_operaciones` | 14 | 13 aplicadas y 1 revertida; tope = devolución del pedido 12 (deshacer posible) |

### Archivo de base de datos

El archivo `datos/electro.db` se genera con `dotnet run --project src/Electro.Consola -- --crear-bd --forzar`. Los scripts están embebidos en `Electro.Core`, así que las pruebas y la aplicación pueden recrear la base sin depender de rutas en disco. El archivo se versiona en el repositorio, como exige la guía; el `.gitignore` excluye solo las bases temporales de pruebas y benchmarks.
