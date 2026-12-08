-- Ruta: sql/DML.sql · Responsable: C (José Luis García Robinson) · Fase 2
-- Datos de prueba coherentes para ElectroLogística (todos ficticios: nombres, marcas, teléfonos
-- y correos no corresponden a personas ni empresas reales).
-- Escenario: Monclova, Coahuila. Fechas del 1 al 5 de noviembre de 2026.
-- Cubre todos los estados de pedido, una reasignación, una devolución, una venta revertida,
-- un tramo cerrado y un domicilio inalcanzable (DOM-09) para las trazas del reporte.

-- ───────────────────────────── Red logística (14 nodos) ──────────────────
INSERT INTO nodos_red (id_nodo, codigo, nombre, tipo, codigo_postal) VALUES
 ( 1, 'ALM-NTE', 'Almacén Central Norte',            'ALMACEN_CENTRAL', '25710'),
 ( 2, 'ALM-SUR', 'Almacén Central Sur',              'ALMACEN_CENTRAL', '25750'),
 ( 3, 'ACO-CEN', 'Centro de Acopio Centro',          'CENTRO_ACOPIO',   '25700'),
 ( 4, 'ACO-ORI', 'Centro de Acopio Oriente',         'CENTRO_ACOPIO',   '25730'),
 ( 5, 'ACO-PON', 'Centro de Acopio Poniente',        'CENTRO_ACOPIO',   '25790'),
 ( 6, 'DOM-01',  'Domicilio Sector Centro A',        'DOMICILIO',       '25700'),
 ( 7, 'DOM-02',  'Domicilio Sector Centro B',        'DOMICILIO',       '25700'),
 ( 8, 'DOM-03',  'Domicilio Sector Norte',           'DOMICILIO',       '25716'),
 ( 9, 'DOM-04',  'Domicilio Sector Oriente',         'DOMICILIO',       '25733'),
 (10, 'DOM-05',  'Domicilio Sector Sur',             'DOMICILIO',       '25758'),
 (11, 'DOM-06',  'Domicilio Sector Poniente',        'DOMICILIO',       '25780'),
 (12, 'DOM-07',  'Domicilio Sector Surponiente',     'DOMICILIO',       '25770'),
 (13, 'DOM-08',  'Domicilio Sector Nororiente',      'DOMICILIO',       '25720'),
 (14, 'DOM-09',  'Domicilio Periférico (aislado)',   'DOMICILIO',       '25798');

-- Capacidad en m³: con el inventario inicial quedan al ~75 %, ~78 % y ~57 % de ocupación,
-- de modo que un reabastecimiento grande demuestra el rechazo por capacidad.
INSERT INTO almacenes (id_almacen, codigo, nombre, tipo, id_nodo, capacidad_m3) VALUES
 (1, 'ALM-NTE', 'Almacén Central Norte', 'CENTRAL',  1, 120.0),
 (2, 'ALM-SUR', 'Almacén Central Sur',   'CENTRAL',  2, 120.0),
 (3, 'SUC-CEN', 'Sucursal Centro',       'SUCURSAL', 3,  20.0);

