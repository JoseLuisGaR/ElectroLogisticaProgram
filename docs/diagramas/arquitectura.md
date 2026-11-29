<!-- Ruta: docs/diagramas/arquitectura.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 2 -->

# Diagramas de arquitectura – ElectroLogística

## 1. Componentes y dependencias

Las flechas indican «depende de». `Electro.App` y `Electro.Consola` comparten exactamente la misma biblioteca `Electro.Core` (regla 1 de la guía). App ni siquiera puede compilar contra SQLite, porque Core declara `Microsoft.Data.Sqlite` con `PrivateAssets="compile"`.

```mermaid
flowchart TB
    subgraph UI["Interfaces (sin lógica de negocio)"]
        APP["Electro.App<br/>Windows Forms · net10.0-windows<br/>pestañas IPestanaModulo"]
        CON["Electro.Consola<br/>net10.0 · escenarios IEscenarioConsola<br/>benchmarks y CSV"]
    end
    TST["Electro.Tests<br/>xUnit · unitarias, integración,<br/>datos y casos límite"]

    subgraph CORE["Electro.Core (net10.0) · todo el código evaluable"]
        direction TB
        SRV["Servicios<br/>SistemaElectro (fachada) · Ventas · Deshacer · Despacho<br/>Recepción · Asignación · Catálogo · Rutas"]
        subgraph LOGICA["Dominio y algoritmos"]
            DOM["Dominio<br/>Logística (A) · Ventas (B)"]
            EST["Estructuras (B)<br/>ArregloDinamico · ColaCircular · ListaEnlazadaCola<br/>PilaArreglo · MonticuloBinario · ABB"]
            ALG["Algoritmos<br/>Despacho y Caminos (B) · Grafos y FFD (A)<br/>Ordenamiento (B, C) · Rendimiento (A)"]
        end
        DAT["Datos (C)<br/>FabricaConexiones · EjecutorTransaccional<br/>DAO · CargadorMemoria · Respaldo"]
        CTR["Contratos y Común (A)<br/>IComparador · IColaPrioridad · IPila · IBufferPedidos<br/>IArbolBusqueda · IOrdenador · excepciones"]
    end
    DB[("SQLite<br/>datos/electro.db<br/>fuente de verdad")]

    APP --> SRV
    CON --> SRV
    CON --> ALG
    TST --> CORE
    TST -. "lanza --transaccion-interrumpida" .-> CON
    SRV --> DAT
    SRV --> ALG
    SRV --> EST
    ALG --> EST
    ALG --> DOM
    DAT --> DOM
    DAT --> EST
    EST --> CTR
    ALG --> CTR
    DOM --> CTR
    DAT --> DB
```

## 2. Flujo de escritura: SQLite primero, memoria después (reglas 2 y 3)

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario (App o Consola)
    participant S as ServicioVentas
    participant E as EjecutorTransaccional
    participant D as DAO (RegistroVentasDao)
    participant DB as SQLite
    participant M as Memoria (cola, ABB, pila)

    U->>S: RegistrarVenta(solicitud)
    S->>E: Ejecutar(trabajo)
    E->>DB: BEGIN IMMEDIATE
    E->>D: trabajo(conexión, transacción)
    D->>DB: INSERT pedido, detalle, envío · UPDATE inventario · INSERT historial, bitácora
    alt todo correcto
        E->>DB: COMMIT
        E-->>S: ResultadoVenta
        S->>M: Encolar pedido · insertar guía en ABB · apilar operación
        S-->>U: folio, guía y total
    else excepción (stock insuficiente, CHECK, FK…)
        E->>DB: ROLLBACK
        E-->>S: excepción
        Note over M: la memoria no se toca
        S-->>U: mensaje de error
    end
```

## 3. Carga al iniciar (regla 3)

```mermaid
flowchart LR
    DB[("SQLite")] -->|"v_catalogo ORDER BY sku"| ABB1["ABB de SKU<br/>construcción central recursiva"]
    DB -->|"v_paquetes no cancelados ORDER BY guía"| ABB2["ABB de guías"]
    DB -->|"v_pedidos_pendientes"| COLA["ColaDespacho<br/>montículo binario"]
    DB -->|"bitacora_operaciones APLICADA ORDER BY id"| PILA["PilaDeshacer"]
    DB -->|"nodos_red + tramos (costo actual, habilitado)"| GRAFO["GrafoLogistico<br/>lista de adyacencia"]
    DB -->|"vehiculos + asignaciones vigentes"| FLOTA["FlotaVehicular con su carga"]
    DB -->|"rutas activas + ruta_paradas"| RUT["RuteadorDinamico"]
```
