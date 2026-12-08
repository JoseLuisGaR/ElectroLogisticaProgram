<!-- Ruta: docs/diagramas/entidad_relacion.md · Responsable: C (José Luis García Robinson) · Fase 2 -->

# Modelo entidad-relación – ElectroLogística

Las 16 tablas de `sql/DDL.sql`. La cardinalidad sigue la notación pata de gallo: `||` uno y solo uno, `o{` cero o muchos, `|{` uno o muchos, `o|` cero o uno. En la columna de restricciones, PK = llave primaria, FK = llave foránea, UK = única y CK = CHECK.

```mermaid
erDiagram
    nodos_red ||--o| almacenes : "ubica"
    nodos_red ||--o{ clientes : "domicilio de"
    nodos_red ||--o{ envios : "destino de"
    nodos_red ||--o{ tramos : "origen de"
    nodos_red ||--o{ tramos : "destino de"
    nodos_red ||--o{ rutas : "origen de"
    nodos_red ||--o{ ruta_paradas : "parada en"
    almacenes ||--o{ inventario : "almacena"
    almacenes ||--o{ pedidos : "surte"
    almacenes ||--o{ vehiculos : "base de"
    electrodomesticos ||--|{ historial_precios : "tiene precios"
    electrodomesticos ||--o{ inventario : "existe en"
    electrodomesticos ||--o{ detalle_pedido : "se vende en"
    clientes ||--o{ pedidos : "realiza"
    pedidos ||--|{ detalle_pedido : "contiene"
    pedidos ||--|{ historial_estados_pedido : "registra"
    pedidos ||--|| envios : "se envía como"
    envios ||--o{ asignaciones_envio : "se asigna en"
    vehiculos ||--o{ asignaciones_envio : "recibe"
    vehiculos ||--o{ rutas : "recorre"
    rutas ||--|{ ruta_paradas : "ordena"
    rutas |o--o| rutas : "recalcula a"
    envios |o--o{ ruta_paradas : "se entrega en"

    nodos_red {
        INTEGER id_nodo PK
        TEXT codigo UK
        TEXT nombre
        TEXT tipo "CK ALMACEN_CENTRAL|CENTRO_ACOPIO|DOMICILIO"
        TEXT codigo_postal "CK 5 dígitos"
    }
    almacenes {
        INTEGER id_almacen PK
        TEXT codigo UK
        TEXT nombre
        TEXT tipo "CK CENTRAL|SUCURSAL"
        INTEGER id_nodo FK "UK"
        REAL capacidad_m3 "CK > 0"
    }
    electrodomesticos {
        INTEGER id_electrodomestico PK
        TEXT sku UK "CK 4–20, mayúsculas"
        TEXT nombre
        TEXT marca "índice"
        TEXT categoria "índice"
        REAL peso_kg "CK > 0"
        REAL volumen_m3 "CK > 0"
        INTEGER activo "CK 0|1"
        TEXT fecha_alta
    }
    historial_precios {
        INTEGER id_historial_precio PK
        INTEGER id_electrodomestico FK
        INTEGER precio_centavos "CK > 0"
        TEXT vigente_desde
        TEXT vigente_hasta "NULL = vigente; UK parcial"
    }
    inventario {
        INTEGER id_almacen PK, FK
        INTEGER id_electrodomestico PK, FK
        INTEGER stock "CK >= 0"
        INTEGER stock_minimo "CK >= 0"
    }
    clientes {
        INTEGER id_cliente PK
        TEXT nombre
        TEXT telefono "CK 10 dígitos"
        TEXT correo UK
        INTEGER id_nodo_domicilio FK
        TEXT fecha_alta
    }
    pedidos {
        INTEGER id_pedido PK
        TEXT folio UK
        INTEGER id_cliente FK "índice"
        INTEGER id_almacen_origen FK
        TEXT fecha_creacion
        TEXT estado "CK 6 estados; índice"
        INTEGER urgencia "CK 1–5"
        TEXT tipo_entrega "CK 3 tipos"
    }
    detalle_pedido {
        INTEGER id_pedido PK, FK
        INTEGER id_electrodomestico PK, FK
        INTEGER cantidad "CK > 0"
        INTEGER precio_unitario_centavos "CK > 0"
    }
    historial_estados_pedido {
        INTEGER id_historial_estado PK
        INTEGER id_pedido FK
        TEXT estado_anterior "NULL al crear"
        TEXT estado_nuevo
        TEXT fecha
        TEXT motivo
    }
    envios {
        INTEGER id_envio PK
        INTEGER id_pedido FK "UK (1:1)"
        TEXT numero_guia UK
        INTEGER id_nodo_destino FK
        TEXT estado "CK 5 estados"
        TEXT fecha_creacion
    }
    vehiculos {
        INTEGER id_vehiculo PK
        TEXT placa UK
        TEXT descripcion
        REAL capacidad_volumen_m3 "CK > 0"
        REAL capacidad_peso_kg "CK > 0"
        INTEGER id_almacen_base FK
        INTEGER activo "CK 0|1"
    }
    asignaciones_envio {
        INTEGER id_asignacion PK
        INTEGER id_envio FK "UK parcial vigente"
        INTEGER id_vehiculo FK
        TEXT fecha_asignacion
        INTEGER vigente "CK 0|1"
    }
    tramos {
        INTEGER id_tramo PK
        INTEGER id_nodo_origen FK "UK (origen, destino)"
        INTEGER id_nodo_destino FK
        REAL distancia_km "CK > 0"
        REAL costo "CK > 0"
        INTEGER habilitado "CK 0|1"
        TEXT fecha_actualizacion
    }
    rutas {
        INTEGER id_ruta PK
        INTEGER id_vehiculo FK
        INTEGER id_nodo_origen FK
        TEXT fecha_planificacion
        TEXT estado "CK 4 estados"
        REAL costo_total "CK >= 0"
        REAL distancia_total_km "CK >= 0"
        INTEGER id_ruta_anterior FK "NULL"
    }
    ruta_paradas {
        INTEGER id_parada PK
        INTEGER id_ruta FK "UK (ruta, orden)"
        INTEGER orden "CK >= 1"
        INTEGER id_nodo FK
        INTEGER id_envio FK "NULL"
        REAL distancia_km_estimada "CK >= 0"
        REAL costo_estimado "CK >= 0"
        REAL costo_acumulado "CK >= 0"
        TEXT estado_entrega "CK 4 estados"
    }
    bitacora_operaciones {
        INTEGER id_operacion PK "orden LIFO"
        TEXT tipo "CK 4 tipos"
        TEXT carga_util "CK json_valid"
        TEXT fecha
        TEXT estado "CK APLICADA|REVERTIDA"
        TEXT fecha_reversion "CK coherente con estado"
    }
```
