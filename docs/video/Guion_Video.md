<!-- Ruta: docs/video/Guion_Video.md · Responsable: C (José Luis García Robinson) -->

# Guion del video: ElectroLogística

**Duración objetivo:** 18 minutos, con margen de 15 a 20.
**Formato:** grabación de pantalla a 1080p, con la cámara web del expositor de turno en la **esquina inferior derecha**, a unos 20–25 % del ancho.
**Publicación:** YouTube, **público** o **no listado** con acceso libre (nunca «privado»).

## Reparto

Los tres integrantes exponen **teoría, base de datos, gestión del proyecto y ejecución del código**:

| Integrante | Teoría | Base de datos | Gestión | Ejecución en vivo |
|---|---|---|---|---|
| A · Stephanny Elizabeth Torres Romo | Grafo, Dijkstra, vecino más cercano, ruteo dinámico, FFD | Persistencia del ruteo: tramos y `ruta_paradas` | Viabilidad y costo/beneficio | Pestaña Rutas: cerrar tramo y ruta nueva; benchmarks y gráficas |
| B · Bárbara Sofía Pérez Romo | Buffers, montículo, pila de deshacer, ABB, QuickSort 3 vías | Bitácora y pila persistente; ABB cargado desde `ORDER BY sku` | Requerimientos, casos de uso y plan de pruebas | Despacho y deshacer tras reabrir; Inventario y ABB; `dotnet test` |
| C · José Luis García Robinson | MergeSort; transacciones y atomicidad | Esquema, restricciones, DAO transaccional, recuperación y respaldo | Riesgos y Gantt | Ventas con y sin stock; prueba de recuperación; respaldo |

## Escaleta

| Tiempo | Bloque | Expone | Qué se dice (puntos clave) | Qué se ve en pantalla |
|---|---|---|---|---|
| 0:00–0:45 | Presentación | C | Equipo, materias, objetivo: venta, almacén, despacho y rutas con SQLite como fuente de verdad | Portada del reporte; los tres en cámara por turno (5 s cada uno) |
| 0:45–2:15 | Gestión I: viabilidad y costos | A | Cuatro viabilidades; supuestos en MXN; inversión de $51,600; recuperación en 6.1 meses; B/C 3.89; sensibilidad | Sección de viabilidad: Tablas 3, 5, 7 y 8 |
| 2:15–3:30 | Gestión II: riesgos y Gantt | C | Matriz P × I con riesgo inherente y residual (R-08 stock, R-10 envíos); Gantt de 7 fases con dependencias y ruta crítica | Mapa de calor y Gantt en Mermaid |
| 3:30–4:30 | Requerimientos y casos de uso | B | RF y RNF con trazabilidad a clases y pruebas; casos de uso de despacho, almacén y paquetería | Tabla de RF y diagrama de casos de uso |
| 4:30–5:30 | Arquitectura | A | Cuatro proyectos; una sola lógica para dos interfaces; App sin SQL (`PrivateAssets`); regla COMMIT → memoria | Diagrama de arquitectura y secuencia de escritura; `ArquitecturaTests` en verde |
| 5:30–7:00 | Base de datos | C | 16 tablas STRICT, 3FN, CHECK y FK con nombre, índices y vistas; precio histórico; `EjecutorTransaccional`; ROLLBACK | Diagrama E-R, `DDL.sql` (`ck_inventario_stock`), `EjecutorTransaccional.cs` |
| 7:00–8:15 | Ventas en vivo | C | Venta válida: stock, folio, guía, cola. Venta sin stock: se rechaza y nada cambia | App, pestaña Ventas: carrito → registrar; luego REF-HOG-003 en Sucursal Centro → mensaje |
| 8:15–9:45 | Estructuras lineales y despacho | B | Cola circular vs. lista enlazada (cruce en n ≈ c/4); montículo con posición guardada (eliminar en O(log n)); prioridad = urgencia × 10 + tipo | Consola `--buffers`; `MonticuloBinario.cs` (Subir/Bajar); pestaña Despacho con la cola por puntaje |
| 9:45–10:45 | Deshacer persistente | B | Bitácora en SQLite, operación inversa en su propia transacción y pop solo tras el COMMIT; funciona tras reabrir | Cancelar un pedido → cerrar la app → reabrir → Deshacer → el pedido vuelve a la cola |
| 10:45–11:45 | FFD | A | Bin packing NP-difícil; orden por volumen; doble capacidad; agrupado por almacén; cota 11/9 OPT + 6/9 | Pestaña Despacho: «Asignar lote» y carga de vehículos antes y después |
| 11:45–13:00 | ABB | B | Construcción central recursiva (altura 5 para 24 SKU); eliminación con dos hijos; recorridos iterativos; por qué un ABB si SQLite usa árboles B | Traza del ABB en la consola (`--catalogo`); pestaña Inventario: buscar SKU, dar de baja la raíz |
| 13:00–14:45 | Grafo, Dijkstra y ruteo dinámico | A | Lista de adyacencia; inserción perezosa; reconstrucción recursiva; DOM-09 inalcanzable; criterio exacto de rutas afectadas | Pestaña Rutas: traza ALM-NTE → DOM-05; planificar CLM-201 (DOM-09 inalcanzable); abrir tramo 41 → ruta nueva; cerrar tramo 3 → solo CLM-101 se recalcula |
| 14:45–16:00 | Ordenamiento y rendimiento | B → A | B: QuickSort con mediana de tres y 3 vías (urgencia con claves repetidas). A: banco en Release y gráficas teóricas vs. empíricas; ABB vs. secuencial | `QuickSort3Vias.cs`; gráficas de `resultados/graficas/` |
| 16:00–17:00 | Memoria y recuperación | C → A | C: matar el proceso a mitad de la transacción → SQLite revierte. A: nodos liberados con `WeakReference`; instantáneas del montón; `SqliteConnection` = 0 | `RecuperacionTransaccionTests` en verde; captura de las herramientas de diagnóstico |
| 17:00–17:40 | Pruebas | B | 353 casos por fase: unitarias, de datos, de integración, casos límite y recuperación | `dotnet test` o el Explorador de pruebas con el total |
| 17:40–18:30 | Cierre | Los tres | Una conclusión personal de cada uno (20 s) y el enlace al repositorio | Cada integrante en cámara; diapositiva final con nombres y matrículas |

