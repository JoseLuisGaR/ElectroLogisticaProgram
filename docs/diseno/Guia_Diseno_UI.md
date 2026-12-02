<!-- Ruta: docs/diseno/Guia_Diseno_UI.md · Responsable: A (Stephanny Elizabeth Torres Romo) -->

# Guía de diseño de la interfaz (Electro.App)

**Objetivo:** que la aplicación de ventana se vea profesional sin perder nada de lo que ya hacía. La regla del equipo fue **«ni bonito a costa de lo funcional, ni funcional a costa de lo feo»**. Cada cambio visual debía responder a una regla de usabilidad o accesibilidad, y ningún cambio podía quitar una función ni esconder información.

## 1. Reglas de referencia

| Fuente | Qué se tomó |
|---|---|
| Las 10 heurísticas de usabilidad de Jakob Nielsen (Nielsen Norman Group) | Visibilidad del estado, control y libertad, consistencia, prevención de errores, reconocer antes que recordar, eficiencia, diseño minimalista, mensajes de error útiles y ayuda contextual |
| Guía de diseño de aplicaciones de Windows (Microsoft Learn): tipografía y fundamentos de contenido | Una sola familia tipográfica (Segoe UI), jerarquía con título, subtítulo y cuerpo, espaciado constante para agrupar |
| WCAG 2.2 nivel AA (W3C) | Contraste de texto ≥ 4.5:1 (1.4.3), contraste de componentes ≥ 3:1 (1.4.11), foco visible (2.4.7) y el color nunca como única señal (1.4.1) |

## 2. Sistema visual (`src/Electro.App/Diseno/`)

Todo el estilo vive en un solo lugar, `Tema.cs`, y las pestañas lo consumen. Así ninguna pestaña inventa sus propios colores ni tamaños (consistencia).

| Elemento | Decisión | Por qué |
|---|---|---|
| Tipografía | Segoe UI 10 pt para el cuerpo, Semibold 11.5 pt para los títulos de sección, 16 pt para el nombre de la app; Consolas 10 pt para trazas y hojas de ruta | Es la fuente nativa de Windows; la jerarquía sale del tamaño y el peso, no de mezclar fuentes. La monoespaciada mantiene alineadas las columnas de las salidas de texto |
| Espaciado | Múltiplos de 4 px (4, 8, 16, 24) | Los elementos relacionados quedan juntos y los grupos se separan con más aire |
| Tarjetas | Superficie blanca con borde tenue sobre un fondo gris claro, con título y una línea de descripción | Sustituyen a los `GroupBox` del sistema: cada tarjeta es una tarea y su descripción dice para qué sirve |
| Botones | Tres variantes: **primario** (relleno azul, una sola acción principal por bloque), **secundario** (blanco con contorno) y **peligro** (texto y contorno rojos para cancelar o dar de baja). Alto mínimo de 34 px | La acción más importante se reconoce de un vistazo y las destructivas no se confunden con las demás |
| Tablas | Sin bordes 3D, encabezado diferenciado, filas alternas, separadores horizontales, cifras alineadas a la derecha y ancho mínimo por contenido | Las cifras se comparan por columna; ningún código ni encabezado se corta con «…» (solo el texto libre, como los nombres) |
| Cabecera y navegación | Banda azul marino con el nombre de la app, el archivo de base de datos y la navegación por secciones con una barra de acento en la sección activa | Siempre se sabe dónde se está (visibilidad del estado) |
| Franja de avisos | Verde para éxito, azul para información y rojo para error, siempre con icono y texto. Los avisos de éxito se ocultan solos a los 8 s; los de error permanecen hasta cerrarlos y suenan | Confirma cada operación sin la interrupción de una ventana emergente; un error no pasa desapercibido |

### Contraste medido (WCAG 2.2 AA)

Las razones se calcularon con la fórmula de luminancia relativa de WCAG.

| Combinación | Razón | Requisito |
|---|---:|---|
| Texto principal sobre blanco | 14.76:1 | ≥ 4.5:1 ✔ |
| Texto secundario sobre blanco / sobre el fondo | 5.77:1 / 5.28:1 | ≥ 4.5:1 ✔ |
| Texto blanco sobre botón primario / al pasar el puntero | 6.67:1 / 9.11:1 | ≥ 4.5:1 ✔ |
| Texto rojo de peligro sobre blanco / sobre el aviso de error | 6.57:1 / 5.75:1 | ≥ 4.5:1 ✔ |
| Texto del aviso de éxito / de información | 6.32:1 / 6.87:1 | ≥ 4.5:1 ✔ |
| Texto de la cabecera (blanco / atenuado) | 15.28:1 / 10.36:1 | ≥ 4.5:1 ✔ |
| Barra de la sección activa sobre la cabecera | 6.42:1 | ≥ 3:1 ✔ |
| Contorno de botones secundarios sobre blanco | 3.21:1 | ≥ 3:1 ✔ |

## 3. Heurísticas aplicadas en cada pantalla

