<!-- Ruta: docs/reporte/30_conclusiones.md · Responsable: C (José Luis García Robinson); cada integrante reescribe su conclusión individual -->

# Conclusiones

## Conclusión de equipo

El proyecto cumplió su propósito: una aplicación funcional de venta, inventario, despacho y ruteo en la que cada estructura de datos resuelve un problema concreto del negocio y no es un ejercicio aislado.

**Estructuras y problemas que resuelven:**

- El montículo binario decide qué pedido sale primero y, gracias a la posición guardada en cada elemento, permite deshacer una venta en O(log n).
- La pila de deshacer, respaldada en la bitácora de SQLite, sobrevive al cierre de la aplicación.
- El ABB construido desde la lista ordenada que entrega SQLite mantiene la altura mínima, 5 niveles para los 24 productos del catálogo de prueba.
- El grafo con Dijkstra genera las hojas de ruta.
- La comparación entre cola circular y lista enlazada mostró con números que la mejor estructura depende de qué tan lleno suele estar el buffer.

**Disciplina de persistencia.** La decisión de mayor impacto fue tratar a SQLite como la única fuente de verdad: escribir primero en una transacción y actualizar la memoria solo después del COMMIT. Concentrar esa regla en un único ejecutor transaccional evitó errores difíciles de encontrar. La prueba de recuperación lo demostró: al matar el proceso a mitad de una venta, la base no conservó ni el pedido ni el descuento de stock, y la memoria reconstruida coincidió con ella.

**El contrato técnico** de nombres y firmas fijado al inicio permitió trabajar en paralelo, y los 437 casos de prueba encontraron errores reales antes de la entrega:

- Vehículos que cargaban pedidos de otro almacén.
- Rutas recalculadas sin necesidad.
- Un contador de profundidad mal colocado.

**Heurísticas.** También aprendimos a reconocer cuándo un problema no tiene solución eficiente conocida: el empaquetado en vehículos y el orden óptimo de paradas son NP-difíciles. Elegir First-Fit Decreasing y el vecino más cercano, justificando su costo y sus garantías, fue tan importante como implementarlos.

**Pendientes y mejoras posibles:**

- Balanceo AVL para mantener el ABB tras muchas inserciones.
- Una versión multiusuario con un servidor de base de datos.
- Integración con la facturación electrónica (CFDI).

## Conclusiones individuales (borradores)

> **[BORRADOR: Stephanny Elizabeth Torres Romo (A), reescribir con su propia experiencia]**
> Diseñar la arquitectura antes de programar (interfaces abstractas, fachada `SistemaElectro` y reglas de dependencia verificadas por pruebas) hizo que el trabajo de los tres encajara sin conflictos. El reto técnico principal fue el ruteo dinámico: pasar de «recalcular todo» a un criterio exacto para decidir qué rutas dependen de un tramo exigió entender a fondo el árbol de caminos mínimos de Dijkstra. Medir con Stopwatch, con calentamiento, varias corridas y desviación estándar, me enseñó a desconfiar de una sola medición. *Agregar aquí qué fue lo más difícil para ti, qué harías distinto y qué te llevas para el siguiente semestre.*

> **[BORRADOR: Bárbara Sofía Pérez Romo (B), reescribir con su propia experiencia]**
> Implementar el montículo con la posición guardada en cada elemento me mostró por qué la complejidad depende tanto de la estructura como de cómo se localizan los datos: sin ese índice, deshacer una venta costaría O(n). En el ABB, separar la construcción recursiva balanceada de las operaciones iterativas eliminó el riesgo de desbordar la pila. Como responsable de calidad, escribir primero los casos límite (pila vacía, grafo no conexo, falta de stock) evitó errores que habrían aparecido frente al usuario. *Agregar aquí tu experiencia personal, dificultades y aprendizajes.*

> **[BORRADOR: José Luis García Robinson (C), reescribir con su propia experiencia]**
> Diseñar el esquema con restricciones con nombre y tablas STRICT hizo que la base misma rechazara los datos inválidos, en lugar de confiar solo en el código. La parte más reveladora fue la transacción: ver que, al matar el proceso, SQLite revertía por sí solo la venta incompleta. Gestionar el cronograma y los riesgos me obligó a pensar en dependencias reales entre tareas: Dijkstra no podía empezar sin el montículo. *Agregar aquí tu experiencia personal, dificultades y aprendizajes.*
