<!-- Ruta: docs/asistente/Guia_Asistente.md · Responsable: C (José Luis García Robinson) -->

# Asistente conversacional de ElectroLogística

El asistente es un panel lateral de la aplicación de ventana. Se abre desde cualquier sección con el botón **💬 Asistente** de la cabecera, con **F1** o con **Ctrl+K**. Tiene dos funciones:

1. **Guía de uso:** explica paso a paso cómo vender, despachar, usar el inventario y las rutas, deshacer y usar los atajos, y qué son la prioridad, FFD, Dijkstra, el ABB o la persistencia en SQLite.
2. **Consultas rápidas con datos en vivo:** responde al momento sobre pedidos, envíos, rutas, vehículos, inventario, ventas, costos y clientes, sin cambiar de sección ni buscar en las tablas.

Es de **solo lectura**: consulta los servicios de `Electro.Core`, pero nunca escribe en la base. Cuando la respuesta se refiere a algo que se hace en otra sección, ofrece el botón **«Abrir …»** para ir ahí. Funciona sin conexión a internet.

## 1. Qué se investigó

Se revisaron los asistentes integrados en sistemas de gestión (ERP) y logística, y guías de diseño conversacional. La tabla resume las funciones que se repiten en esos productos y cómo se incorporó cada una:

| Función habitual | Cómo está en ElectroLogística |
|---|---|
| Interpretar la intención del usuario en lenguaje natural y devolver datos vivos del sistema | Clasificador de intenciones y extractor de entidades sobre los servicios de Core |
| Estado de pedidos y seguimiento de envíos | «¿Cómo va el pedido PED-000003?», «rastrear guía EL261105000006», «¿qué envíos se han hecho?» |
| Consultas de inventario y alertas de existencias bajas | «Precio de la lavadora», «existencias de LAV-BRI-001», «¿qué hay que reabastecer?» |
| Preguntas de seguimiento dentro de la misma conversación | Contexto: tras consultar un pedido, «¿y su historial?» ya sabe de cuál se habla |
| Extraer entidades (número de artículo, estado, fechas) | Folio, número de pedido, guía, SKU, placa, códigos de nodo, tramo, estado y cliente |
| Respuestas rápidas (botones) sin impedir escribir | Sugerencias después de cada respuesta; la caja de texto siempre está disponible |
| Respuesta de respaldo con una o dos sugerencias cercanas; tras dos fallos, redirigir | «¿Quiso decir…?» con las dos intenciones más probables; al segundo fallo seguido se muestra el menú completo |
| Ayuda centrada en la tarea | Guías con pasos numerados y enlace directo a la sección |

Lo que **no** se incorporó, y por qué:

- **Escribir datos desde el chat:** registrar ventas o cerrar tramos desde el chat exigiría confirmar cada acción. Las acciones ya tienen su pantalla con validaciones y confirmación, así que el asistente se limita a llevar hasta ella.
- **Soporte multilingüe:** la aplicación entera está en español.

## 2. Cómo funciona (`src/Electro.Core/Asistente/`)

```mermaid
flowchart LR
    U["Mensaje del usuario"] --> N["NormalizadorTexto<br/>minúsculas, sin acentos ni signos"]
    N --> E["ExtractorEntidades<br/>folio, guía, SKU, placa, nodos…"]
    N --> C["ClasificadorIntenciones<br/>palabras clave ponderadas + Levenshtein"]
    E --> C
    C --> X["ContextoConversacion<br/>completa lo que falta"]
    X --> R["AsistenteElectro<br/>consulta los servicios de Core"]
    R --> P["RespuestaAsistente<br/>texto + sugerencias + sección"]
```

1. **Normalización:** «¿Cuál es la RUTA del vehículo?» queda como «cual es la ruta del vehiculo».
2. **Entidades:** los formatos fijos (folio, guía, SKU, tramo) se reconocen con expresiones regulares. Placas, códigos de nodo, clientes y nombres de producto se comparan contra los **datos vivos**, así que solo se reconoce lo que existe en la base. Los nodos se ordenan por su posición en el texto, para distinguir el origen del destino.
3. **Intención:** cada una de las 35 intenciones suma el peso de sus palabras clave presentes en el mensaje. Hay tres refuerzos:
   - **Errores de escritura:** se toleran con la distancia de Levenshtein (1 error en palabras de 5 a 7 letras y 2 desde 8). «enbios realisados» se entiende.
   - **Entidades:** las entidades detectadas suman puntos a las intenciones que las usan; una guía apunta al rastreo.
   - **Pregunta o consulta:** las frases explicativas («cómo…», «qué es…») favorecen la guía. Así «¿cómo registro una venta?» explica, mientras «¿cuánto hemos vendido?» consulta.
4. **Contexto:** si a la intención le falta un dato, se toma del último mencionado. Si el mensaje solo trae una entidad («EL261105000006», «¿y el CLM-101?»), la entidad decide la intención.
5. **Respuesta:** texto, respuestas rápidas y, si aplica, la sección relacionada.

**Costo por mensaje:** O(I · K · P) para clasificar (I intenciones, K claves, P palabras, todas pequeñas), más el costo de la consulta. Por ejemplo, un camino entre nodos ejecuta Dijkstra en O(E log V). Las estructuras son las propias del proyecto (`ArregloDinamico`, ABB, grafo), sin colecciones de .NET ni LINQ, y lo verifica `ArquitecturaTests`.

## 3. Qué se le puede preguntar

