<!-- Ruta: docs/esquema/Esquema_SQLite.md · Responsable: C (José Luis García Robinson) · Fase 7 -->

# Documentación del esquema SQLite – ElectroLogística

- **Script final:** `sql/ESQUEMA_FINAL.sql`, idéntico a `sql/DDL.sql` más las consultas de verificación; la prueba `RestriccionesCheckTests.EsquemaFinal_ContieneElDdlVigente` comprueba que no divergen.
- **Datos de prueba:** `sql/DML.sql`.
- **Base entregable:** `datos/electro.db`.
- **Versión del esquema:** `PRAGMA user_version = 1`.
- **Diagrama:** `docs/diagramas/entidad_relacion.md`.

## Convenciones

| Aspecto | Convención |
|---|---|
| Nombres | `snake_case`; PK `id_<entidad>` `INTEGER PRIMARY KEY` (alias de rowid) |
| Tipos | Tablas `STRICT`: `INTEGER`, `REAL`, `TEXT` verificados por SQLite |
| Dinero | Centavos `INTEGER` (exacto); el dominio usa `decimal` (`ConversorValores`) |
| Fechas | `TEXT` ISO-8601 `yyyy-MM-ddTHH:mm:ss`, sin zona horaria |
| Booleanos | `INTEGER` con `CHECK (x IN (0, 1))` |
| Restricciones | Con nombre: `ck_<tabla>_<regla>`, `fk_<tabla>_<referida>`, `ux_` índice único, `ix_` índice |
| Llaves foráneas | `ON DELETE RESTRICT`; `PRAGMA foreign_keys = ON` en cada conexión (`FabricaConexiones`) |
| Escritura | Siempre dentro de `BEGIN IMMEDIATE … COMMIT` (`EjecutorTransaccional`) |

## Diccionario de datos

### nodos_red: vértices del grafo logístico

| Columna | Tipo | Descripción |
|---|---|---|
| id_nodo | INTEGER PK | Identificador; se traduce a índice denso del grafo con un ABB |
| codigo | TEXT UK | Código corto (ALM-NTE, ACO-CEN, DOM-01…) |
| nombre | TEXT | Nombre descriptivo |
| tipo | TEXT CK | ALMACEN_CENTRAL, CENTRO_ACOPIO o DOMICILIO |
| codigo_postal | TEXT CK | 5 dígitos |

### almacenes

| Columna | Tipo | Descripción |
|---|---|---|
| id_almacen | INTEGER PK | |
| codigo | TEXT UK | |
| nombre | TEXT | |
| tipo | TEXT CK | CENTRAL o SUCURSAL |
| id_nodo | INTEGER FK UK | Nodo de la red donde está (origen de las rutas) |
| capacidad_m3 | REAL CK | Volumen máximo almacenable (> 0, por omisión 1000). Ocupación = Σ stock × volumen_m3 (Fase 8) |

### electrodomesticos: catálogo

| Columna | Tipo | Descripción |
|---|---|---|
| id_electrodomestico | INTEGER PK | |
| sku | TEXT UK CK | 4–20 caracteres, en mayúsculas; clave del ABB de SKU |
| nombre, marca, categoria | TEXT | `marca` y `categoria` indexadas para los filtros |
| peso_kg, volumen_m3 | REAL CK | > 0; insumo de First-Fit Decreasing |
| activo | INTEGER CK | 0 = dado de baja (baja lógica; sale del ABB) |
| fecha_alta | TEXT | |

### historial_precios: precios por periodo (RI-03)

| Columna | Tipo | Descripción |
|---|---|---|
| id_historial_precio | INTEGER PK | |
| id_electrodomestico | INTEGER FK | |
| precio_centavos | INTEGER CK | > 0 |
| vigente_desde | TEXT | |
| vigente_hasta | TEXT | NULL = precio vigente; único por producto (`ux_historial_precios_vigente`) |

### inventario: existencias por almacén (RI-01)

| Columna | Tipo | Descripción |
|---|---|---|
| id_almacen, id_electrodomestico | INTEGER PK FK | Llave compuesta |
| stock | INTEGER CK | ≥ 0; se descuenta con `UPDATE … WHERE stock >= @cantidad` |
| stock_minimo | INTEGER CK | ≥ 0 (punto de reorden informativo) |

### clientes

| Columna | Tipo | Descripción |
|---|---|---|
| id_cliente | INTEGER PK | |
| nombre | TEXT CK | No vacío |
| telefono | TEXT CK | 10 dígitos |
| correo | TEXT UK CK | Formato básico `x@y.z` |
| id_nodo_domicilio | INTEGER FK | Nodo de entrega por omisión |
| fecha_alta | TEXT | |

### pedidos

| Columna | Tipo | Descripción |
|---|---|---|
| id_pedido | INTEGER PK | También es la posición en el índice directo de la cola de despacho |
| folio | TEXT UK | PED-000001 |
| id_cliente | INTEGER FK | Indexada (`ix_pedidos_cliente`) |
| id_almacen_origen | INTEGER FK | Determina qué vehículos pueden llevarlo |
| fecha_creacion | TEXT | Desempate de prioridad (el más antiguo primero) |
| estado | TEXT CK | PENDIENTE, ASIGNADO, EN_RUTA, ENTREGADO, CANCELADO, DEVUELTO (indexada) |
| urgencia | INTEGER CK | 1–5 |
| tipo_entrega | TEXT CK | ESTANDAR, EXPRESS, PROGRAMADA |

### detalle_pedido

