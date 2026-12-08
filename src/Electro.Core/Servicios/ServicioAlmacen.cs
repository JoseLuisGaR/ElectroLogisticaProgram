// Ruta: src/Electro.Core/Servicios/ServicioAlmacen.cs · Responsable: C
using System;
using System.Globalization;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Ordenamiento;

namespace Electro.Core.Servicios;

/// <summary>Ocupación de un almacén: capacidad, volumen usado, libre y porcentaje.</summary>
public sealed class OcupacionAlmacen
{
    public OcupacionAlmacen(Almacen almacen, double ocupadoM3, long piezas)
    {
        Almacen = Validar.NoNulo(almacen, "almacen");
        OcupadoM3 = ocupadoM3;
        Piezas = piezas;
    }

    public Almacen Almacen { get; }

    public double CapacidadM3 => Almacen.CapacidadM3;

    public double OcupadoM3 { get; }

    public double LibreM3 => CapacidadM3 - OcupadoM3 > 0 ? CapacidadM3 - OcupadoM3 : 0;

    public double PorcentajeOcupacion => CapacidadM3 <= 0 ? 0 : 100.0 * OcupadoM3 / CapacidadM3;

    public long Piezas { get; }

    /// <summary>Piezas de un producto que todavía caben por volumen.</summary>
    public int PiezasQueCaben(double volumenUnitarioM3)
    {
        if (volumenUnitarioM3 <= 0)
        {
            return 0;
        }
        double piezas = Math.Floor((LibreM3 + 1e-9) / volumenUnitarioM3);
        return piezas > int.MaxValue ? int.MaxValue : (int)piezas;
    }
}

/// <summary>
/// Capacidad de los almacenes (restricción volumétrica). Toda entrada de mercancía se valida
/// contra el volumen libre dentro de la misma transacción que la escribe.
/// </summary>
/// <remarks>
/// <para>¿Qué pasa si ya no cabe? La reposición completa se rechaza (no se acepta a medias, para
/// que el inventario nunca supere la capacidad) y el mensaje indica cuántas piezas sí caben y qué
/// otro almacén tiene espacio para todo el lote, eligiendo el de mayor volumen libre (desborde).
/// El intento rechazado queda en la pila de auditoría.</para>
/// <para>Las devoluciones y cancelaciones regresan mercancía que salió del mismo almacén, por lo
/// que no se bloquean: si por reposiciones intermedias el almacén queda por encima del 100 %, la
/// ocupación lo muestra en rojo para redistribuir.</para>
/// </remarks>
public sealed class ServicioAlmacen
{
    private readonly IRedDao _red;
    private readonly IInventarioDao _inventario;
    private readonly EjecutorTransaccional _ejecutor;
    private readonly EstadoMemoria _memoria;
    private readonly BitacoraAuditoria _auditoria;

    public ServicioAlmacen(IRedDao red, IInventarioDao inventario, IFabricaConexiones fabrica, EstadoMemoria memoria, BitacoraAuditoria auditoria)
    {
        _red = Validar.NoNulo(red, "red");
        _inventario = Validar.NoNulo(inventario, "inventario");
        _ejecutor = new EjecutorTransaccional(Validar.NoNulo(fabrica, "fabrica"));
        _memoria = Validar.NoNulo(memoria, "memoria");
        _auditoria = Validar.NoNulo(auditoria, "auditoria");
    }

    /// <summary>Ocupación de todos los almacenes, por id.</summary>
    public OcupacionAlmacen[] Ocupacion()
    {
        ArregloDinamico<Almacen> almacenes = _red.ObtenerAlmacenes();
        ArregloDinamico<RegistroOcupacion> registros = _red.ObtenerOcupacion();
        OcupacionAlmacen[] resultado = new OcupacionAlmacen[almacenes.Cantidad];
        for (int i = 0; i < almacenes.Cantidad; i++)
        {
            double ocupado = 0;
            long piezas = 0;
            foreach (RegistroOcupacion r in registros)
            {
                if (r.IdAlmacen == almacenes[i].Id)
                {
                    ocupado = r.VolumenOcupadoM3;
                    piezas = r.Piezas;
                }
            }
            resultado[i] = new OcupacionAlmacen(almacenes[i], ocupado, piezas);
        }
        return resultado;
    }

