<!-- Ruta: README.md · Responsable: B (Bárbara Sofía Montalvo Ontiveros) -->

# ElectroLogística

Aplicación de venta de electrodomésticos con gestión de inventario por almacén, despacho priorizado, asignación de carga a vehículos y ruteo dinámico, con **SQLite como fuente de verdad** y estructuras de datos implementadas desde cero en C#.

Proyecto integrador de **Estructura de Datos (AED-1026)** e **Ingeniería de Software** · Instituto Tecnológico de Monclova · Ingeniería en Informática · 3.er semestre · Docente: Rubén Riojas.

| Perfil | Integrante | Enfoque |
|---|---|---|
| A | Stephanny Elizabeth Torres Romo | Arquitectura, grafos y rendimiento |
| B | Bárbara Sofía Montalvo Ontiveros | Despacho, estructuras lineales, ABB y QA |
| C | José Luis García Robinson | Persistencia SQLite y gestión |

---

## Requerimientos

| Componente | Versión | Nota |
|---|---|---|
| .NET SDK | 10.0 (LTS) | `dotnet --list-sdks` debe mostrar 10.0.x |
| Sistema operativo | Windows 10/11 para la app de ventana | `Electro.App` es Windows Forms (`net10.0-windows`) y **solo compila y se ejecuta en Windows**; Core, Consola y Tests (`net10.0`) también funcionan en Linux y macOS |
| Visual Studio (opcional) | 2022 o posterior | Carga de trabajo «Desarrollo de escritorio de .NET» |
| Python (opcional) | 3.10 o posterior + matplotlib | Solo para generar las gráficas de los benchmarks |
| Git | 2.x | Repositorio, ramas y pull requests |

Paquetes NuGet (se restauran solos): `Microsoft.Data.Sqlite` 10.0.15, `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4 y `Microsoft.NET.Test.Sdk` 17.14.1.

**Requerimientos funcionales y no funcionales:** `docs/reporte/11_requerimientos_casos_uso.md` (RF-01 a RF-26 y RNF-01 a RNF-15, con trazabilidad a clases y pruebas).

## Arquitectura

Cuatro proyectos; toda la lógica evaluable vive en `Electro.Core`, y la ventana y la consola son dos interfaces delgadas sobre los **mismos** servicios.

```mermaid
flowchart LR
    APP["Electro.App<br/>WinForms"] --> SRV
    CON["Electro.Consola<br/>escenarios y benchmarks"] --> SRV
    TST["Electro.Tests<br/>xUnit"] --> CORE
    subgraph CORE["Electro.Core"]
        SRV["Servicios<br/>SistemaElectro"] --> EST["Estructuras y algoritmos<br/>pila · montículo · ABB · grafo · Dijkstra · FFD · QuickSort · MergeSort"]
        SRV --> DAT["Datos<br/>DAO transaccionales · CargadorMemoria · Respaldo"]
    end
    DAT --> DB[("SQLite<br/>datos/electro.db")]
