-- Ruta: sql/ESQUEMA_FINAL.sql · Responsable: C (José Luis García Robinson) · Fase 7
-- Script SQL final de ElectroLogística (versión de esquema 1, PRAGMA user_version = 1).
-- Es el esquema con el que se entrega el proyecto: idéntico a sql/DDL.sql (lo verifica
-- RestriccionesCheckTests.EsquemaFinal_ContieneElDdlVigente) más consultas de verificación
-- al final. Para crear una base nueva con datos de prueba:  Electro.Consola --crear-bd --forzar
-- Documentación del esquema: docs/esquema/Esquema_SQLite.md
-- Esquema de ElectroLogística para SQLite 3 (Microsoft.Data.Sqlite / SQLitePCLRaw e_sqlite3).
-- Convenciones: dinero en centavos (INTEGER), fechas TEXT 'yyyy-MM-ddTHH:mm:ss',
-- booleanos INTEGER 0/1, tablas STRICT (tipos verificados por SQLite).
-- Reglas de integridad RI-01..RI-14: docs/reporte/12_integridad_riesgos_gantt.md.
-- Nota: PRAGMA foreign_keys = ON se ejecuta en cada conexión (FabricaConexiones.Abrir);
-- dentro de una transacción ese PRAGMA no tiene efecto, por eso no va en este script.

-- ───────────────────────────── Red logística ─────────────────────────────

CREATE TABLE nodos_red (
    id_nodo        INTEGER PRIMARY KEY,
    codigo         TEXT    NOT NULL UNIQUE,
    nombre         TEXT    NOT NULL,
    tipo           TEXT    NOT NULL
        CONSTRAINT ck_nodos_red_tipo CHECK (tipo IN ('ALMACEN_CENTRAL', 'CENTRO_ACOPIO', 'DOMICILIO')),
    codigo_postal  TEXT    NOT NULL
        CONSTRAINT ck_nodos_red_cp CHECK (length(codigo_postal) = 5 AND codigo_postal NOT GLOB '*[^0-9]*')
) STRICT;

CREATE TABLE almacenes (
    id_almacen  INTEGER PRIMARY KEY,
    codigo      TEXT    NOT NULL UNIQUE,
    nombre      TEXT    NOT NULL,
    tipo        TEXT    NOT NULL
        CONSTRAINT ck_almacenes_tipo CHECK (tipo IN ('CENTRAL', 'SUCURSAL')),
    id_nodo     INTEGER NOT NULL UNIQUE
        CONSTRAINT fk_almacenes_nodos_red REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    -- Volumen máximo almacenable (m³). La ocupación es SUM(stock × volumen_m3) del inventario.
    capacidad_m3 REAL   NOT NULL DEFAULT 1000
        CONSTRAINT ck_almacenes_capacidad CHECK (capacidad_m3 > 0)
) STRICT;

-- ───────────────────────────── Catálogo e inventario ─────────────────────

CREATE TABLE electrodomesticos (
    id_electrodomestico  INTEGER PRIMARY KEY,
    sku                  TEXT    NOT NULL
        CONSTRAINT ck_electrodomesticos_sku CHECK (length(sku) BETWEEN 4 AND 20 AND sku = upper(sku)),
    nombre               TEXT    NOT NULL,
    marca                TEXT    NOT NULL,
    categoria            TEXT    NOT NULL,
    peso_kg              REAL    NOT NULL
        CONSTRAINT ck_electrodomesticos_peso CHECK (peso_kg > 0),
    volumen_m3           REAL    NOT NULL
        CONSTRAINT ck_electrodomesticos_volumen CHECK (volumen_m3 > 0),
    activo               INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_electrodomesticos_activo CHECK (activo IN (0, 1)),
    fecha_alta           TEXT    NOT NULL
) STRICT;

-- RI-03: el precio vigente es la fila con vigente_hasta IS NULL (único por producto).
CREATE TABLE historial_precios (
    id_historial_precio  INTEGER PRIMARY KEY,
    id_electrodomestico  INTEGER NOT NULL
        CONSTRAINT fk_historial_precios_electrodomesticos REFERENCES electrodomesticos (id_electrodomestico) ON DELETE RESTRICT,
    precio_centavos      INTEGER NOT NULL
        CONSTRAINT ck_historial_precios_precio CHECK (precio_centavos > 0),
    vigente_desde        TEXT    NOT NULL,
    vigente_hasta        TEXT,
    CONSTRAINT ck_historial_precios_rango CHECK (vigente_hasta IS NULL OR vigente_hasta >= vigente_desde)
) STRICT;

