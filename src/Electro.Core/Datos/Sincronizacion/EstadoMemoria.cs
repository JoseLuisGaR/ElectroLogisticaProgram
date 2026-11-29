// Ruta: src/Electro.Core/Datos/Sincronizacion/EstadoMemoria.cs · Responsable: C
// Fase 5: cola, pila, flota, ABB de SKU y de guías, grafo de la red y ruteador dinámico.
using Electro.Core.Asignacion;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Grafos;

namespace Electro.Core.Datos.Sincronizacion;

/// <summary>
/// Estructuras en memoria reconstruidas desde SQLite. Los métodos <c>Aplicar…</c> traducen el
/// resultado de una operación ya confirmada (COMMIT) en cambios de memoria. Nunca se llaman
/// antes del COMMIT ni después de un ROLLBACK: así la memoria es siempre un reflejo de la base.
/// </summary>
public sealed class EstadoMemoria
{
    internal EstadoMemoria(ColaDespacho cola, PilaDeshacer pila, FlotaVehicular flota,
        ArbolBinarioBusqueda<string, Electrodomestico> indiceSku, ArbolBinarioBusqueda<string, Paquete> indiceGuias,
        GrafoLogistico grafo, RuteadorDinamico ruteador)
    {
        Cola = cola;
        Pila = pila;
        Flota = flota;
        IndiceSku = indiceSku;
        IndiceGuias = indiceGuias;
        Grafo = grafo;
        Ruteador = ruteador;
    }

    public ColaDespacho Cola { get; internal set; }

    public PilaDeshacer Pila { get; internal set; }

    public FlotaVehicular Flota { get; internal set; }

    /// <summary>ABB de productos activos por SKU.</summary>
    public ArbolBinarioBusqueda<string, Electrodomestico> IndiceSku { get; internal set; }

    /// <summary>ABB de envíos no cancelados por número de guía.</summary>
    public ArbolBinarioBusqueda<string, Paquete> IndiceGuias { get; internal set; }

    /// <summary>Grafo de la red con el estado actual de cada tramo.</summary>
    public GrafoLogistico Grafo { get; internal set; }

    /// <summary>Rutas activas reconstruidas desde ruta_paradas.</summary>
    public RuteadorDinamico Ruteador { get; internal set; }

    internal void Reemplazar(EstadoMemoria otro)
    {
        Validar.NoNulo(otro, "otro");
        Cola = otro.Cola;
        Pila = otro.Pila;
        Flota = otro.Flota;
        IndiceSku = otro.IndiceSku;
        IndiceGuias = otro.IndiceGuias;
        Grafo = otro.Grafo;
        Ruteador = otro.Ruteador;
    }

    internal void AplicarVenta(ResultadoVenta resultado)
    {
        Cola.Encolar(resultado.Resumen);
        IndiceGuias.Insertar(resultado.Paquete.NumeroGuia, resultado.Paquete);
        Pila.Apilar(resultado.Operacion);
    }

    internal void AplicarOperacion(ResultadoOperacion resultado)
    {
        if (resultado.Acciones.HasFlag(AccionMemoria.QuitarDeCola))
        {
            Cola.EliminarPedido(resultado.Resumen.IdPedido);
        }
        if (resultado.Acciones.HasFlag(AccionMemoria.LiberarCargaVehiculo) && resultado.IdVehiculoLiberado.HasValue)
        {
            Flota.Buscar(resultado.IdVehiculoLiberado.Value)?.Descargar(resultado.Paquete.VolumenM3, resultado.Paquete.PesoKg);
        }
        AplicarGuia(resultado.Acciones, resultado.Paquete);
        if (resultado.Operacion != null)
        {
            Pila.Apilar(resultado.Operacion);
        }
    }

    internal void AplicarReasignacion(ResultadoReasignacion resultado)
    {
        Flota.Buscar(resultado.IdVehiculoAnterior)?.Descargar(resultado.VolumenM3, resultado.PesoKg);
        Flota.Buscar(resultado.IdVehiculoNuevo)?.Cargar(resultado.VolumenM3, resultado.PesoKg);
        Pila.Apilar(resultado.Operacion);
    }

    /// <summary>Desapila (la inversa ya hizo COMMIT) y aplica sus efectos.</summary>
    internal void AplicarReversion(ResultadoReversion resultado)
    {
        if (Pila.EstaVacia || Pila.VerTope().IdOperacion != resultado.Operacion.IdOperacion)
        {
            throw new ElectroException("La pila en memoria no coincide con la bitácora; recargue desde SQLite.");
        }
        Pila.Desapilar();
        if (resultado.Acciones.HasFlag(AccionMemoria.QuitarDeCola) && resultado.Resumen != null)
        {
            Cola.EliminarPedido(resultado.Resumen.IdPedido);
        }
        if (resultado.Acciones.HasFlag(AccionMemoria.ReinsertarEnCola) && resultado.Resumen != null)
        {
            Cola.Encolar(resultado.Resumen);
        }
        bool mover = resultado.Acciones.HasFlag(AccionMemoria.MoverCargaVehiculo);
        if ((resultado.Acciones.HasFlag(AccionMemoria.LiberarCargaVehiculo) || mover) && resultado.IdVehiculoOrigen.HasValue)
        {
            Flota.Buscar(resultado.IdVehiculoOrigen.Value)?.Descargar(resultado.VolumenM3, resultado.PesoKg);
        }
        if ((resultado.Acciones.HasFlag(AccionMemoria.RestaurarCargaVehiculo) || mover) && resultado.IdVehiculoDestino.HasValue)
        {
            Flota.Buscar(resultado.IdVehiculoDestino.Value)?.Cargar(resultado.VolumenM3, resultado.PesoKg);
        }
        if (resultado.Paquete != null)
        {
            AplicarGuia(resultado.Acciones, resultado.Paquete);
        }
    }

    internal void AplicarAsignaciones(ResultadoAsignacion resultado)
    {
        foreach (AsignacionPaquete asignacion in resultado.Asignaciones)
        {
            Cola.EliminarPedido(asignacion.Paquete.IdPedido);
            asignacion.Vehiculo.Cargar(asignacion.Paquete.VolumenM3, asignacion.Paquete.PesoKg);
        }
    }

    internal void AplicarAltaProducto(Electrodomestico producto) => IndiceSku.Insertar(producto.Sku, producto);

    internal void AplicarBajaProducto(string sku) => IndiceSku.Eliminar(sku);

    private void AplicarGuia(AccionMemoria acciones, Paquete paquete)
    {
        if (acciones.HasFlag(AccionMemoria.QuitarGuia))
        {
            IndiceGuias.Eliminar(paquete.NumeroGuia);
        }
        if (acciones.HasFlag(AccionMemoria.ReinsertarGuia))
        {
            IndiceGuias.Insertar(paquete.NumeroGuia, paquete);
        }
        if (acciones.HasFlag(AccionMemoria.ActualizarEstadoGuia))
        {
            IndiceGuias.Reemplazar(paquete.NumeroGuia, paquete);
        }
    }
}
