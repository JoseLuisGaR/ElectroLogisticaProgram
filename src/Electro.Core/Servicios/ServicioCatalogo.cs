// Ruta: src/Electro.Core/Servicios/ServicioCatalogo.cs · Responsable: C
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Servicios;

/// <summary>
/// Catálogo e indexación. Las búsquedas exactas por SKU y por guía usan los ABB en memoria
/// (O(log n), sin acceso a disco); los filtros por rango de precio, marca o categoría usan las
/// consultas parametrizadas de SQLite y sus índices. Las altas, cambios de precio y bajas se
/// escriben primero en SQLite y después actualizan el ABB.
/// </summary>
public sealed class ServicioCatalogo
{
    private readonly ICatalogoDao _catalogo;
    private readonly IInventarioDao _inventario;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;

    public ServicioCatalogo(ICatalogoDao catalogo, IInventarioDao inventario, EstadoMemoria memoria, IReloj reloj)
    {
        _catalogo = Validar.NoNulo(catalogo, "catalogo");
        _inventario = Validar.NoNulo(inventario, "inventario");
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public int AlturaIndiceSku => _memoria.IndiceSku.Altura();

    public int CantidadSku => _memoria.IndiceSku.Cantidad;

    /// <summary>Búsqueda en el ABB en memoria; null si el SKU no existe o está dado de baja.</summary>
    public Electrodomestico? BuscarPorSku(string sku)
    {
        return _memoria.IndiceSku.Buscar(Electrodomestico.NormalizarSku(sku), out Electrodomestico? producto) ? producto : null;
    }

    public Paquete? BuscarGuia(string numeroGuia)
    {
        string guia = Validar.TextoNoVacio(numeroGuia, "numeroGuia").ToUpperInvariant();
        return _memoria.IndiceGuias.Buscar(guia, out Paquete? paquete) ? paquete : null;
    }

    public ArregloDinamico<Electrodomestico> Filtrar(FiltroCatalogo filtro) => _catalogo.Filtrar(filtro);

    public IEnumerable<Electrodomestico> RecorrerInorden() => Valores(_memoria.IndiceSku.Inorden());

    public IEnumerable<Electrodomestico> RecorrerPreorden() => Valores(_memoria.IndiceSku.Preorden());

    public IEnumerable<Electrodomestico> RecorrerPostorden() => Valores(_memoria.IndiceSku.Postorden());

    public ArregloDinamico<ExistenciaAlmacen> Existencias(string sku)
    {
        Electrodomestico producto = BuscarPorSku(sku) ?? _catalogo.BuscarPorSku(sku)
            ?? throw new EntidadNoEncontradaException("electrodoméstico", sku);
        return _inventario.ObtenerExistencias(producto.Id);
    }

    public Electrodomestico AgregarProducto(Electrodomestico nuevo, long idAlmacenInicial, int stockInicial)
    {
        Validar.NoNulo(nuevo, "nuevo");
        long id = _catalogo.RegistrarProducto(nuevo, idAlmacenInicial, stockInicial, _reloj.Ahora);
        nuevo.Id = id;
        _memoria.AplicarAltaProducto(nuevo);
        return nuevo;
    }

    public void CambiarPrecio(string sku, decimal nuevoPrecio)
    {
        Electrodomestico producto = BuscarPorSku(sku) ?? throw new EntidadNoEncontradaException("electrodoméstico activo", sku);
        _catalogo.RegistrarCambioPrecio(producto.Id, nuevoPrecio, _reloj.Ahora);
        producto.Precio = nuevoPrecio;
    }

    /// <summary>Baja lógica en SQLite y eliminación del nodo en el ABB (incluye el caso de dos hijos).</summary>
    public void DarDeBaja(string sku)
    {
        Electrodomestico producto = BuscarPorSku(sku) ?? throw new EntidadNoEncontradaException("electrodoméstico activo", sku);
        _catalogo.RegistrarBaja(producto.Id);
        producto.Activo = false;
        _memoria.AplicarBajaProducto(producto.Sku);
    }

    public ArregloDinamico<string> Marcas() => _catalogo.ObtenerMarcas();

    public ArregloDinamico<string> Categorias() => _catalogo.ObtenerCategorias();

    private static IEnumerable<Electrodomestico> Valores(IEnumerable<ParClaveValor<string, Electrodomestico>> pares)
    {
        foreach (ParClaveValor<string, Electrodomestico> par in pares)
        {
            yield return par.Valor;
        }
    }
}