-- RI-01: el stock nunca es negativo.
CREATE TABLE inventario (
    id_almacen           INTEGER NOT NULL
        CONSTRAINT fk_inventario_almacenes REFERENCES almacenes (id_almacen) ON DELETE RESTRICT,
    id_electrodomestico  INTEGER NOT NULL
        CONSTRAINT fk_inventario_electrodomesticos REFERENCES electrodomesticos (id_electrodomestico) ON DELETE RESTRICT,
    stock                INTEGER NOT NULL
        CONSTRAINT ck_inventario_stock CHECK (stock >= 0),
    stock_minimo         INTEGER NOT NULL DEFAULT 0
        CONSTRAINT ck_inventario_stock_minimo CHECK (stock_minimo >= 0),
    PRIMARY KEY (id_almacen, id_electrodomestico)
) STRICT;

-- ───────────────────────────── Clientes y pedidos ────────────────────────

CREATE TABLE clientes (
    id_cliente         INTEGER PRIMARY KEY,
    nombre             TEXT    NOT NULL
        CONSTRAINT ck_clientes_nombre CHECK (length(trim(nombre)) > 0),
    telefono           TEXT    NOT NULL
        CONSTRAINT ck_clientes_telefono CHECK (length(telefono) = 10 AND telefono NOT GLOB '*[^0-9]*'),
    correo             TEXT    NOT NULL UNIQUE
        CONSTRAINT ck_clientes_correo CHECK (correo LIKE '%_@_%._%'),
    id_nodo_domicilio  INTEGER NOT NULL
        CONSTRAINT fk_clientes_nodos_red REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    fecha_alta         TEXT    NOT NULL
) STRICT;

CREATE TABLE pedidos (
    id_pedido          INTEGER PRIMARY KEY,
    folio              TEXT    NOT NULL UNIQUE,
    id_cliente         INTEGER NOT NULL
        CONSTRAINT fk_pedidos_clientes REFERENCES clientes (id_cliente) ON DELETE RESTRICT,
    id_almacen_origen  INTEGER NOT NULL
        CONSTRAINT fk_pedidos_almacenes REFERENCES almacenes (id_almacen) ON DELETE RESTRICT,
    fecha_creacion     TEXT    NOT NULL,
    estado             TEXT    NOT NULL
        CONSTRAINT ck_pedidos_estado CHECK (estado IN ('PENDIENTE', 'ASIGNADO', 'EN_RUTA', 'ENTREGADO', 'CANCELADO', 'DEVUELTO')),
    urgencia           INTEGER NOT NULL
        CONSTRAINT ck_pedidos_urgencia CHECK (urgencia BETWEEN 1 AND 5),
    tipo_entrega       TEXT    NOT NULL
        CONSTRAINT ck_pedidos_tipo_entrega CHECK (tipo_entrega IN ('ESTANDAR', 'EXPRESS', 'PROGRAMADA'))
) STRICT;

-- RI-04: precio unitario congelado al momento de la venta.
CREATE TABLE detalle_pedido (
    id_pedido                 INTEGER NOT NULL
        CONSTRAINT fk_detalle_pedido_pedidos REFERENCES pedidos (id_pedido) ON DELETE RESTRICT,
    id_electrodomestico       INTEGER NOT NULL
        CONSTRAINT fk_detalle_pedido_electrodomesticos REFERENCES electrodomesticos (id_electrodomestico) ON DELETE RESTRICT,
    cantidad                  INTEGER NOT NULL
        CONSTRAINT ck_detalle_pedido_cantidad CHECK (cantidad > 0),
    precio_unitario_centavos  INTEGER NOT NULL
        CONSTRAINT ck_detalle_pedido_precio CHECK (precio_unitario_centavos > 0),
    PRIMARY KEY (id_pedido, id_electrodomestico)
) STRICT;

CREATE TABLE historial_estados_pedido (
    id_historial_estado  INTEGER PRIMARY KEY,
    id_pedido            INTEGER NOT NULL
        CONSTRAINT fk_historial_estados_pedidos REFERENCES pedidos (id_pedido) ON DELETE RESTRICT,
    estado_anterior      TEXT
        CONSTRAINT ck_historial_estados_anterior CHECK (estado_anterior IS NULL OR estado_anterior IN ('PENDIENTE', 'ASIGNADO', 'EN_RUTA', 'ENTREGADO', 'CANCELADO', 'DEVUELTO')),
    estado_nuevo         TEXT    NOT NULL
        CONSTRAINT ck_historial_estados_nuevo CHECK (estado_nuevo IN ('PENDIENTE', 'ASIGNADO', 'EN_RUTA', 'ENTREGADO', 'CANCELADO', 'DEVUELTO')),
    fecha                TEXT    NOT NULL,
    motivo               TEXT    NOT NULL,
    CONSTRAINT ck_historial_estados_cambio CHECK (estado_anterior IS NULL OR estado_anterior <> estado_nuevo)
) STRICT;