| Heurística (Nielsen) | Cambio concreto |
|---|---|
| 1. Visibilidad del estado del sistema | Carrito con importe por renglón, piezas y total estimado; franja de avisos con folio, guía y total tras cada venta; columna **Ocupación** de cada vehículo; la barra de estado indica cuándo se actualizó cada sección |
| 2. Coincidencia con el mundo real | Etiquetas en el lenguaje del negocio («Tipo de entrega», «Almacén de origen», «Pedido»); los tramos dicen «Abierto» o «Cerrado» |
| 3. Control y libertad | **Corregido un error de diseño:** antes, cerrar la ventana del motivo de cancelación cancelaba el pedido de todos modos con el motivo predeterminado. Ahora todos los diálogos tienen **Cancelar** (o Esc) y no hacen nada al cancelar. Se agregó «Quitar renglón» al carrito |
| 4. Consistencia y estándares | Un único tema; botones de diálogo en el orden de Windows (Cancelar a la izquierda de la acción principal, Enter acepta y Esc cancela) |
| 5. Prevención de errores | «Registrar venta», «Vaciar» y «Quitar» se desactivan con el carrito vacío. «Cerrar tramo» solo se activa con un tramo abierto y «Abrir tramo» con uno cerrado. El precio se captura con un control numérico con límites, y el filtro valida que el mínimo no supere al máximo. La baja de un producto pide confirmación, con «No» como opción predeterminada |
| 6. Reconocer antes que recordar | El alta de producto pasó de una cadena con nueve campos separados por punto y coma a un **formulario con un campo por dato**, con listas de marcas, categorías y almacenes. Los campos de SKU sugieren los códigos existentes mientras se escribe. Al seleccionar una fila del catálogo aparece su detalle con existencias |
| 7. Flexibilidad y eficiencia | Enter agrega el renglón o ejecuta la búsqueda; atajos Alt en los botones (la letra subrayada); Ctrl+1…5 cambia de sección; F5 actualiza; F1 o Ctrl+K abre el asistente (ver `docs/asistente/Guia_Asistente.md`) |
| 8. Diseño estético y minimalista | La cabecera muestra solo el nombre del archivo de base de datos (la ruta completa queda en la descripción emergente y en la pestaña Estado); en Despacho se fusionó la tarjeta «Entregas», casi vacía, con la de vehículos |
| 9. Reconocer y recuperarse de errores | Los errores dicen qué pasó y qué hacer («Seleccione un producto del catálogo», «La venta no se registró: …»); la urgencia 5 y los tramos cerrados se resaltan en rojo **además** del número o la palabra |
| 10. Ayuda y documentación | Descripción breve bajo el título de cada tarjeta y descripciones emergentes en los botones que explican qué hacen (por ejemplo, que la cancelación se puede deshacer desde Despacho) |

### Accesibilidad y teclado

- **Foco visible:** los botones engrosan su contorno a 2 px al recibir el foco, y los de navegación dibujan un rectángulo punteado.
- **Navegación accesible:** los botones de navegación son `Button` reales: se alcanzan con Tab y se activan con Enter o Espacio.
- **Lectores de pantalla:** la franja de avisos expone su mensaje como nombre accesible.
- **Pantallas con escalado:** la aplicación usa `PerMonitorV2` para verse nítida en monitores con escalado de 125 % o 150 %.

## 4. Lo que se cuidó para no perder funcionalidad

- **Todas las operaciones se conservan:** venta, cancelación, devolución, historial, asignación FFD, reasignación, entregas, deshacer, búsquedas en el ABB, filtros en SQLite, recorridos, alta, cambio de precio, baja, Dijkstra con traza, planificación y ruteo dinámico.
- **Detalles largos en ventana aparte:** el detalle de una asignación por lote y el historial de un pedido siguen en una ventana propia, porque son listas largas que no caben en una línea de aviso.
- **Ninguna lógica nueva en la interfaz:** la carpeta `Diseno/` no usa nada de `Electro.Core`, y la prueba `ArquitecturaTests.App_SoloDeclaraVentanasPestanasYSuPuntoDeEntrada` lo verifica.
- **Recorrido por defecto:** el recorrido del ABB se actualiza al elegirlo en la lista, sin el botón extra «Recorrer ABB».

## 5. Antes y después

Las capturas están en `docs/diseno/capturas/` (ventana de 1280 × 800 sobre la base del DML):

| Pantalla | Antes | Después |
|---|---|---|
| Ventas | `antes_0_Ventas.png` | `despues_0_Ventas.png`, `despues_5_VentasCarrito.png` |
| Despacho | `antes_1_Despacho.png` | `despues_1_Despacho.png` |
| Inventario | `antes_2_Inventario.png` | `despues_2_Inventario.png` |
| Rutas | `antes_3_Rutas.png` | `despues_3_Rutas.png`, `despues_6_RutasError.png`, `despues_7_RutasCamino.png` |
| Estado | `antes_4_Estado.png` | `despues_4_Estado.png` |
| Diálogos | — | `despues_8_DialogoAlta.png`, `despues_9_DialogoPrecio.png`, `despues_10_DialogoMotivo.png` |

## Referencias

Microsoft. (s. f.). *Typography in Windows apps*. Microsoft Learn. https://learn.microsoft.com/windows/apps/design/style/typography

Microsoft. (s. f.). *Content design basics for Windows apps*. Microsoft Learn. https://learn.microsoft.com/windows/uwp/layout/content-basics

Nielsen, J. (s. f.). *10 usability heuristics for user interface design*. Nielsen Norman Group. https://www.nngroup.com/articles/ten-usability-heuristics/

W3C. (2023). *Web Content Accessibility Guidelines (WCAG) 2.2*. https://www.w3.org/TR/WCAG22/

W3C. (s. f.). *Understanding SC 1.4.3: Contrast (Minimum)*. https://www.w3.org/WAI/WCAG21/Understanding/contrast-minimum.html

WebAIM. (s. f.). *Contrast and color accessibility*. https://webaim.org/articles/contrast/