-- 42 tramos dirigidos (costo = minutos estimados). Algunos costos de ida y vuelta difieren
-- por el sentido del tráfico. El tramo 41 (ACO-PON → DOM-09) está CERRADO, por lo que DOM-09
-- no tiene entradas habilitadas y resulta inalcanzable hasta que se reabra.
INSERT INTO tramos (id_tramo, id_nodo_origen, id_nodo_destino, distancia_km, costo, habilitado, fecha_actualizacion) VALUES
 ( 1,  1,  3, 4.0, 10, 1, '2026-10-25T08:00:00'), ( 2,  3,  1, 4.0, 10, 1, '2026-10-25T08:00:00'),
 ( 3,  1,  8, 2.5,  6, 1, '2026-10-25T08:00:00'), ( 4,  8,  1, 2.5,  6, 1, '2026-10-25T08:00:00'),
 ( 5,  1, 13, 3.0,  8, 1, '2026-10-25T08:00:00'), ( 6, 13,  1, 3.0,  8, 1, '2026-10-25T08:00:00'),
 ( 7,  1,  4, 5.5, 13, 1, '2026-10-25T08:00:00'), ( 8,  4,  1, 5.5, 14, 1, '2026-10-25T08:00:00'),
 ( 9,  2,  3, 4.5, 11, 1, '2026-10-25T08:00:00'), (10,  3,  2, 4.5, 11, 1, '2026-10-25T08:00:00'),
 (11,  2, 10, 2.0,  5, 1, '2026-10-25T08:00:00'), (12, 10,  2, 2.0,  5, 1, '2026-10-25T08:00:00'),
 (13,  2, 12, 3.5,  9, 1, '2026-10-25T08:00:00'), (14, 12,  2, 3.5,  9, 1, '2026-10-25T08:00:00'),
 (15,  2,  5, 6.0, 14, 1, '2026-10-25T08:00:00'), (16,  5,  2, 6.0, 15, 1, '2026-10-25T08:00:00'),
 (17,  3,  6, 1.0,  3, 1, '2026-10-25T08:00:00'), (18,  6,  3, 1.0,  4, 1, '2026-10-25T08:00:00'),
 (19,  3,  7, 1.5,  4, 1, '2026-10-25T08:00:00'), (20,  7,  3, 1.5,  4, 1, '2026-10-25T08:00:00'),
 (21,  3,  4, 3.0,  8, 1, '2026-10-25T08:00:00'), (22,  4,  3, 3.0,  8, 1, '2026-10-25T08:00:00'),
 (23,  3,  5, 4.0, 10, 1, '2026-10-25T08:00:00'), (24,  5,  3, 4.0, 11, 1, '2026-10-25T08:00:00'),
 (25,  4,  9, 2.0,  5, 1, '2026-10-25T08:00:00'), (26,  9,  4, 2.0,  5, 1, '2026-10-25T08:00:00'),
 (27,  4, 13, 2.5,  7, 1, '2026-10-25T08:00:00'), (28, 13,  4, 2.5,  7, 1, '2026-10-25T08:00:00'),
 (29,  5, 11, 2.0,  6, 1, '2026-10-25T08:00:00'), (30, 11,  5, 2.0,  6, 1, '2026-10-25T08:00:00'),
 (31,  5, 12, 3.0,  7, 1, '2026-10-25T08:00:00'), (32, 12,  5, 3.0,  7, 1, '2026-10-25T08:00:00'),
 (33,  6,  7, 1.2,  3, 1, '2026-10-25T08:00:00'), (34,  7,  6, 1.2,  3, 1, '2026-10-25T08:00:00'),
 (35,  8, 13, 2.0,  5, 1, '2026-10-25T08:00:00'), (36, 13,  8, 2.0,  5, 1, '2026-10-25T08:00:00'),
 (37, 10, 12, 2.5,  6, 1, '2026-10-25T08:00:00'), (38, 12, 10, 2.5,  6, 1, '2026-10-25T08:00:00'),
 (39, 11, 12, 2.2,  6, 1, '2026-10-25T08:00:00'), (40, 12, 11, 2.2,  6, 1, '2026-10-25T08:00:00'),
 (41,  5, 14, 7.0, 18, 0, '2026-11-04T07:30:00'), (42, 14,  5, 7.0, 18, 1, '2026-10-25T08:00:00');

