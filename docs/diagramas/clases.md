<!-- Ruta: docs/diagramas/clases.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 2, versión final de la Fase 7 -->

# Diagramas de clases – ElectroLogística

Coherentes con el contrato técnico (`docs/00-Contrato.md`) y con el código entregado. Para mantener legibles los diagramas solo se muestran los miembros principales. Las secciones 4 y 5 completan la vista final (servicios, despacho, grafos y persistencia).

## 1. Contratos abstractos y estructuras de datos

```mermaid
classDiagram
    direction LR
    class IComparador~T~ {
        <<interface>>
        +Comparar(x T, y T) int
    }
    class IPosicionMonticulo {
        <<interface>>
        +PosicionMonticulo int
    }
    class IColaPrioridad~T~ {
        <<interface>>
        +Insertar(e)
        +Extraer() T
        +VerTope() T
        +Eliminar(e) bool
        +Reubicar(e)
    }
    class IPila~T~ {
        <<interface>>
        +Apilar(e)
        +Desapilar() T
        +VerTope() T
    }
    class IBufferPedidos~T~ {
        <<interface>>
        +Capacidad int
        +EstaLleno bool
        +Encolar(e) bool
        +Desencolar() T
        +BytesEstimados() long
    }
    class IArbolBusqueda~TClave,TValor~ {
        <<interface>>
        +Insertar(k, v) bool
        +Buscar(k, out v) bool
        +Eliminar(k) bool
        +ConstruirBalanceado(ordenados, n)
        +Inorden() / Preorden() / Postorden()
        +Altura() int
    }
    class IOrdenador~T~ {
        <<interface>>
        +Nombre string
        +Ordenar(datos, n, comparador)
    }
    class ArregloDinamico~T~ {
        -T[] _datos
        +Agregar(e)
        +EliminarEn(i) T
        +ACopia() T[]
    }
    class ColaCircular~T~ {
        -T[] _datos
        -int _frente
        -int _cantidad
        +Rechazados long
    }
    class ListaEnlazadaCola~T~ {
        -NodoSimple~T~ _frente
        -NodoSimple~T~ _final
    }
    class NodoSimple~T~ {
        +Valor T
        +Siguiente NodoSimple~T~
    }
    class PilaArreglo~T~
    class MonticuloBinario~T~ {
        -T[] _datos
        -IComparador~T~ _comparador
    }
    class ArbolBinarioBusqueda~TClave,TValor~ {
        +Raiz NodoArbol
        +ProfundidadMaximaUltimaConstruccion int
    }
    class NodoArbol~TClave,TValor~ {
        +Clave
        +Valor
        +Izquierdo
        +Derecho
    }
    class QuickSort3Vias~T~
    class MergeSort~T~
    class InsertionSort~T~

    IBufferPedidos <|.. ColaCircular
    IBufferPedidos <|.. ListaEnlazadaCola
    ListaEnlazadaCola o-- NodoSimple
    IPila <|.. PilaArreglo
    IColaPrioridad <|.. MonticuloBinario
    MonticuloBinario ..> IPosicionMonticulo : T implementa
    MonticuloBinario --> IComparador
    IArbolBusqueda <|.. ArbolBinarioBusqueda
    ArbolBinarioBusqueda o-- NodoArbol
    ArbolBinarioBusqueda --> IComparador
    IOrdenador <|.. QuickSort3Vias
    IOrdenador <|.. MergeSort
    IOrdenador <|.. InsertionSort
```

## 2. Dominio (TDA de A y B)

