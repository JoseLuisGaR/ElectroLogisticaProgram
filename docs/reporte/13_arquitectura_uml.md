<!-- Ruta: docs/reporte/13_arquitectura_uml.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 2 (se actualiza en la Fase 7) -->

## Arquitectura y diseño orientado a objetos

### Estilo arquitectónico

ElectroLogística sigue una arquitectura en capas con una **biblioteca de clases compartida** (Sommerville, 2016). La solución `ElectroLogistica.sln` tiene cuatro proyectos (Tabla 23). Toda la lógica que se evalúa vive en `Electro.Core`; la ventana y la consola son dos interfaces delgadas sobre los mismos servicios, que cumplen así la regla 1 de la guía.

**Tabla 23**  
*Proyectos de la solución*

| Proyecto | Marco | Responsabilidad | Restricción verificable |
|---|---|---|---|
| `Electro.Core` | `net10.0` | Dominio, estructuras de datos, algoritmos, DAO de SQLite y servicios | Sin colecciones de `System.Collections*` (salvo `IEnumerable<T>`) ni LINQ; `ImplicitUsings` desactivado |
| `Electro.App` | `net10.0-windows` (WinForms) | Ventas, inventario, despacho y rutas | No referencia `Microsoft.Data.Sqlite`: Core la declara con `PrivateAssets="compile"`, de modo que App no puede compilar SQL |
| `Electro.Consola` | `net10.0` | Escenarios de prueba, datos aleatorios con semilla, benchmarks y CSV | Llama a los mismos métodos de Core que la ventana |
| `Electro.Tests` | `net10.0` (xUnit) | Pruebas unitarias por fase, de integración, de datos y de casos límite | Usa colecciones nativas solo para verificar resultados |

La Figura 3 resume los componentes. La versión completa, con la secuencia de escritura y la carga al iniciar, está en `docs/diagramas/arquitectura.md`.

**Figura 3**  
*Componentes y dependencias*

```mermaid
flowchart LR
    APP["Electro.App"] --> SRV["Core.Servicios<br/>SistemaElectro"]
    CON["Electro.Consola"] --> SRV
    SRV --> ALG["Estructuras y algoritmos"]
    SRV --> DAT["Core.Datos (DAO)"]
    DAT --> DB[("SQLite")]
    ALG --> CTR["Core.Contratos"]
```

### Decisiones de diseño

**Tabla 24**  
*Decisiones de arquitectura y su justificación*

| Decisión | Alternativa descartada | Justificación |
|---|---|---|
| SQLite es la fuente de verdad: primero BEGIN → SQL → COMMIT y después la memoria, centralizado en `EjecutorTransaccional` | Actualizar memoria y base por separado | Una sola implementación de la regla 2: imposible olvidar un ROLLBACK o actualizar la memoria antes del COMMIT |
| `SistemaElectro` como raíz de composición y fachada | Que la UI cree DAO y estructuras | La UI solo ve servicios (ley de Deméter); las dependencias se inyectan por constructor y se prueban con bases temporales |
| Pestañas y escenarios descubiertos por reflexión (`IPestanaModulo`, `IEscenarioConsola`) | Un menú central que cada integrante edita | Principio abierto/cerrado: cada perfil agrega su archivo sin modificar los de otros, y los commits quedan separados por dueño |
| Interfaces abstractas en `Contratos` (Fase 2) antes de implementar | Implementar primero y extraer interfaces después | Las Fases 3–6 se desarrollan en paralelo contra firmas fijas; los algoritmos dependen de abstracciones (inversión de dependencias) |
| Dinero en `decimal` y centavos `INTEGER` en SQLite | `REAL` | Exactitud: 0.1 + 0.2 ≠ 0.3 en punto flotante |
| Tablas `STRICT` y restricciones con nombre | Tipado dinámico de SQLite | Los errores de tipo se detectan en la base; los mensajes de violación identifican la regla (por ejemplo, `ck_inventario_stock`) |
| Conexiones sin pool | Pool por omisión | `Dispose` cierra el archivo de verdad: se puede verificar que no quedan conexiones abiertas (regla 8) y simular cierres abruptos |
| IDs del grafo mapeados a índices densos con el ABB | Diccionario | La guía prohíbe colecciones nativas y tablas hash; el ABB construido balanceado da O(log V) |

### Principios SOLID aplicados

**Tabla 25**  
*Correspondencia de SOLID con el código*

| Principio | Aplicación |
|---|---|
| Responsabilidad única | `FabricaConexiones` solo abre conexiones; `EjecutorTransaccional` solo delimita transacciones; `ConversorValores` solo convierte tipos; cada DAO atiende una agregación |
| Abierto/cerrado | Nuevas pestañas y escenarios se agregan sin modificar `FormPrincipal` ni `MenuPrincipal`; nuevos criterios de orden se agregan con un `IComparador<T>` |
| Sustitución de Liskov | `ColaCircular<T>` y `ListaEnlazadaCola<T>` son intercambiables detrás de `IBufferPedidos<T>`; el contrato documenta la diferencia (`Encolar` devuelve `false` si está lleno) |
| Segregación de interfaces | Contratos pequeños (`IPila`, `IColaPrioridad`, `IBufferPedidos`, `IArbolBusqueda`, `IOrdenador`) en lugar de una interfaz de colección general |
| Inversión de dependencias | Los servicios reciben `IFabricaConexiones` y contratos DAO; el montículo, el ABB y los ordenamientos reciben un `IComparador<T>` |

### Tipos abstractos de datos del dominio

Los TDA de la red logística (A) están **enlazados por referencias**, que es la memoria dinámica que pide la regla 8:

- `NodoDistribucion` es a la vez el vértice del grafo y la cabeza de su lista de adyacencia (`PrimeraSalida`).
- `AristaVial` es el nodo de esa lista (`Siguiente`) y guarda costo y estado actuales.
- `FlotaVehicular` es una lista simplemente enlazada de `Vehiculo` con referencias a cabeza y cola, así que agregar al final cuesta O(1). Al quitar un vehículo se rompe su enlace para que el recolector pueda liberarlo.

Los TDA de ventas (B) son `Electrodomestico`, `Cliente`, `Pedido` con sus `LineaPedido` (en un arreglo que crece a mano), `ResumenPedido` (vista ligera para la cola y el ordenamiento), `Paquete` (envío físico con guía, peso y volumen) y `SolicitudVenta` (carrito no confirmado, que es lo que entra al buffer de recepción).

### Diagramas UML

El diagrama de casos de uso está en `docs/diagramas/casos_uso.md` y los diagramas de clases en `docs/diagramas/clases.md`. Estos últimos se dividen en tres vistas: contratos y estructuras, dominio, y datos y fachada. Los nombres coinciden con los del contrato técnico y con el código fuente; la versión final se revisa en la Fase 7 contra el código entregado.
