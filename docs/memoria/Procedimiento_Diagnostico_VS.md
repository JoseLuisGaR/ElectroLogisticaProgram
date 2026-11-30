<!-- Ruta: docs/memoria/Procedimiento_Diagnostico_VS.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 7 -->

# Verificación de memoria con las herramientas de diagnóstico de Visual Studio

**Objetivo (regla 8 de la guía):** demostrar que (1) los nodos eliminados de las estructuras no quedan referenciados y el recolector los libera, y (2) no quedan conexiones de SQLite abiertas. Las pruebas automáticas (`MemoriaTests`) ya lo comprueban con `WeakReference` + `GC.Collect()` y moviendo el archivo de la base; este procedimiento aporta la evidencia visual para el reporte.

**Requisitos:** Visual Studio 2022 o posterior, Community incluida, con la carga de trabajo «Desarrollo de escritorio de .NET». Se abre `ElectroLogistica.sln`.

## A. Nodos liberados: instantáneas del montón (heap)

1. Seleccione la configuración **Debug** y el proyecto de inicio **Electro.Consola**.
2. En *Propiedades del proyecto → Depurar → Perfiles de inicio*, ponga como argumentos de línea de comandos `--bd resultados/tmp/memoria.db`. La base se crea sola si no existe; también puede copiar antes `datos/electro.db` a esa ruta.
3. En `MenuPrincipal.Ejecutar`, coloque un punto de interrupción en la línea `string? opcion = contexto.LeerLinea();`.
4. Inicie con **F5**. Abra *Depurar → Ventanas → Mostrar herramientas de diagnóstico* (Ctrl+Alt+F2), pestaña **Uso de memoria**.
5. **Instantánea 1 (línea base):** en el primer alto, pulse **Tomar instantánea**.
6. Continúe (F5) y elija el escenario **`[abb]` Catálogo e indexación con ABB**. Construye el árbol, hace búsquedas y da de baja la raíz (eliminación con dos hijos). Al volver al punto de interrupción, ejecute en la ventana **Inmediato** `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();` y tome la **Instantánea 2**.
7. Repita con el escenario **`[ven]` Ventas, cancelación y deshacer persistente** (apila y desapila operaciones, encola y saca pedidos) y tome la **Instantánea 3** después del `GC.Collect()`.
8. Abra la Instantánea 3 con **Ver diferencias** respecto a la 1 y filtre por:
   - `NodoArbol` → el recuento debe corresponder solo a los árboles vivos del último sistema abierto, sin nodos huérfanos de los árboles anteriores (cada escenario abre su propio `SistemaElectro`, que queda inalcanzable al terminar).
   - `NodoSimple`, `ElementoDespacho`, `EntradaDijkstra`, `OperacionRegistrada` → sin crecimiento acumulado entre instantáneas comparables.
9. Seleccione un tipo y revise **Rutas a la raíz** (*Paths to Root*): un nodo eliminado no debe tener ninguna ruta a la raíz. Si la tuviera, el panel muestra quién lo retiene (por ejemplo, una casilla del arreglo no puesta en `null`).

## B. Conexiones de SQLite cerradas

1. Con la aplicación detenida en el punto de interrupción tras ejecutar varios escenarios, abra el **Explorador de soluciones** y, en la Instantánea más reciente, filtre por `SqliteConnection`. El recuento debe ser **0**: todas se crean en `using` y la fábrica no usa pool (`Pooling = false`).
2. Comprobación externa: con el depurador detenido, abra *Administrador de tareas → Rendimiento → Monitor de recursos → CPU → Identificadores asociados* y busque `memoria.db`. Solo debe aparecer mientras una operación está en curso, nunca en reposo. Alternativa: en PowerShell, `Rename-Item resultados\tmp\memoria.db memoria2.db` debe funcionar con la aplicación en pausa (Windows impide renombrar un archivo abierto).
3. *Depurar → Ventanas → Herramientas de diagnóstico → Eventos*: no deben aparecer excepciones `SqliteException` con el mensaje «database is locked».

## C. Capturas para el reporte (guardar en `docs/reporte/capturas/`)

| Archivo | Contenido |
|---|---|
| `memoria_01_instantaneas.png` | Pestaña *Uso de memoria* con las tres instantáneas y su tamaño |
| `memoria_02_diferencias_nodos.png` | Vista de diferencias filtrada por `NodoArbol` / `NodoSimple` |
| `memoria_03_rutas_raiz.png` | *Rutas a la raíz* de un tipo de nodo, sin nodos eliminados retenidos |
| `memoria_04_sqliteconnection_cero.png` | Filtro `SqliteConnection` con recuento 0 |
| `memoria_05_pruebas_memoria.png` | Explorador de pruebas con `MemoriaTests` en verde |

## D. Interpretación

En C#, la «fuga de memoria» no es memoria sin liberar, como en C, sino **objetos que siguen alcanzables** sin que se vayan a usar. Por eso cada estructura rompe sus enlaces al retirar un elemento:

- `PilaArreglo` y `ArregloDinamico` ponen `default` en la casilla liberada.
- `ColaCircular` libera la casilla del frente.
- `ListaEnlazadaCola` pone en `null` el `Siguiente` y el `Valor` del nodo que sale.
- `MonticuloBinario` libera la última casilla y deja la posición del elemento en −1.
- El ABB desliga el nodo eliminado (hijos y valor en `null`).

Las conexiones, comandos, transacciones y lectores de SQLite son recursos **no administrados** (manejadores de archivo). No basta con que el recolector los encuentre: se liberan de forma determinista con `using`.