-- ───────────────────────────── Catálogo (24 productos, 6 marcas, 6 categorías) ──
INSERT INTO electrodomesticos (id_electrodomestico, sku, nombre, marca, categoria, peso_kg, volumen_m3, activo, fecha_alta) VALUES
 ( 1, 'REF-NOR-001', 'Refrigerador 11 pies',        'Nordika',  'Refrigeración',              58.0, 0.62, 1, '2026-06-01T09:00:00'),
 ( 2, 'REF-FRE-002', 'Refrigerador 14 pies',        'Frescal',  'Refrigeración',              66.0, 0.75, 1, '2026-06-01T09:00:00'),
 ( 3, 'REF-HOG-003', 'Refrigerador dúplex 25 pies', 'Hogarmax', 'Refrigeración',             118.0, 1.35, 1, '2026-06-01T09:00:00'),
 ( 4, 'REF-NOR-004', 'Congelador horizontal 7 pies','Nordika',  'Refrigeración',              42.0, 0.48, 1, '2026-06-01T09:00:00'),
 ( 5, 'LAV-BRI-001', 'Lavadora 19 kg',              'Brisa',    'Lavado',                     48.0, 0.52, 1, '2026-06-01T09:00:00'),
 ( 6, 'LAV-HOG-002', 'Lavadora 22 kg',              'Hogarmax', 'Lavado',                     55.0, 0.60, 1, '2026-06-01T09:00:00'),
 ( 7, 'LAV-BRI-003', 'Secadora 20 kg',              'Brisa',    'Lavado',                     45.0, 0.55, 1, '2026-06-01T09:00:00'),
 ( 8, 'LAV-FRE-004', 'Centro de lavado 20 kg',      'Frescal',  'Lavado',                     98.0, 1.05, 1, '2026-06-01T09:00:00'),
 ( 9, 'COC-CUL-001', 'Estufa 30 pulgadas',          'Culinar',  'Cocina',                     42.0, 0.55, 1, '2026-06-01T09:00:00'),
 (10, 'COC-HOG-002', 'Estufa 36 pulgadas',          'Hogarmax', 'Cocina',                     58.0, 0.72, 1, '2026-06-01T09:00:00'),
 (11, 'COC-CUL-003', 'Horno de microondas 1.1 pies','Culinar',  'Cocina',                     12.5, 0.06, 1, '2026-06-01T09:00:00'),
 (12, 'COC-TEC-004', 'Parrilla de inducción',       'Tecnovía', 'Cocina',                      6.0, 0.03, 1, '2026-06-01T09:00:00'),
 (13, 'CLI-BRI-001', 'Minisplit 1 ton frío/calor',  'Brisa',    'Climatización',              38.0, 0.32, 1, '2026-06-01T09:00:00'),
 (14, 'CLI-BRI-002', 'Minisplit 2 ton inverter',    'Brisa',    'Climatización',              52.0, 0.45, 1, '2026-06-01T09:00:00'),
 (15, 'CLI-NOR-003', 'Enfriador evaporativo',       'Nordika',  'Climatización',              14.0, 0.28, 1, '2026-06-01T09:00:00'),
 (16, 'CLI-TEC-004', 'Ventilador de torre',         'Tecnovía', 'Climatización',               5.5, 0.07, 1, '2026-06-01T09:00:00'),
 (17, 'PAN-TEC-001', 'Pantalla 43 pulgadas',        'Tecnovía', 'Pantallas',                   9.0, 0.12, 1, '2026-06-01T09:00:00'),
 (18, 'PAN-TEC-002', 'Pantalla 55 pulgadas',        'Tecnovía', 'Pantallas',                  15.0, 0.20, 1, '2026-06-01T09:00:00'),
 (19, 'PAN-HOG-003', 'Pantalla 65 pulgadas',        'Hogarmax', 'Pantallas',                  22.0, 0.31, 1, '2026-06-01T09:00:00'),
 (20, 'PAN-FRE-004', 'Barra de sonido',             'Frescal',  'Pantallas',                   4.0, 0.03, 1, '2026-06-01T09:00:00'),
 (21, 'PEQ-CUL-001', 'Licuadora 10 velocidades',    'Culinar',  'Pequeños electrodomésticos',  3.2, 0.02, 1, '2026-06-01T09:00:00'),
 (22, 'PEQ-CUL-002', 'Cafetera 12 tazas',           'Culinar',  'Pequeños electrodomésticos',  2.5, 0.02, 1, '2026-06-01T09:00:00'),
 (23, 'PEQ-TEC-003', 'Aspiradora sin bolsa',        'Tecnovía', 'Pequeños electrodomésticos',  6.5, 0.05, 1, '2026-06-01T09:00:00'),
 (24, 'PEQ-BRI-004', 'Plancha de vapor',            'Brisa',    'Pequeños electrodomésticos',  1.4, 0.01, 1, '2026-06-01T09:00:00');

