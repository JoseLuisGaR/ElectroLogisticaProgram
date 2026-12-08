<!-- Ruta: docs/reporte/01_resumen_ejecutivo.md · Responsable: C (José Luis García Robinson) -->

# Resumen ejecutivo

ElectroLogística es una aplicación de escritorio para comercializadoras de electrodomésticos con reparto propio. Integra venta con validación de existencias por almacén, despacho priorizado, asignación de carga a vehículos, cálculo de rutas y recálculo cuando una vialidad se cierra o cambia de costo. Se desarrolló en C# sobre .NET 10 (LTS) con cuatro proyectos: una biblioteca de clases con toda la lógica (`Electro.Core`), una ventana Windows Forms, una consola de escenarios y benchmarks, y un proyecto de pruebas xUnit. La persistencia usa SQLite mediante Microsoft.Data.Sqlite (Microsoft, s. f.-b).

**SQLite como fuente de verdad.** Cada operación se escribe primero en SQLite dentro de una transacción. Solo después del COMMIT se actualizan las estructuras en memoria, que se reconstruyen completas al iniciar. El esquema tiene 16 tablas normalizadas a 3FN, con restricciones CHECK y llaves foráneas con nombre, 21 índices y 4 vistas.

**Estructuras implementadas desde cero**, sin colecciones de .NET:

- Buffer de recepción como cola circular, comparado con una lista enlazada.
- Montículo binario con eliminación de un elemento concreto en O(log n), para la cola de despacho.
- Pila de deshacer persistente en una bitácora, que funciona después de cerrar y reabrir la aplicación.
- Dos Árboles Binarios de Búsqueda (SKU y guías), construidos balanceados desde la lista ordenada de SQLite, con altura ⌈log₂(n+1)⌉.
- Grafo dirigido con lista de adyacencia y Dijkstra con inserción perezosa y traza exportable.
- Vecino más cercano para varias paradas y un criterio exacto de ruteo dinámico que recalcula solo las rutas afectadas.
- First-Fit Decreasing para la asignación de carga, un problema NP-difícil.
- QuickSort con mediana de tres y partición en tres vías, comparado con MergeSort.

**Ingeniería de software.**

- **Estudio de viabilidad:** los cuatro tipos son favorables. La inversión estimada es de $51,600 MXN y se recupera en 6.1 meses en el caso base.
- **Riesgos:** matriz cuantitativa de 16 riesgos con mitigación.
- **Cronograma:** Gantt con dependencias del 25 de octubre al 25 de noviembre de 2026.
- **Requerimientos:** 26 funcionales y 15 no funcionales, con trazabilidad a clases y pruebas.
- **Pruebas:** 437 casos automatizados (unitarias por fase, de datos, de integración, de recuperación tras matar el proceso a mitad de una transacción, de arquitectura y de memoria), todos aprobados.

Los benchmarks con 10,000, 50,000 y 100,000 elementos y sus gráficas teóricas contra empíricas se generan con la consola y un script de Python.

*Palabras clave:* estructuras de datos, SQLite, Dijkstra, árbol binario de búsqueda, montículo binario, ruteo dinámico, C#.