| Columna | Tipo | Descripción |
|---|---|---|
| id_pedido, id_electrodomestico | INTEGER PK FK | |
| cantidad | INTEGER CK | > 0 |
| precio_unitario_centavos | INTEGER CK | > 0; precio congelado al vender (RI-04) |

### historial_estados_pedido

| Columna | Tipo | Descripción |
|---|---|---|
| id_historial_estado | INTEGER PK | |
| id_pedido | INTEGER FK | |
| estado_anterior | TEXT CK | NULL al crear el pedido |
| estado_nuevo | TEXT CK | Distinto del anterior (`ck_historial_estados_cambio`) |
| fecha, motivo | TEXT | |

### envios

| Columna | Tipo | Descripción |
|---|---|---|
| id_envio | INTEGER PK | |
| id_pedido | INTEGER FK UK | Relación 1:1 con pedidos |
| numero_guia | TEXT UK | EL + yyMMdd + id; clave del ABB de guías |
| id_nodo_destino | INTEGER FK | Puede diferir del domicilio del cliente |
| estado | TEXT CK | PREPARACION, EN_TRANSITO, ENTREGADO, DEVUELTO, CANCELADO |
| fecha_creacion | TEXT | |

### vehiculos

| Columna | Tipo | Descripción |
|---|---|---|
| id_vehiculo | INTEGER PK | |
| placa | TEXT UK | |
| descripcion | TEXT | |
| capacidad_volumen_m3, capacidad_peso_kg | REAL CK | > 0; las dos capacidades de FFD |
| id_almacen_base | INTEGER FK | Solo carga pedidos de este almacén |
| activo | INTEGER CK | |

### asignaciones_envio

| Columna | Tipo | Descripción |
|---|---|---|
| id_asignacion | INTEGER PK | |
| id_envio, id_vehiculo | INTEGER FK | |
| fecha_asignacion | TEXT | |
| vigente | INTEGER CK | Una sola vigente por envío (`ux_asignaciones_envio_vigente`); la reasignación anula y crea |

### tramos: aristas dirigidas

| Columna | Tipo | Descripción |
|---|---|---|
| id_tramo | INTEGER PK | |
| id_nodo_origen, id_nodo_destino | INTEGER FK | Distintos; par único (sin aristas paralelas) |
| distancia_km | REAL CK | > 0 |
| costo | REAL CK | > 0, minutos; peso de Dijkstra; lo cambia el ruteo dinámico |
| habilitado | INTEGER CK | 0 = cerrado (Dijkstra lo ignora) |
| fecha_actualizacion | TEXT | Última modificación |

### rutas

| Columna | Tipo | Descripción |
|---|---|---|
| id_ruta | INTEGER PK | |
| id_vehiculo, id_nodo_origen | INTEGER FK | |
| fecha_planificacion | TEXT | |
| estado | TEXT CK | PLANIFICADA, EN_CURSO, COMPLETADA, RECALCULADA |
| costo_total, distancia_total_km | REAL CK | ≥ 0 |
| id_ruta_anterior | INTEGER FK | Ruta a la que reemplaza tras un recálculo (trazabilidad) |

### ruta_paradas

| Columna | Tipo | Descripción |
|---|---|---|
| id_parada | INTEGER PK | |
| id_ruta | INTEGER FK | Par (id_ruta, orden) único |
| orden | INTEGER CK | ≥ 1; orden del vecino más cercano |
| id_nodo, id_envio | INTEGER FK | `id_envio` puede ser NULL |
| distancia_km_estimada, costo_estimado | REAL CK | Desde la parada anterior |
| costo_acumulado | REAL CK | |
| estado_entrega | TEXT CK | PENDIENTE, ENTREGADA, FALLIDA, INALCANZABLE |

### bitacora_operaciones: pila de deshacer persistente

| Columna | Tipo | Descripción |
|---|---|---|
| id_operacion | INTEGER PK | Orden LIFO |
| tipo | TEXT CK | VENTA, CANCELACION, DEVOLUCION, REASIGNACION |
| carga_util | TEXT CK | JSON válido con lo necesario para la operación inversa |
| fecha | TEXT | |
| estado | TEXT CK | APLICADA o REVERTIDA |
| fecha_reversion | TEXT CK | NULL si y solo si APLICADA |

## Vistas

| Vista | Uso |
|---|---|
| `v_catalogo` | Producto + precio vigente + stock total: consultas parametrizadas y carga del ABB de SKU |
| `v_resumen_pedidos` | Totales, peso y volumen derivados del detalle (sin columnas redundantes) |
| `v_pedidos_pendientes` | Fuente de la cola de despacho al iniciar |
| `v_paquetes` | Envíos con peso, volumen, destino y urgencia: ABB de guías y FFD |

## Operaciones de mantenimiento

| Tarea | Cómo |
|---|---|
| Crear la base con datos de prueba | `dotnet run --project src/Electro.Consola -- --crear-bd --forzar` |
| Crear la base vacía | `… --crear-bd --forzar --sin-datos` |
| Respaldar en línea (API de backup) | `… --respaldo [destino.db]`, o `SistemaElectro.Respaldo.Respaldar` |
| Restaurar | `SistemaElectro.RestaurarDesde(respaldo)` (restaura y recarga la memoria) |
| Verificar integridad | `PRAGMA integrity_check` y `PRAGMA foreign_key_check` (`ServicioRespaldo.VerificarIntegridad`) |
| Recuperación tras cierre abrupto | Automática: al reabrir, SQLite revierte la transacción incompleta usando el diario (lo demuestra `RecuperacionTransaccionTests`) |