-- Historial de precios: cuatro productos bajaron de precio el 1 de octubre (dos filas cada uno).
INSERT INTO historial_precios (id_historial_precio, id_electrodomestico, precio_centavos, vigente_desde, vigente_hasta) VALUES
 ( 1,  1,  949900, '2026-06-01T09:00:00', '2026-09-30T23:59:59'),
 ( 2,  5,  949900, '2026-06-01T09:00:00', '2026-09-30T23:59:59'),
 ( 3, 13,  849900, '2026-06-01T09:00:00', '2026-09-30T23:59:59'),
 ( 4, 18,  999900, '2026-06-01T09:00:00', '2026-09-30T23:59:59'),
 ( 5,  1,  899900, '2026-10-01T00:00:00', NULL),
 ( 6,  2, 1129900, '2026-06-01T09:00:00', NULL),
 ( 7,  3, 2849900, '2026-06-01T09:00:00', NULL),
 ( 8,  4,  749900, '2026-06-01T09:00:00', NULL),
 ( 9,  5,  899900, '2026-10-01T00:00:00', NULL),
 (10,  6, 1099900, '2026-06-01T09:00:00', NULL),
 (11,  7,  949900, '2026-06-01T09:00:00', NULL),
 (12,  8, 2599900, '2026-06-01T09:00:00', NULL),
 (13,  9,  689900, '2026-06-01T09:00:00', NULL),
 (14, 10, 1049900, '2026-06-01T09:00:00', NULL),
 (15, 11,  189900, '2026-06-01T09:00:00', NULL),
 (16, 12,  249900, '2026-06-01T09:00:00', NULL),
 (17, 13,  799900, '2026-10-01T00:00:00', NULL),
 (18, 14, 1399900, '2026-06-01T09:00:00', NULL),
 (19, 15,  349900, '2026-06-01T09:00:00', NULL),
 (20, 16,   99900, '2026-06-01T09:00:00', NULL),
 (21, 17,  649900, '2026-06-01T09:00:00', NULL),
 (22, 18,  949900, '2026-10-01T00:00:00', NULL),
 (23, 19, 1499900, '2026-06-01T09:00:00', NULL),
 (24, 20,  249900, '2026-06-01T09:00:00', NULL),
 (25, 21,   89900, '2026-06-01T09:00:00', NULL),
 (26, 22,   69900, '2026-06-01T09:00:00', NULL),
 (27, 23,  199900, '2026-06-01T09:00:00', NULL),
 (28, 24,   49900, '2026-06-01T09:00:00', NULL);

-- Inventario: existencias deterministas en los dos centrales (5–15) y pocas en la sucursal (0–3).
INSERT INTO inventario (id_almacen, id_electrodomestico, stock, stock_minimo)
SELECT a.id_almacen,
       e.id_electrodomestico,
       CASE WHEN a.tipo = 'CENTRAL'
            THEN 5 + ((e.id_electrodomestico * 7 + a.id_almacen * 3) % 11)
            ELSE (e.id_electrodomestico * 5) % 4 END,
       CASE WHEN a.tipo = 'CENTRAL' THEN 3 ELSE 1 END
  FROM almacenes a
 CROSS JOIN electrodomesticos e;

-- Ajustes explícitos: sin existencia del dúplex en la sucursal (prueba de stock insuficiente) y
-- barras de sonido suficientes para deshacer la devolución del pedido 12.
UPDATE inventario SET stock = 0 WHERE id_almacen = 3 AND id_electrodomestico = 3;
UPDATE inventario SET stock = 3 WHERE id_almacen = 3 AND id_electrodomestico = 20;