## Preparación de la demostración

1. Restaurar una base limpia antes de grabar: `dotnet run --project src/Electro.Consola -- --crear-bd --forzar`.
2. Compilar en Release para los benchmarks y tener ya generados los CSV y PNG: correr los benchmarks puede tardar varios minutos.
3. Ensayar el recorrido de la app en este orden: Ventas → Despacho (asignar lote) → Rutas (planificar CLM-101 y CLM-201, abrir el tramo 41, cerrar el tramo 3) → Inventario → Deshacer tras reabrir.
4. Fuente del editor a 16 pt o más y zoom de la consola al 125 %; ocultar notificaciones del sistema; cerrar programas con datos personales.
5. Configurar OBS Studio u otro grabador: lienzo de 1920×1080, 30 fps; fuente de cámara en la esquina inferior derecha sin tapar código; audio a −12 dB con supresión de ruido.

## Lista de comprobación antes de publicar

- [ ] Duración entre 15 y 20 minutos; ningún bloque excede su tiempo por más de 30 s.
- [ ] Resolución 1080p verificada en la vista previa de YouTube (calidad 1080p disponible tras el procesamiento).
- [ ] La cámara del expositor de turno aparece en la esquina inferior derecha en **todo** el video y cambia al cambiar de expositor.
- [ ] Los tres integrantes explican teoría, base de datos, gestión y ejecución (revisar contra la tabla de reparto).
- [ ] Se ven en ejecución: venta y falta de stock, deshacer tras reabrir, FFD, ABB, Dijkstra con traza, ruteo dinámico, pruebas en verde y recuperación.
- [ ] El código se lee en pantalla (no hay texto borroso ni diminuto).
- [ ] Audio claro, sin ruido de fondo ni cortes.
- [ ] No aparecen contraseñas, correos personales ni datos privados en pantalla.
- [ ] Visibilidad: **Público** o **No listado** (no «Privado»); probar el enlace en una ventana de incógnito.
- [ ] Título: «ElectroLogística · Proyecto integrador AED-1026 e Ingeniería de Software · Instituto Tecnológico de Monclova»; la descripción incluye los integrantes, el docente y el enlace al repositorio.
- [ ] Enlace del video agregado al README y entregado en la plataforma del curso.