    /// <summary>Ocupación de un almacén.</summary>
    public OcupacionAlmacen OcupacionDe(long idAlmacen)
    {
        foreach (OcupacionAlmacen o in Ocupacion())
        {
            if (o.Almacen.Id == idAlmacen)
            {
                return o;
            }
        }
        throw new EntidadNoEncontradaException("almacén", idAlmacen.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Entrada de mercancía: suma <paramref name="cantidad"/> piezas del SKU al almacén si caben
    /// por volumen; si no caben, lanza <see cref="CapacidadAlmacenExcedidaException"/> sin cambiar nada.
    /// </summary>
    public OcupacionAlmacen Reabastecer(string sku, long idAlmacen, int cantidad)
    {
        Validar.Positivo(cantidad, "cantidad");
        Electrodomestico producto = Producto(sku);
        string accion = $"Reabastecer {cantidad} × {producto.Sku}";
        return _auditoria.Auditar(CategoriaAuditoria.Almacen, accion, () =>
        {
            ValidarEspacio(idAlmacen, producto, cantidad);
            _ejecutor.Ejecutar((c, t) =>
            {
                Almacen almacen = AlmacenPorId(idAlmacen);
                double libre = almacen.CapacidadM3 - _red.VolumenOcupado(c, t, idAlmacen);
                double requerido = cantidad * producto.VolumenM3;
                if (requerido > libre + 1e-9)
                {
                    throw Excedida(almacen, producto, requerido, libre < 0 ? 0 : libre, cantidad);
                }
                _inventario.Reponer(c, t, idAlmacen, producto.Id, cantidad);
            });
            return OcupacionDe(idAlmacen);
        }, o => string.Format(CultureInfo.InvariantCulture, "{0}: ocupación {1:F1} % ({2:F3} de {3:F3} m³)",
            o.Almacen.Codigo, o.PorcentajeOcupacion, o.OcupadoM3, o.CapacidadM3));
    }

    /// <summary>Comprueba (sin escribir) que caben <paramref name="cantidad"/> piezas; si no, lanza la excepción con la sugerencia.</summary>
    public void ValidarEspacio(long idAlmacen, Electrodomestico producto, int cantidad)
    {
        Validar.NoNulo(producto, "producto");
        if (cantidad <= 0)
        {
            return;
        }
        OcupacionAlmacen ocupacion = OcupacionDe(idAlmacen);
        double requerido = cantidad * producto.VolumenM3;
        if (requerido > ocupacion.LibreM3 + 1e-9)
        {
            throw Excedida(ocupacion.Almacen, producto, requerido, ocupacion.LibreM3, cantidad);
        }
    }

    /// <summary>Almacenes ordenados de mayor a menor volumen libre (MergeSort estable sobre la ocupación).</summary>
    public OcupacionAlmacen[] PorEspacioLibre()
    {
        OcupacionAlmacen[] ocupacion = Ocupacion();
        new MergeSort<OcupacionAlmacen>().Ordenar(ocupacion, ocupacion.Length, new ComparadorLibreDesc());
        return ocupacion;
    }

    private CapacidadAlmacenExcedidaException Excedida(Almacen almacen, Electrodomestico producto, double requerido, double libre, int cantidad)
    {
        int caben = producto.VolumenM3 <= 0 ? 0 : (int)Math.Floor((libre + 1e-9) / producto.VolumenM3);
        string sugerencia = "";
        foreach (OcupacionAlmacen alterno in PorEspacioLibre())
        {
            if (alterno.Almacen.Id != almacen.Id && alterno.LibreM3 + 1e-9 >= requerido)
            {
                sugerencia = $"Sugerencia: enviar el lote completo a {alterno.Almacen.Codigo} ({alterno.LibreM3.ToString("F3", CultureInfo.InvariantCulture)} m³ libres)" +
                             (caben > 0 ? $" o recibir aquí solo {caben} y el resto en {alterno.Almacen.Codigo}." : ".");
                break;
            }
        }
        if (sugerencia.Length == 0)
        {
            sugerencia = caben > 0 ? $"Ningún otro almacén tiene espacio para todo el lote; reciba aquí {caben} pieza(s) y difiera el resto."
                                   : "Ningún almacén tiene espacio para el lote completo; difiera la recepción.";
        }
        return new CapacidadAlmacenExcedidaException(almacen.Codigo, requerido, libre, caben < cantidad ? caben : cantidad, sugerencia);
    }

    private Electrodomestico Producto(string sku) =>
        _memoria.IndiceSku.Buscar(Electrodomestico.NormalizarSku(sku), out Electrodomestico? producto) && producto != null
            ? producto
            : throw new EntidadNoEncontradaException("electrodoméstico activo", sku);

    private Almacen AlmacenPorId(long idAlmacen)
    {
        foreach (Almacen almacen in _red.ObtenerAlmacenes())
        {
            if (almacen.Id == idAlmacen)
            {
                return almacen;
            }
        }
        throw new EntidadNoEncontradaException("almacén", idAlmacen.ToString(CultureInfo.InvariantCulture));
    }

    private sealed class ComparadorLibreDesc : Contratos.IComparador<OcupacionAlmacen>
    {
        public int Comparar(OcupacionAlmacen x, OcupacionAlmacen y) => y.LibreM3.CompareTo(x.LibreM3);
    }
}