-- ───────────────────────────── Clientes (10, ficticios) ──────────────────
INSERT INTO clientes (id_cliente, nombre, telefono, correo, id_nodo_domicilio, fecha_alta) VALUES
 ( 1, 'Ana Martínez López',      '8661000001', 'ana.martinez@correo.example',      6, '2026-07-02T10:00:00'),
 ( 2, 'Carlos Hernández Ruiz',   '8661000002', 'carlos.hernandez@correo.example',  7, '2026-07-05T11:30:00'),
 ( 3, 'María Fernanda Gómez',    '8661000003', 'mf.gomez@correo.example',          8, '2026-07-11T16:15:00'),
 ( 4, 'Jorge Ramírez Salinas',   '8661000004', 'jorge.ramirez@correo.example',     9, '2026-08-01T09:45:00'),
 ( 5, 'Lucía Treviño Garza',     '8661000005', 'lucia.trevino@correo.example',    10, '2026-08-14T12:00:00'),
 ( 6, 'Roberto Castillo Mena',   '8661000006', 'roberto.castillo@correo.example', 11, '2026-08-20T17:20:00'),
 ( 7, 'Daniela Flores Ibarra',   '8661000007', 'daniela.flores@correo.example',   12, '2026-09-03T10:10:00'),
 ( 8, 'Miguel Ángel Rocha',      '8661000008', 'miguel.rocha@correo.example',     13, '2026-09-18T13:40:00'),
 ( 9, 'Patricia Villarreal Cruz','8661000009', 'patricia.villarreal@correo.example',14,'2026-10-02T09:05:00'),
 (10, 'Fernando Aguilar Ríos',   '8661000010', 'fernando.aguilar@correo.example',  6, '2026-10-12T18:30:00');

-- ───────────────────────────── Flota (5 vehículos) ───────────────────────
INSERT INTO vehiculos (id_vehiculo, placa, descripcion, capacidad_volumen_m3, capacidad_peso_kg, id_almacen_base, activo) VALUES
 (1, 'CLM-101', 'Camioneta 3.5 t caja seca', 12.0, 3500, 1, 1),
 (2, 'CLM-102', 'Camioneta 1.5 t',            6.5, 1500, 1, 1),
 (3, 'CLM-201', 'Camioneta 3.5 t caja seca', 12.0, 3500, 2, 1),
 (4, 'CLM-202', 'Van de reparto',             4.0,  900, 2, 1),
 (5, 'CLM-301', 'Pickup de sucursal',         2.5,  700, 3, 1);

-- ───────────────────────────── Pedidos (12, todos los estados) ───────────
-- 1–6 PENDIENTE (cola de despacho; el 6 va al domicilio aislado), 7–8 ASIGNADO, 9 EN_RUTA,
-- 10 ENTREGADO, 11 CANCELADO (venta revertida), 12 DEVUELTO.
INSERT INTO pedidos (id_pedido, folio, id_cliente, id_almacen_origen, fecha_creacion, estado, urgencia, tipo_entrega) VALUES
 ( 1, 'PED-000001',  1, 1, '2026-11-04T09:20:00', 'PENDIENTE', 5, 'EXPRESS'),
 ( 2, 'PED-000002',  2, 1, '2026-11-04T13:00:00', 'PENDIENTE', 3, 'ESTANDAR'),
 ( 3, 'PED-000003',  3, 1, '2026-11-04T16:35:00', 'PENDIENTE', 5, 'ESTANDAR'),
 ( 4, 'PED-000004',  4, 2, '2026-11-05T09:50:00', 'PENDIENTE', 2, 'PROGRAMADA'),
 ( 5, 'PED-000005',  5, 2, '2026-11-05T11:15:00', 'PENDIENTE', 4, 'EXPRESS'),
 ( 6, 'PED-000006',  9, 2, '2026-11-05T12:05:00', 'PENDIENTE', 3, 'ESTANDAR'),
 ( 7, 'PED-000007',  6, 2, '2026-11-03T10:10:00', 'ASIGNADO',  4, 'ESTANDAR'),
 ( 8, 'PED-000008',  7, 2, '2026-11-03T11:45:00', 'ASIGNADO',  3, 'EXPRESS'),
 ( 9, 'PED-000009',  8, 1, '2026-11-02T09:05:00', 'EN_RUTA',   2, 'ESTANDAR'),
 (10, 'PED-000010', 10, 3, '2026-11-01T09:15:00', 'ENTREGADO', 1, 'PROGRAMADA'),
 (11, 'PED-000011',  1, 1, '2026-11-02T12:30:00', 'CANCELADO', 3, 'ESTANDAR'),
 (12, 'PED-000012',  4, 3, '2026-11-01T10:40:00', 'DEVUELTO',  2, 'ESTANDAR');