| Tema | Ejemplos |
|---|---|
| Resumen | «dame un resumen general», «¿cómo vamos?» |
| Pedidos | «¿cómo va el pedido PED-000003?», «estado del pedido 7», «historial del pedido 4», «pedidos pendientes», «pedidos por estado» |
| Envíos | «rastrear guía EL261105000006», «¿qué envíos se han hecho?» |
| Despacho | «¿qué sigue en la cola?», «¿cómo está la carga de los vehículos?», «detalle de CLM-101» |
| Rutas | «¿cuál es la ruta de CLM-201?», «¿qué rutas están activas?», «¿cuánto tarda de ALM-NTE a DOM-05?», «¿hay tramos cerrados?», «tramo 41» |
| Inventario | «precio de LAV-BRI-001», «¿cuánto cuesta la lavadora?», «¿qué productos tienen stock bajo?» |
| Ventas y costos | «¿cuánto hemos vendido?», «ticket promedio», «¿cuánto cuestan las rutas?» |
| Clientes | «clientes», «pedidos del cliente Ana» |
| Sistema | «¿cuál fue la última operación?», «¿cuántos registros tiene la base?» |
| Guía | «¿cómo funciona la aplicación?», «¿cómo registro una venta?», «¿cómo asigno un lote?», «¿cómo deshago una operación?», «¿qué atajos hay?», «¿qué es Dijkstra?», «¿para qué sirve el ABB?» |

**Sobre los costos:** el sistema mide el costo de cada tramo en **minutos y kilómetros**. El asistente lo dice así y no inventa costos en pesos de combustible u operación, porque la base no los guarda.

## 4. Interfaz (`src/Electro.App/Pestanas/PanelAsistente.cs`, `Diseno/Conversacion.cs`)

- **Burbujas:** las del usuario van a la derecha en azul y las del asistente a la izquierda en gris, con la hora. El clic derecho permite **copiar** el texto.
- **Botones bajo cada respuesta:** las respuestas rápidas y el enlace **«Abrir sección →»**. Solo quedan activos los del último mensaje, para no confundir.
- **Caja de texto:** Enter envía, ↑ recupera el último mensaje y ⟲ inicia una conversación nueva (también borra el contexto).
- **Accesibilidad:** cada burbuja expone su texto a los lectores de pantalla. Los colores son los del tema, que cumplen WCAG AA: texto blanco sobre azul 6.7:1 y texto oscuro sobre gris más de 12:1.

Capturas en `docs/asistente/capturas/`: bienvenida, consulta de pedido, camino entre nodos, resumen, guía y respuesta de respaldo.

## 5. Pruebas (`tests/Electro.Tests/Asistente/AsistenteTests.cs`, 57 casos)

| Prueba | Qué garantiza |
|---|---|
| `NormalizadorTextoTests` | Normalización, distancia de Levenshtein y tolerancia por longitud |
| `Responder_ReconoceLaIntencion` (39 frases) | Cada tema se reconoce, incluso con errores de escritura o con solo la entidad |
| `CadaEjemploDelCatalogoSeReconoceComoSuPropiaIntencion` | Las preguntas de ejemplo que se ofrecen como sugerencia funcionan |
| `LasRespuestasRapidasSugeridasSiempreSeEntienden` | Ningún botón sugerido lleva a «no entendí» |
| `Entidades_…` | Folio, guía, SKU, placa, nodos en orden, tramo, estado y cliente |
| `Contexto_EntiendePreguntasDeSeguimiento` | «¿y su historial?» y «¿y la de CLM-101?» |
| `Respaldo_SugiereYTrasDosFallosMuestraElMenu` | Comportamiento de respaldo |
| `Datos_…` | Las cifras coinciden con el DML y con las Tablas 48 y 49 del reporte: ALM-NTE → DOM-05 en 26 min y 10.5 km, y rutas de 32 y 47 min |
| `EsDeSoloLectura_NoCambiaElArchivoDeLaBase` | Tras hacer todas las preguntas y pulsar todas las sugerencias, la huella SHA-256 del archivo SQLite no cambia |

## 6. Límites y cómo ampliarlo

- **No es un modelo de lenguaje generativo.** Entiende el lenguaje natural por intenciones y entidades, que es el enfoque clásico de los asistentes de los ERP. Responde con exactitud sobre lo que conoce, pero no conversa de temas ajenos a la aplicación; en esos casos lo dice y ofrece opciones.
- **Para agregar una consulta:**
  1. Añadir un valor a `Intencion`.
  2. Crear su `DefinicionIntencion` con palabras clave y una pregunta de ejemplo.
  3. Escribir su método en `AsistenteElectro.Consultas.cs`.

  La prueba del catálogo verifica automáticamente que el ejemplo se reconozca.

## Referencias

Acumatica. (2026). *AI Assistant* [Hoja de datos]. https://www.acumatica.com/media/2026/06/AI-Assistant-DS-XRP.pdf

IBM. (s. f.). *What is chatbot design?* https://www.ibm.com/think/topics/chatbot-design

Microsoft. (s. f.). *Design graceful fallbacks and handoffs*. Microsoft Learn. https://learn.microsoft.com/en-us/microsoft-copilot-studio/guidance/cux-fallbacks

Oracle. (s. f.). *Conversational design*. Oracle Digital Assistant. https://docs.oracle.com/en-us/iaas/digital-assistant/doc/conversational-design.html

Oracle. (s. f.). *Oracle Digital Assistant for ERP and SCM*. https://www.oracle.com/pl/chatbots/digital-assistant-for-erp-scm/

SAP. (s. f.). *Artificial intelligence virtual assistant for order-to-cash*. https://www.sap.com/canada-fr/products/artificial-intelligence/partners/dxc-technology-services-llc-dxc-ai-virtual-order-to-cash-assistant-for-sap-btp.html