-- ───────────────────────────── Envíos y flota ────────────────────────────

CREATE TABLE envios (
    id_envio         INTEGER PRIMARY KEY,
    id_pedido        INTEGER NOT NULL
        CONSTRAINT fk_envios_pedidos REFERENCES pedidos (id_pedido) ON DELETE RESTRICT,
    numero_guia      TEXT    NOT NULL,
    id_nodo_destino  INTEGER NOT NULL
        CONSTRAINT fk_envios_nodos_red REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    estado           TEXT    NOT NULL
        CONSTRAINT ck_envios_estado CHECK (estado IN ('PREPARACION', 'EN_TRANSITO', 'ENTREGADO', 'DEVUELTO', 'CANCELADO')),
    fecha_creacion   TEXT    NOT NULL
) STRICT;

CREATE TABLE vehiculos (
    id_vehiculo           INTEGER PRIMARY KEY,
    placa                 TEXT    NOT NULL UNIQUE,
    descripcion           TEXT    NOT NULL,
    capacidad_volumen_m3  REAL    NOT NULL
        CONSTRAINT ck_vehiculos_volumen CHECK (capacidad_volumen_m3 > 0),
    capacidad_peso_kg     REAL    NOT NULL
        CONSTRAINT ck_vehiculos_peso CHECK (capacidad_peso_kg > 0),
    id_almacen_base       INTEGER NOT NULL
        CONSTRAINT fk_vehiculos_almacenes REFERENCES almacenes (id_almacen) ON DELETE RESTRICT,
    activo                INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_vehiculos_activo CHECK (activo IN (0, 1))
) STRICT;

CREATE TABLE asignaciones_envio (
    id_asignacion     INTEGER PRIMARY KEY,
    id_envio          INTEGER NOT NULL
        CONSTRAINT fk_asignaciones_envios REFERENCES envios (id_envio) ON DELETE RESTRICT,
    id_vehiculo       INTEGER NOT NULL
        CONSTRAINT fk_asignaciones_vehiculos REFERENCES vehiculos (id_vehiculo) ON DELETE RESTRICT,
    fecha_asignacion  TEXT    NOT NULL,
    vigente           INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_asignaciones_vigente CHECK (vigente IN (0, 1))
) STRICT;

-- ───────────────────────────── Ruteo ─────────────────────────────────────

CREATE TABLE tramos (
    id_tramo             INTEGER PRIMARY KEY,
    id_nodo_origen       INTEGER NOT NULL
        CONSTRAINT fk_tramos_origen REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    id_nodo_destino      INTEGER NOT NULL
        CONSTRAINT fk_tramos_destino REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    distancia_km         REAL    NOT NULL
        CONSTRAINT ck_tramos_distancia CHECK (distancia_km > 0),
    costo                REAL    NOT NULL
        CONSTRAINT ck_tramos_costo CHECK (costo > 0),
    habilitado           INTEGER NOT NULL DEFAULT 1
        CONSTRAINT ck_tramos_habilitado CHECK (habilitado IN (0, 1)),
    fecha_actualizacion  TEXT    NOT NULL,
    CONSTRAINT ck_tramos_sin_lazo CHECK (id_nodo_origen <> id_nodo_destino)
) STRICT;

CREATE TABLE rutas (
    id_ruta              INTEGER PRIMARY KEY,
    id_vehiculo          INTEGER NOT NULL
        CONSTRAINT fk_rutas_vehiculos REFERENCES vehiculos (id_vehiculo) ON DELETE RESTRICT,
    id_nodo_origen       INTEGER NOT NULL
        CONSTRAINT fk_rutas_nodos_red REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    fecha_planificacion  TEXT    NOT NULL,
    estado               TEXT    NOT NULL
        CONSTRAINT ck_rutas_estado CHECK (estado IN ('PLANIFICADA', 'EN_CURSO', 'COMPLETADA', 'RECALCULADA')),
    costo_total          REAL    NOT NULL
        CONSTRAINT ck_rutas_costo CHECK (costo_total >= 0),
    distancia_total_km   REAL    NOT NULL
        CONSTRAINT ck_rutas_distancia CHECK (distancia_total_km >= 0),
    id_ruta_anterior     INTEGER
        CONSTRAINT fk_rutas_ruta_anterior REFERENCES rutas (id_ruta) ON DELETE RESTRICT
) STRICT;

