<!-- Ruta: docs/reporte/25_memoria_recursos.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 7 -->

## Memoria dinámica, recursos y calidad del código

### Memoria dinámica en C#

La guía adapta los conceptos de memoria dinámica y fugas a .NET (regla 8). La memoria dinámica del proyecto son los objetos que se crean con `new` y se enlazan por referencias, o los arreglos que crecen a mano:

- Nodos `NodoSimple` de la lista enlazada.
- `NodoArbol` del ABB.
- `AristaVial`, que forma la lista de adyacencia de cada `NodoDistribucion`.
- `Vehiculo`, enlazado en la `FlotaVehicular`.
- Los arreglos de `ArregloDinamico`, `PilaArreglo` y `MonticuloBinario`, que duplican su capacidad.

El recolector de basura libera un objeto solo cuando ya **nada lo referencia** (Microsoft, s. f.-c). Una fuga en C# es, por lo tanto, un objeto que sigue alcanzable sin necesidad. Las medidas son estas:

**Tabla 56**  
*Medidas contra referencias retenidas*

| Estructura | Al retirar un elemento | Prueba |
|---|---|---|
| `PilaArreglo`, `ArregloDinamico` | La casilla liberada se pone en `default` | `Desapilar_PoneEnNullElHueco`, `EliminarEn_LiberaLaReferencia` |
| `ColaCircular` | Se libera la casilla del frente | `Desencolar_LiberaLaCasilla` |
| `ListaEnlazadaCola` | `Siguiente` y `Valor` del nodo que sale se ponen en `null` | `ListaEnlazada_NodosVaciadosSeLiberan` |
| `MonticuloBinario` | Se libera la última casilla; la posición del elemento queda en −1 | `Extraer_NoRetieneElElemento` |
| ABB | El nodo desligado pierde hijos y valor (incluido el sucesor en el caso de dos hijos) | `Abb_NodoEliminadoSeLibera`, `Abb_SucesorRetirado…` |
| `FlotaVehicular` | El vehículo quitado pierde su enlace `Siguiente` | `Flota_VehiculoQuitadoSeLibera` |

### Recursos no administrados: SQLite

Las conexiones, comandos, transacciones y lectores de SQLite envuelven manejadores del sistema operativo, así que se liberan de forma **determinista** con `using` en todo el código de `Electro.Core.Datos`. `FabricaConexiones` desactiva el pool (`Pooling = false`), de modo que `Dispose` cierra realmente el archivo. Esto permite verificarlo: `MemoriaTests.SistemaCompleto_NoDejaConexionesAbiertas` ejecuta venta, deshacer, filtro, asignación, ruta y verificación de integridad, y después **mueve el archivo de la base**, algo que Windows no permitiría si quedara una conexión abierta. El procedimiento con las herramientas de diagnóstico de Visual Studio (instantáneas del montón y rutas a la raíz) está en `docs/memoria/Procedimiento_Diagnostico_VS.md`.

**Figura 15**  
*Instantáneas del montón y vista de diferencias*

[PEGAR RESULTADO: capturas/memoria_01_instantaneas.png y capturas/memoria_02_diferencias_nodos.png]

**Figura 16**  
*Recuento de SqliteConnection en reposo (debe ser 0)*

[PEGAR RESULTADO: capturas/memoria_04_sqliteconnection_cero.png]

### Sin desbordamiento de pila

**Tabla 57**  
*Recursión en el proyecto y su profundidad máxima*

| Algoritmo | ¿Recursivo? | Profundidad máxima | Garantía |
|---|---|---|---|
| ABB: insertar, buscar, eliminar, altura y recorridos | No (pila o cola propias) | — | Funciona aun con el árbol degenerado (probado con altura 20,000) |
| ABB: construcción balanceada | Sí | ⌈log₂(n+1)⌉ (17 con 100,000) | Divide el rango a la mitad |
| Montículo: subir y bajar | No | — | Iterativo |
| QuickSort de 3 vías | Sí, solo en la partición menor | ⌊log₂ n⌋ | La partición mayor se procesa con un ciclo |
| MergeSort | Sí | ⌈log₂ n⌉ | Divide a la mitad |
| Reconstrucción del camino | Sí | L ≤ V nodos del camino | Detecta ciclos en lugar de desbordar |
| Dijkstra, vecino más cercano y FFD | No | — | Iterativos |

### Revisión de Clean Code y SOLID

La revisión de cada pull request (A revisa a B y C; B revisa a A) siguió esta lista de comprobación, basada en las prácticas de código limpio (Martin, 2008):

- **Nombres:** expresivos y en español, con dominio consistente.
- **Métodos cortos con una responsabilidad:** por ejemplo, `RegistroVentasDao` separa la operación directa de cada inversa.
- **Sin números mágicos:** constantes con nombre como `Vehiculo.Tolerancia`, `InsertionSort.LimiteElementos` y `SistemaElectro.CapacidadBufferRecepcion`.
- **Errores:** excepciones de negocio tipadas en lugar de códigos de error.
- **Sin duplicación:** un único `EjecutorTransaccional` y un único `ConversorValores`.
- **SQL parametrizado:** consultas con parámetros, sin concatenar valores.
- **Seguridad del compilador:** `TreatWarningsAsErrors` y referencias anulables activas (`Nullable`).

La correspondencia con los principios SOLID está en la Tabla 25.

**Documentación del código.** Las clases de estructuras, algoritmos, DAO y servicios tienen comentarios XML (`<summary>` y `<remarks>`) con su propósito, su complejidad y su relación con SQLite. El proyecto genera el archivo de documentación (`GenerateDocumentationFile`). La advertencia CS1591, por miembros sin comentario, se mantiene desactivada para propiedades triviales; documentar todos los miembros queda como mejora.