```mermaid
classDiagram
    direction LR
    class NodoDistribucion {
        +Id long
        +Codigo string
        +Tipo TipoNodo
        +CodigoPostal string
        +Indice int
        +PrimeraSalida AristaVial
        +Salidas(soloHabilitadas) IEnumerable
    }
    class AristaVial {
        +IdTramo long
        +Origen NodoDistribucion
        +Destino NodoDistribucion
        +DistanciaKm double
        +Costo double
        +Habilitada bool
        +Siguiente AristaVial
    }
    class Vehiculo {
        +Placa string
        +CapacidadVolumenM3 double
        +CapacidadPesoKg double
        +Cabe(v, p) bool
        +Cargar(v, p)
        +Siguiente Vehiculo
    }
    class FlotaVehicular {
        +Agregar(v)
        +Buscar(id) Vehiculo
        +Quitar(id) bool
    }
    class Almacen
    class Electrodomestico {
        +Sku string
        +Marca string
        +Categoria string
        +Precio decimal
        +PesoKg double
        +VolumenM3 double
    }
    class Cliente
    class Pedido {
        +Folio string
        +Estado EstadoPedido
        +Urgencia int
        +TipoEntrega TipoEntrega
        +AgregarLinea(l)
        +Total() decimal
        +ARResumen() ResumenPedido
    }
    class LineaPedido {
        +Cantidad int
        +PrecioUnitario decimal
    }
    class ResumenPedido
    class Paquete {
        +NumeroGuia string
        +PesoKg double
        +VolumenM3 double
    }
    class SolicitudVenta {
        +AgregarRenglon(sku, n)
        +Validar()
    }

    NodoDistribucion "1" o-- "0..*" AristaVial : lista de adyacencia
    AristaVial --> NodoDistribucion : destino
    FlotaVehicular "1" o-- "0..*" Vehiculo : lista enlazada
    Almacen --> NodoDistribucion : idNodo
    Cliente --> NodoDistribucion : domicilio
    Pedido "1" *-- "1..*" LineaPedido
    LineaPedido --> Electrodomestico : idElectrodomestico
    Pedido ..> ResumenPedido : crea
    Pedido --> Cliente : idCliente
    Paquete --> Pedido : idPedido
    SolicitudVenta ..> Pedido : se confirma como
```

## 3. Datos y fachada (Fase 2)

```mermaid
classDiagram
    direction LR
    class IFabricaConexiones {
        <<interface>>
        +RutaBaseDatos string
        +Abrir() SqliteConnection
    }
    class FabricaConexiones
    class EjecutorTransaccional {
        +Ejecutar~T~(trabajo) T
    }
    class InicializadorBaseDatos {
        <<static>>
        +Crear(ruta, datos, sobrescribir)
        +EsquemaExiste(fabrica) bool
        +ContarFilas(fabrica) ConteoTabla[]
    }
    class ConversorValores {
        <<static>>
    }
    class SistemaElectro {
        +Abrir(ruta, reloj)$ SistemaElectro
        +RutaPredeterminada()$ string
        +ConteoTablas() ParClaveValor[]
    }
    IFabricaConexiones <|.. FabricaConexiones
    EjecutorTransaccional --> IFabricaConexiones
    InicializadorBaseDatos ..> EjecutorTransaccional
    SistemaElectro --> IFabricaConexiones
    SistemaElectro ..> InicializadorBaseDatos
```

## 4. Servicios, memoria y persistencia (versión final)

```mermaid
classDiagram
    direction LR
    class SistemaElectro {
        +Abrir(ruta, reloj)$ SistemaElectro
        +Memoria EstadoMemoria
        +Ventas ServicioVentas
        +Deshacer ServicioDeshacer
        +Despacho ServicioDespacho
        +Recepcion ServicioRecepcion
        +Asignacion ServicioAsignacion
        +Catalogo ServicioCatalogo
        +Rutas ServicioRutas
        +Respaldo ServicioRespaldo
        +Recargar()
        +RestaurarDesde(ruta)
    }
    class EstadoMemoria {
        +Cola ColaDespacho
        +Pila PilaDeshacer
        +Flota FlotaVehicular
        +IndiceSku ArbolBinarioBusqueda
        +IndiceGuias ArbolBinarioBusqueda
        +Grafo GrafoLogistico
        +Ruteador RuteadorDinamico
    }
    class CargadorMemoria {
        +CargarTodo() EstadoMemoria
    }
    class RegistroVentasDao {
        +RegistrarVenta()
        +CancelarPedido()
        +DevolverPedido()
        +ReasignarEnvio()
        +Revertir(operacion)
    }
    class EjecutorTransaccional {
        +Ejecutar~T~(trabajo) T
    }
    class ServicioVentas
    class ServicioDeshacer
    class ServicioAsignacion
    class ServicioCatalogo
    class ServicioRutas
    class ServicioRespaldo

    SistemaElectro *-- EstadoMemoria
    SistemaElectro ..> CargadorMemoria : reconstruye
    SistemaElectro *-- ServicioVentas
    SistemaElectro *-- ServicioDeshacer
    SistemaElectro *-- ServicioAsignacion
    SistemaElectro *-- ServicioCatalogo
    SistemaElectro *-- ServicioRutas
    SistemaElectro *-- ServicioRespaldo
    ServicioVentas --> RegistroVentasDao
    ServicioDeshacer --> RegistroVentasDao
    ServicioVentas --> EstadoMemoria : aplica tras COMMIT
    ServicioDeshacer --> EstadoMemoria
    ServicioRutas --> EstadoMemoria
    RegistroVentasDao --> EjecutorTransaccional
    ServicioRutas --> EjecutorTransaccional
```