```

- **Regla de oro:** toda escritura sigue `BEGIN → SQL → COMMIT → memoria`. Si algo falla hay ROLLBACK y la memoria no se toca.
- **Al iniciar** se reconstruyen desde SQLite el ABB de SKU, el ABB de guías, la cola de despacho, la pila de deshacer, la flota, el grafo y las rutas activas.
- **Restricciones de implementación:** `Electro.Core` no usa colecciones de .NET (`List<T>`, `Dictionary`, …) ni LINQ. `Electro.App` no puede compilar contra SQLite. Las verifica `ArquitecturaTests`.
- **Diagramas:** `docs/diagramas/` (arquitectura, clases, casos de uso, E-R y Gantt). El contrato técnico, con todos los nombres, está en `docs/00-Contrato.md`.

## Esquema SQLite

16 tablas `STRICT`, 21 índices con nombre y 4 vistas. Las restricciones CHECK y FK tienen nombre (`ck_…`, `fk_…`) y la integridad referencial se activa en cada conexión.

| Área | Tablas |
|---|---|
| Red logística | `nodos_red`, `almacenes`, `tramos` |
| Catálogo e inventario | `electrodomesticos`, `historial_precios`, `inventario` |
| Ventas | `clientes`, `pedidos`, `detalle_pedido`, `historial_estados_pedido` |
| Envíos y flota | `envios`, `vehiculos`, `asignaciones_envio`, `rutas`, `ruta_paradas` |
| Auditoría | `bitacora_operaciones`, la pila de deshacer persistente |

Scripts: `sql/DDL.sql`, `sql/DML.sql` (datos ficticios coherentes) y `sql/ESQUEMA_FINAL.sql`. Diccionario de datos: `docs/esquema/Esquema_SQLite.md`. La base entregable `datos/electro.db` está versionada en el repositorio.

## Compilar y probar

```powershell
git clone https://github.com/<usuario>/ElectroLogistica.git
```

```powershell
cd ElectroLogistica
```

```powershell
dotnet build ElectroLogistica.sln
```

```powershell
dotnet test ElectroLogistica.sln
```

La suite tiene 437 casos: unitarias por fase, de datos, de integración, de recuperación, de arquitectura y de memoria. El plan de pruebas está en `docs/reporte/15_plan_pruebas_resultados.md`.

> **Ruta corta.** Clone el repositorio en una carpeta de ruta corta (por ejemplo `C:\Proyectos\ElectroLogistica`). Los binarios nativos de SQLite crean rutas profundas dentro de `bin\` y Windows limita las rutas a 260 caracteres.
>
> **Smart App Control.** Si Windows tiene activado Smart App Control, puede bloquear de forma intermitente ensamblados recién compilados (error «Una directiva de Control de aplicaciones bloqueó este archivo»). Volver a compilar suele bastar. La decisión sobre esa protección es de la persona dueña del equipo.

## Ejecutar

### Aplicación de ventana (solo Windows)

```powershell
dotnet run --project src/Electro.App
```

O, en Visual Studio, establezca `Electro.App` como proyecto de inicio y pulse F5. La app abre `datos/electro.db`, y si no existe la crea con los datos de prueba. Las pestañas son:

- **Ventas:** carrito, venta, cancelación, devolución e historial de estados.
- **Despacho:** cola por prioridad, lote con First-Fit Decreasing, carga de vehículos, reasignación, entregas y pila de deshacer.
- **Inventario:** búsqueda por SKU y guía en el ABB, filtros SQL por precio, marca y categoría, recorridos del ABB, alta, cambio de precio y baja.
- **Rutas:** camino mínimo con traza de Dijkstra, hoja de ruta por vehículo, cerrar o abrir tramos, cambiar su costo, **conectar un tramo nuevo** y editar la red en la **matriz de adyacencia**, con las rutas recalculadas.
- **Capacidades:** ocupación de cada almacén (m³) y de cada camión (m³ y kg), entrada de mercancía validada contra el espacio libre y la política aplicada cuando algo ya no cabe.
- **Ordenamiento:** comparativa de QuickSort, MergeSort, HeapSort, RadixSort e InsertionSort con tabla de complejidad y gráfica en escala logarítmica.
- **Auditoría:** pila de eventos (éxitos y rechazos) del más reciente al más antiguo.
- **Estado:** filas por tabla.

Todas las tablas muestran el texto a la izquierda y los números a la derecha con decimales fijos (dinero con 2, peso con 1, volumen con 3), como en una hoja de cálculo.

El **asistente** (botón 💬 de la cabecera, F1 o Ctrl+K) es un panel lateral que explica cómo usar la aplicación y responde consultas rápidas con datos en vivo, como «¿cómo va el pedido 3?», «¿cuál es la ruta de CLM-201?», «¿cuánto tarda de ALM-NTE a DOM-05?» o «¿qué hay que reabastecer?». Es de solo lectura y funciona sin internet; los detalles están en [docs/asistente/Guia_Asistente.md](docs/asistente/Guia_Asistente.md).

Atajos: Ctrl+1…8 cambia de sección, F5 actualiza y la letra subrayada de cada botón se activa con Alt. Las confirmaciones y los errores aparecen en una franja de color bajo la cabecera. Las reglas de diseño aplicadas (heurísticas de Nielsen, guía de Windows y contraste WCAG 2.2 AA) y las capturas de antes y después están en [docs/diseno/Guia_Diseno_UI.md](docs/diseno/Guia_Diseno_UI.md).

### Consola de escenarios y benchmarks

Sin argumentos abre un menú interactivo; con un comando ejecuta ese escenario y termina. Los escenarios que escriben trabajan sobre una copia en `resultados/tmp/`, así que **no modifican** `datos/electro.db`.

```powershell
dotnet run --project src/Electro.Consola
```

```powershell
dotnet run --project src/Electro.Consola -- --ayuda
```

| Comando | Escenario |
|---|---|
| `--crear-bd [--forzar] [--sin-datos]` | Crea `datos/electro.db` desde DDL + DML |
| `--buffers` | Cola circular vs. lista enlazada (comportamiento y memoria) |
| `--ventas` | Venta, venta sin stock, cancelación y deshacer tras reabrir |
| `--ffd [lote]` | Despacho priorizado y asignación First-Fit Decreasing por almacén |
| `--catalogo` | Traza de la construcción balanceada del ABB, búsquedas, recorridos y filtros |
| `--traza-dijkstra [código]` | Traza de Dijkstra en tabla y CSV, y caminos reconstruidos |
| `--ruteo-dinamico` | Cerrar un tramo, cambiar un costo y reabrir un tramo (el mismo escenario de la ventana) |
| `--aleatorios [n] [semilla]` | Ventas aleatorias por el buffer y ordenamiento por cada criterio |
| `--bench-abb [rapido]` | ABB vs. búsqueda secuencial (10,000 / 50,000 / 100,000) |
| `--bench-orden [rapido]` | QuickSort 3 vías, MergeSort, HeapSort y RadixSort LSD (+ inserción ≤ 10,000) |
| `--red-capacidades` | Matriz de adyacencia, conectar un tramo, rechazo por capacidad de almacén y pila de auditoría |
| `--bench-sqlite [rapido]` | Carga fila por fila vs. por lote, y efecto de los índices |
| `--respaldo [destino]` | Respaldo con la API de backup y verificación de integridad |
| `--bd ruta.db` | Opción global: usar otra base |

### Benchmarks y gráficas (para el reporte)

Los benchmarks se ejecutan en **Release**, con 1 corrida de calentamiento, 5 medidas y semilla 2026:

```powershell
dotnet run -c Release --project src/Electro.Consola -- --bench-orden
```

```powershell
dotnet run -c Release --project src/Electro.Consola -- --bench-abb
```

```powershell
dotnet run -c Release --project src/Electro.Consola -- --bench-sqlite
```

```powershell
python -m pip install -r scripts/requirements.txt
```

```powershell
python scripts/graficas.py
```

Los CSV quedan en `resultados/` y las gráficas en `resultados/graficas/`. Después se pegan en las marcas `[PEGAR RESULTADO: …]` del reporte.

### Reporte en PDF

El reporte técnico (APA 7) está en `docs/reporte/` y se convierte con Pandoc. El comando completo está en `docs/reporte/00_portada.md`.

## Flujo de ramas y pull requests

- `main`: protegida; solo recibe merges de fase, etiquetados `fase-1` … `fase-7`.
- `develop`: rama de integración.
- `feature/f<N>-<perfil>-<tema>`: una rama por fase, perfil y tema, por ejemplo `feature/f5-A-dijkstra`.
- Cada PR va a `develop` y exige `dotnet build` y `dotnet test` en verde. **A revisa** los PR de B y C, y **B revisa** los de A. El revisor comenta y **el autor corrige su propio código**.

Detalle, orden de commits y mensajes: `docs/git/Flujo_Git.md`.

## Estructura del repositorio

```text
src/Electro.Core       dominio, estructuras, algoritmos, DAO y servicios
src/Electro.App        interfaz Windows Forms
src/Electro.Consola    escenarios, datos aleatorios y benchmarks
tests/Electro.Tests    pruebas xUnit por fase
sql/                   DDL, DML y esquema final
datos/electro.db       base SQLite entregable
scripts/graficas.py    gráficas de los benchmarks
docs/                  contrato, diagramas, esquema, reporte, guion del video
docs/fases/            desglose de fases por rúbrica y uso de las estructuras
resultados/            CSV, trazas y gráficas generadas
```

## Modelo de aviso de privacidad (para el comercio que adopte el sistema)

> **Aviso de privacidad simplificado.** [Nombre del comercio], con domicilio en [domicilio], es responsable del tratamiento de sus datos personales (nombre, teléfono, correo electrónico y domicilio de entrega), que se utilizarán únicamente para registrar su compra, entregar sus productos y atender devoluciones y garantías. No se transfieren a terceros salvo para cumplir obligaciones legales. Puede ejercer sus derechos de acceso, rectificación, cancelación u oposición escribiendo a [correo de contacto]. El aviso integral está disponible en [lugar o sitio].

Los datos de `sql/DML.sql` son ficticios: nombres, teléfonos (866100000x), correos (`@correo.example`) y marcas no corresponden a personas ni empresas reales.

## Licencia

Proyecto académico. Componentes de terceros: .NET y Microsoft.Data.Sqlite (MIT), SQLite (dominio público), xUnit (Apache 2.0), matplotlib (licencia de matplotlib).