-- Precio unitario = precio vigente en la fecha de cada venta (todas posteriores al 1 de octubre).
INSERT INTO detalle_pedido (id_pedido, id_electrodomestico, cantidad, precio_unitario_centavos) VALUES
 ( 1, 11, 1,  189900), ( 1, 21, 1,   89900),
 ( 2,  5, 1,  899900),
 ( 3,  1, 1,  899900), ( 3, 16, 2,   99900),
 ( 4, 19, 1, 1499900),
 ( 5, 13, 1,  799900),
 ( 6, 17, 1,  649900),
 ( 7,  9, 1,  689900), ( 7, 22, 1,   69900),
 ( 8, 14, 1, 1399900),
 ( 9,  6, 1, 1099900),
 (10, 23, 1,  199900),
 (11, 18, 1,  949900),
 (12, 20, 1,  249900);

INSERT INTO historial_estados_pedido (id_historial_estado, id_pedido, estado_anterior, estado_nuevo, fecha, motivo) VALUES
 ( 1, 10, NULL,        'PENDIENTE', '2026-11-01T09:15:00', 'Venta registrada'),
 ( 2, 12, NULL,        'PENDIENTE', '2026-11-01T10:40:00', 'Venta registrada'),
 ( 3, 10, 'PENDIENTE', 'ASIGNADO',  '2026-11-01T12:00:00', 'Asignación First-Fit Decreasing'),
 ( 4, 12, 'PENDIENTE', 'ASIGNADO',  '2026-11-01T12:00:00', 'Asignación First-Fit Decreasing'),
 ( 5, 10, 'ASIGNADO',  'EN_RUTA',   '2026-11-01T14:00:00', 'Salida del vehículo'),
 ( 6, 12, 'ASIGNADO',  'EN_RUTA',   '2026-11-01T14:00:00', 'Salida del vehículo'),
 ( 7, 10, 'EN_RUTA',   'ENTREGADO', '2026-11-01T16:30:00', 'Entrega confirmada'),
 ( 8,  9, NULL,        'PENDIENTE', '2026-11-02T09:05:00', 'Venta registrada'),
 ( 9, 12, 'EN_RUTA',   'ENTREGADO', '2026-11-02T10:00:00', 'Entrega confirmada'),
 (10,  9, 'PENDIENTE', 'ASIGNADO',  '2026-11-02T11:00:00', 'Asignación First-Fit Decreasing'),
 (11, 11, NULL,        'PENDIENTE', '2026-11-02T12:30:00', 'Venta registrada'),
 (12, 11, 'PENDIENTE', 'CANCELADO', '2026-11-02T12:45:00', 'Deshacer venta'),
 (13,  7, NULL,        'PENDIENTE', '2026-11-03T10:10:00', 'Venta registrada'),
 (14,  8, NULL,        'PENDIENTE', '2026-11-03T11:45:00', 'Venta registrada'),
 (15,  7, 'PENDIENTE', 'ASIGNADO',  '2026-11-03T15:00:00', 'Asignación First-Fit Decreasing'),
 (16,  8, 'PENDIENTE', 'ASIGNADO',  '2026-11-03T15:00:00', 'Asignación First-Fit Decreasing'),
 (17,  1, NULL,        'PENDIENTE', '2026-11-04T09:20:00', 'Venta registrada'),
 (18,  2, NULL,        'PENDIENTE', '2026-11-04T13:00:00', 'Venta registrada'),
 (19,  3, NULL,        'PENDIENTE', '2026-11-04T16:35:00', 'Venta registrada'),
 (20,  9, 'ASIGNADO',  'EN_RUTA',   '2026-11-05T08:00:00', 'Salida del vehículo'),
 (21,  4, NULL,        'PENDIENTE', '2026-11-05T09:50:00', 'Venta registrada'),
 (22,  5, NULL,        'PENDIENTE', '2026-11-05T11:15:00', 'Venta registrada'),
 (23,  6, NULL,        'PENDIENTE', '2026-11-05T12:05:00', 'Venta registrada'),
 (24, 12, 'ENTREGADO', 'DEVUELTO',  '2026-11-05T13:30:00', 'Devolución: empaque dañado');