## 5. Despacho, grafos y ordenamiento (versión final)

```mermaid
classDiagram
    direction LR
    class ColaDespacho {
        -MonticuloBinario~ElementoDespacho~ _monticulo
        -ArregloDinamico~ElementoDespacho~ _indicePorId
        +Encolar(pedido)
        +ExtraerSiguiente() ResumenPedido
        +EliminarPedido(id) bool
        +EnOrdenDePrioridad() ResumenPedido[]
    }
    class ElementoDespacho {
        +Pedido ResumenPedido
        +Puntaje int
        +PosicionMonticulo int
    }
    class PilaDeshacer {
        +Apilar(op)
        +Desapilar() OperacionRegistrada
        +CargarDesdeBitacora(ops)
    }
    class OperacionRegistrada
    class FirstFitDecreasing {
        <<static>>
        +Asignar(paquetes, n, flota, almacen) ResultadoAsignacion
    }
    class GrafoLogistico {
        -NodoDistribucion[] _nodos
        -ArbolBinarioBusqueda _indicePorId
        -ArbolBinarioBusqueda _tramos
        +CerrarTramo(id)
        +CambiarCosto(id, costo)
    }
    class Dijkstra {
        <<static>>
        +Ejecutar(grafo, origen, traza) ResultadoDijkstra
    }
    class ResultadoDijkstra {
        +Distancias double[]
        +Predecesores int[]
        +TramoPredecesor long[]
        +CaminoA(destino) ResultadoCamino
    }
    class ReconstructorCamino {
        <<static>>
        +Reconstruir(pred, dist, o, d) ResultadoCamino
    }
    class VecinoMasCercano {
        <<static>>
        +Planificar(...) RutaPlanificada
    }
    class RutaPlanificada {
        +Paradas ParadaPlanificada[]
        +ArbolesUsados ResultadoDijkstra[]
    }
    class RuteadorDinamico {
        +EsAfectada(ruta, tramo, anterior, tipo) bool
        +CalcularRecalculo(...) ResultadoRecalculo
        +RefrescarArboles(...)
    }
    class QuickSort3Vias~T~
    class MergeSort~T~
    class FabricaComparadores {
        <<static>>
        +Crear(criterio, descendente) IComparador
    }

    ColaDespacho *-- ElementoDespacho
    PilaDeshacer o-- OperacionRegistrada
    Dijkstra ..> GrafoLogistico
    Dijkstra ..> MonticuloBinario : inserción perezosa
    ResultadoDijkstra ..> ReconstructorCamino
    VecinoMasCercano ..> Dijkstra
    VecinoMasCercano ..> RutaPlanificada : crea
    RuteadorDinamico o-- RutaPlanificada
    RuteadorDinamico --> GrafoLogistico
    FirstFitDecreasing ..> MonticuloBinario : ordena por volumen
    QuickSort3Vias ..> FabricaComparadores
    MergeSort ..> FabricaComparadores
```