CREATE TABLE ruta_paradas (
    id_parada              INTEGER PRIMARY KEY,
    id_ruta                INTEGER NOT NULL
        CONSTRAINT fk_ruta_paradas_rutas REFERENCES rutas (id_ruta) ON DELETE RESTRICT,
    orden                  INTEGER NOT NULL
        CONSTRAINT ck_ruta_paradas_orden CHECK (orden >= 1),
    id_nodo                INTEGER NOT NULL
        CONSTRAINT fk_ruta_paradas_nodos_red REFERENCES nodos_red (id_nodo) ON DELETE RESTRICT,
    id_envio               INTEGER
        CONSTRAINT fk_ruta_paradas_envios REFERENCES envios (id_envio) ON DELETE RESTRICT,
    distancia_km_estimada  REAL    NOT NULL
        CONSTRAINT ck_ruta_paradas_distancia CHECK (distancia_km_estimada >= 0),
    costo_estimado         REAL    NOT NULL
        CONSTRAINT ck_ruta_paradas_costo CHECK (costo_estimado >= 0),
    costo_acumulado        REAL    NOT NULL
        CONSTRAINT ck_ruta_paradas_acumulado CHECK (costo_acumulado >= 0),
    estado_entrega         TEXT    NOT NULL
        CONSTRAINT ck_ruta_paradas_estado CHECK (estado_entrega IN ('PENDIENTE', 'ENTREGADA', 'FALLIDA', 'INALCANZABLE'))
) STRICT;

-- ───────────────────────────── Auditoría (pila de deshacer) ──────────────

CREATE TABLE bitacora_operaciones (
    id_operacion     INTEGER PRIMARY KEY,
    tipo             TEXT    NOT NULL
        CONSTRAINT ck_bitacora_tipo CHECK (tipo IN ('VENTA', 'CANCELACION', 'DEVOLUCION', 'REASIGNACION')),
    carga_util       TEXT    NOT NULL
        CONSTRAINT ck_bitacora_json CHECK (json_valid(carga_util)),
    fecha            TEXT    NOT NULL,
    estado           TEXT    NOT NULL DEFAULT 'APLICADA'
        CONSTRAINT ck_bitacora_estado CHECK (estado IN ('APLICADA', 'REVERTIDA')),
    fecha_reversion  TEXT,
    CONSTRAINT ck_bitacora_reversion CHECK (
        (estado = 'APLICADA' AND fecha_reversion IS NULL) OR
        (estado = 'REVERTIDA' AND fecha_reversion IS NOT NULL))
) STRICT;

-- ───────────────────────────── Índices ───────────────────────────────────

CREATE UNIQUE INDEX ux_electrodomesticos_sku          ON electrodomesticos (sku);
CREATE INDEX        ix_electrodomesticos_categoria    ON electrodomesticos (categoria);
CREATE INDEX        ix_electrodomesticos_marca        ON electrodomesticos (marca);
CREATE UNIQUE INDEX ux_historial_precios_vigente      ON historial_precios (id_electrodomestico) WHERE vigente_hasta IS NULL;
CREATE INDEX        ix_historial_precios_producto_fecha ON historial_precios (id_electrodomestico, vigente_desde);
CREATE INDEX        ix_inventario_electrodomestico    ON inventario (id_electrodomestico);
CREATE INDEX        ix_clientes_nodo                  ON clientes (id_nodo_domicilio);
CREATE INDEX        ix_pedidos_cliente                ON pedidos (id_cliente);
CREATE INDEX        ix_pedidos_estado                 ON pedidos (estado);
CREATE INDEX        ix_detalle_pedido_electrodomestico ON detalle_pedido (id_electrodomestico);
CREATE INDEX        ix_historial_estados_pedido       ON historial_estados_pedido (id_pedido, fecha);
CREATE UNIQUE INDEX ux_envios_numero_guia             ON envios (numero_guia);
CREATE UNIQUE INDEX ux_envios_pedido                  ON envios (id_pedido);
CREATE INDEX        ix_envios_estado                  ON envios (estado);
CREATE UNIQUE INDEX ux_asignaciones_envio_vigente     ON asignaciones_envio (id_envio) WHERE vigente = 1;
CREATE INDEX        ix_asignaciones_vehiculo          ON asignaciones_envio (id_vehiculo, vigente);
CREATE UNIQUE INDEX ux_tramos_origen_destino          ON tramos (id_nodo_origen, id_nodo_destino);
CREATE INDEX        ix_tramos_destino                 ON tramos (id_nodo_destino);
CREATE INDEX        ix_rutas_vehiculo_estado          ON rutas (id_vehiculo, estado);
CREATE UNIQUE INDEX ux_ruta_paradas_orden             ON ruta_paradas (id_ruta, orden);
CREATE INDEX        ix_bitacora_estado_id             ON bitacora_operaciones (estado, id_operacion);