-- ───────────────────────────── Envíos (uno por pedido) ───────────────────
-- Guía = 'EL' + yyMMdd de la fecha de creación + id del envío con 6 dígitos.
INSERT INTO envios (id_envio, id_pedido, numero_guia, id_nodo_destino, estado, fecha_creacion) VALUES
 ( 1,  1, 'EL261104000001',  6, 'PREPARACION', '2026-11-04T09:20:00'),
 ( 2,  2, 'EL261104000002',  7, 'PREPARACION', '2026-11-04T13:00:00'),
 ( 3,  3, 'EL261104000003',  8, 'PREPARACION', '2026-11-04T16:35:00'),
 ( 4,  4, 'EL261105000004',  9, 'PREPARACION', '2026-11-05T09:50:00'),
 ( 5,  5, 'EL261105000005', 10, 'PREPARACION', '2026-11-05T11:15:00'),
 ( 6,  6, 'EL261105000006', 14, 'PREPARACION', '2026-11-05T12:05:00'),
 ( 7,  7, 'EL261103000007', 11, 'PREPARACION', '2026-11-03T10:10:00'),
 ( 8,  8, 'EL261103000008', 12, 'PREPARACION', '2026-11-03T11:45:00'),
 ( 9,  9, 'EL261102000009', 13, 'EN_TRANSITO', '2026-11-02T09:05:00'),
 (10, 10, 'EL261101000010',  6, 'ENTREGADO',   '2026-11-01T09:15:00'),
 (11, 11, 'EL261102000011',  6, 'CANCELADO',   '2026-11-02T12:30:00'),
 (12, 12, 'EL261101000012',  9, 'DEVUELTO',    '2026-11-01T10:40:00');

-- Asignaciones: el envío 8 se asignó primero a la van CLM-202 y luego se reasignó a CLM-201.
INSERT INTO asignaciones_envio (id_asignacion, id_envio, id_vehiculo, fecha_asignacion, vigente) VALUES
 (1, 10, 5, '2026-11-01T12:00:00', 1),
 (2, 12, 5, '2026-11-01T12:00:00', 1),
 (3,  9, 1, '2026-11-02T11:00:00', 1),
 (4,  7, 3, '2026-11-03T15:00:00', 1),
 (5,  8, 4, '2026-11-03T15:00:00', 0),
 (6,  8, 3, '2026-11-04T08:30:00', 1);

-- ───────────────────────────── Bitácora (pila de deshacer) ───────────────
-- Orden cronológico = orden LIFO. La venta 11 se deshizo cuando era el tope (REVERTIDA).
-- Tope actual: devolución del pedido 12 (revertible: el pedido vuelve a ENTREGADO).
INSERT INTO bitacora_operaciones (id_operacion, tipo, carga_util, fecha, estado, fecha_reversion) VALUES
 ( 1, 'VENTA',        '{"IdPedido":10,"IdEnvio":10,"NumeroGuia":"EL261101000010","IdAlmacen":3,"Lineas":[{"IdElectrodomestico":23,"Sku":"PEQ-TEC-003","Cantidad":1}]}', '2026-11-01T09:15:00', 'APLICADA',  NULL),
 ( 2, 'VENTA',        '{"IdPedido":12,"IdEnvio":12,"NumeroGuia":"EL261101000012","IdAlmacen":3,"Lineas":[{"IdElectrodomestico":20,"Sku":"PAN-FRE-004","Cantidad":1}]}', '2026-11-01T10:40:00', 'APLICADA',  NULL),
 ( 3, 'VENTA',        '{"IdPedido":9,"IdEnvio":9,"NumeroGuia":"EL261102000009","IdAlmacen":1,"Lineas":[{"IdElectrodomestico":6,"Sku":"LAV-HOG-002","Cantidad":1}]}',      '2026-11-02T09:05:00', 'APLICADA',  NULL),
 ( 4, 'VENTA',        '{"IdPedido":11,"IdEnvio":11,"NumeroGuia":"EL261102000011","IdAlmacen":1,"Lineas":[{"IdElectrodomestico":18,"Sku":"PAN-TEC-002","Cantidad":1}]}', '2026-11-02T12:30:00', 'REVERTIDA', '2026-11-02T12:45:00'),
 ( 5, 'VENTA',        '{"IdPedido":7,"IdEnvio":7,"NumeroGuia":"EL261103000007","IdAlmacen":2,"Lineas":[{"IdElectrodomestico":9,"Sku":"COC-CUL-001","Cantidad":1},{"IdElectrodomestico":22,"Sku":"PEQ-CUL-002","Cantidad":1}]}', '2026-11-03T10:10:00', 'APLICADA', NULL),
 ( 6, 'VENTA',        '{"IdPedido":8,"IdEnvio":8,"NumeroGuia":"EL261103000008","IdAlmacen":2,"Lineas":[{"IdElectrodomestico":14,"Sku":"CLI-BRI-002","Cantidad":1}]}',      '2026-11-03T11:45:00', 'APLICADA',  NULL),
 ( 7, 'REASIGNACION', '{"IdEnvio":8,"IdAsignacionAnterior":5,"IdAsignacionNueva":6,"IdVehiculoAnterior":4,"IdVehiculoNuevo":3}',                                         '2026-11-04T08:30:00', 'APLICADA',  NULL),
 ( 8, 'VENTA',        '{"IdPedido":1,"IdEnvio":1,"NumeroGuia":"EL261104000001","IdAlmacen":1,"Lineas":[{"IdElectrodomestico":11,"Sku":"COC-CUL-003","Cantidad":1},{"IdElectrodomestico":21,"Sku":"PEQ-CUL-001","Cantidad":1}]}', '2026-11-04T09:20:00', 'APLICADA', NULL),
 ( 9, 'VENTA',        '{"IdPedido":2,"IdEnvio":2,"NumeroGuia":"EL261104000002","IdAlmacen":1,"Lineas":[{"IdElectrodomestico":5,"Sku":"LAV-BRI-001","Cantidad":1}]}',      '2026-11-04T13:00:00', 'APLICADA',  NULL),
 (10, 'VENTA',        '{"IdPedido":3,"IdEnvio":3,"NumeroGuia":"EL261104000003","IdAlmacen":1,"Lineas":[{"IdElectrodomestico":1,"Sku":"REF-NOR-001","Cantidad":1},{"IdElectrodomestico":16,"Sku":"CLI-TEC-004","Cantidad":2}]}', '2026-11-04T16:35:00', 'APLICADA', NULL),
 (11, 'VENTA',        '{"IdPedido":4,"IdEnvio":4,"NumeroGuia":"EL261105000004","IdAlmacen":2,"Lineas":[{"IdElectrodomestico":19,"Sku":"PAN-HOG-003","Cantidad":1}]}',     '2026-11-05T09:50:00', 'APLICADA',  NULL),
 (12, 'VENTA',        '{"IdPedido":5,"IdEnvio":5,"NumeroGuia":"EL261105000005","IdAlmacen":2,"Lineas":[{"IdElectrodomestico":13,"Sku":"CLI-BRI-001","Cantidad":1}]}',     '2026-11-05T11:15:00', 'APLICADA',  NULL),
 (13, 'VENTA',        '{"IdPedido":6,"IdEnvio":6,"NumeroGuia":"EL261105000006","IdAlmacen":2,"Lineas":[{"IdElectrodomestico":17,"Sku":"PAN-TEC-001","Cantidad":1}]}',     '2026-11-05T12:05:00', 'APLICADA',  NULL),
 (14, 'DEVOLUCION',   '{"IdPedido":12,"IdEnvio":12,"IdAlmacen":3,"Lineas":[{"IdElectrodomestico":20,"Sku":"PAN-FRE-004","Cantidad":1}]}',                                '2026-11-05T13:30:00', 'APLICADA',  NULL);