-- ───────────────────────────── Vistas ────────────────────────────────────

-- Catálogo con precio vigente y existencias totales.
CREATE VIEW v_catalogo AS
SELECT e.id_electrodomestico,
       e.sku,
       e.nombre,
       e.marca,
       e.categoria,
       hp.precio_centavos,
       e.peso_kg,
       e.volumen_m3,
       e.activo,
       COALESCE((SELECT SUM(i.stock)
                   FROM inventario i
                  WHERE i.id_electrodomestico = e.id_electrodomestico), 0) AS stock_total
  FROM electrodomesticos e
  JOIN historial_precios hp
    ON hp.id_electrodomestico = e.id_electrodomestico
   AND hp.vigente_hasta IS NULL;

-- Resumen de cualquier pedido (totales derivados del detalle, sin columnas redundantes).
CREATE VIEW v_resumen_pedidos AS
SELECT p.id_pedido,
       p.folio,
       p.estado,
       SUM(d.cantidad * d.precio_unitario_centavos) AS total_centavos,
       SUM(d.cantidad * e.peso_kg)                  AS peso_kg,
       SUM(d.cantidad * e.volumen_m3)               AS volumen_m3,
       n.codigo_postal,
       p.urgencia,
       p.tipo_entrega,
       p.fecha_creacion,
       en.id_nodo_destino
  FROM pedidos p
  JOIN detalle_pedido d     ON d.id_pedido = p.id_pedido
  JOIN electrodomesticos e  ON e.id_electrodomestico = d.id_electrodomestico
  JOIN envios en            ON en.id_pedido = p.id_pedido
  JOIN nodos_red n          ON n.id_nodo = en.id_nodo_destino
 GROUP BY p.id_pedido, p.folio, p.estado, n.codigo_postal, p.urgencia, p.tipo_entrega,
          p.fecha_creacion, en.id_nodo_destino;

-- Pedidos pendientes de despacho: fuente de la cola de prioridad al iniciar.
CREATE VIEW v_pedidos_pendientes AS
SELECT id_pedido, folio, total_centavos, peso_kg, volumen_m3, codigo_postal,
       urgencia, tipo_entrega, fecha_creacion, id_nodo_destino
  FROM v_resumen_pedidos
 WHERE estado = 'PENDIENTE';

-- Paquetes (envíos con su peso y volumen): ABB de guías y First-Fit Decreasing.
CREATE VIEW v_paquetes AS
SELECT en.id_envio,
       en.numero_guia,
       en.id_pedido,
       SUM(d.cantidad * e.peso_kg)    AS peso_kg,
       SUM(d.cantidad * e.volumen_m3) AS volumen_m3,
       en.id_nodo_destino,
       en.estado,
       p.urgencia
  FROM envios en
  JOIN pedidos p            ON p.id_pedido = en.id_pedido
  JOIN detalle_pedido d     ON d.id_pedido = en.id_pedido
  JOIN electrodomesticos e  ON e.id_electrodomestico = d.id_electrodomestico
 GROUP BY en.id_envio, en.numero_guia, en.id_pedido, en.id_nodo_destino, en.estado, p.urgencia;

PRAGMA user_version = 1;

-- ───────────────────────────── Verificación (ejecutar tras cargar datos) ──
-- PRAGMA foreign_keys = ON;                -- en cada conexión
-- PRAGMA integrity_check;                  -- debe devolver 'ok'
-- PRAGMA foreign_key_check;                -- no debe devolver filas
-- SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;   -- 16 tablas
-- SELECT name FROM sqlite_master WHERE type = 'index' AND name LIKE 'ix_%' OR name LIKE 'ux_%';     -- 21 índices
-- SELECT COUNT(*) FROM v_pedidos_pendientes;                                -- pedidos para la cola de despacho
-- SELECT id_electrodomestico, COUNT(*) FROM historial_precios
--  WHERE vigente_hasta IS NULL GROUP BY id_electrodomestico HAVING COUNT(*) > 1;   -- RI-03: sin filas
-- SELECT * FROM inventario WHERE stock < 0;                                 -- RI-01: sin filas
-- SELECT * FROM bitacora_operaciones WHERE estado = 'APLICADA' ORDER BY id_operacion;  -- pila de deshacer