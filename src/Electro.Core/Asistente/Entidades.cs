// Ruta: src/Electro.Core/Asistente/Entidades.cs · Responsable: C
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Servicios;

namespace Electro.Core.Asistente;

/// <summary>Datos concretos que menciona un mensaje (folio, guía, SKU, placa, nodos, estado…).</summary>
public sealed class EntidadesMensaje
{
    private readonly ArregloDinamico<NodoDistribucion> _nodos = new ArregloDinamico<NodoDistribucion>(2);

    /// <summary>Pedido mencionado por folio («PED-000003») o por número («pedido 3»).</summary>
    public long? IdPedido { get; set; }

    /// <summary>Número de guía mencionado, en mayúsculas.</summary>
    public string? Guia { get; set; }

    /// <summary>SKU mencionado, en mayúsculas.</summary>
    public string? Sku { get; set; }

    /// <summary>Palabra con la que se buscó un producto por su nombre («lavadora»).</summary>
    public string? TerminoProducto { get; set; }

    /// <summary>Vehículo mencionado por placa o número.</summary>
    public Vehiculo? Vehiculo { get; set; }

    /// <summary>Tramo mencionado («tramo 3»).</summary>
    public long? IdTramo { get; set; }

    /// <summary>Estado de pedido mencionado («pendientes», «entregados»).</summary>
    public EstadoPedido? EstadoPedido { get; set; }

    /// <summary>Cliente mencionado por su nombre.</summary>
    public Cliente? Cliente { get; set; }

    /// <summary>Nodos mencionados en orden de aparición (el primero es el origen).</summary>
    public int CantidadNodos => _nodos.Cantidad;

    /// <summary>Nodo en la posición indicada.</summary>
    public NodoDistribucion Nodo(int indice) => _nodos[indice];

    /// <summary>Agrega un nodo si no estaba ya.</summary>
    public void AgregarNodo(NodoDistribucion nodo)
    {
        for (int i = 0; i < _nodos.Cantidad; i++)
        {
            if (_nodos[i].Id == nodo.Id)
            {
                return;
            }
        }
        _nodos.Agregar(nodo);
    }

    /// <summary>Hay al menos una entidad concreta.</summary>
    public bool TieneAlguna => IdPedido.HasValue || Guia != null || Sku != null || TerminoProducto != null || Vehiculo != null
        || IdTramo.HasValue || EstadoPedido.HasValue || Cliente != null || _nodos.Cantidad > 0;
}

/// <summary>
/// Extracción de entidades: expresiones regulares para los formatos fijos del sistema (folio, guía, SKU,
/// tramo) y comparación contra los datos vivos para lo demás (placas, códigos de nodo, clientes y
/// nombres de producto). Solo se reconoce lo que existe en la base, así que no hay falsos positivos
/// con códigos inventados.
/// </summary>
public static class ExtractorEntidades
{
    private static readonly Regex Folio = new Regex(@"\bped-?0*(\d{1,9})\b", RegexOptions.CultureInvariant);
    private static readonly Regex PedidoNumero = new Regex(@"\b(?:pedido|orden|folio)s?\s+(?:numero\s+|no\s+|num\s+)?0*(\d{1,9})\b", RegexOptions.CultureInvariant);
    private static readonly Regex Guia = new Regex(@"\bel\d{6,20}\b", RegexOptions.CultureInvariant);
    private static readonly Regex Sku = new Regex(@"\b[a-z]{3}-[a-z]{3}-\d{3}\b", RegexOptions.CultureInvariant);
    private static readonly Regex Tramo = new Regex(@"\btramos?\s+(?:numero\s+|no\s+)?(\d{1,6})\b", RegexOptions.CultureInvariant);
    private static readonly Regex VehiculoNumero = new Regex(@"\b(?:vehiculo|camion|camioneta|unidad)\s+(?:numero\s+|no\s+)?(\d{1,4})\b", RegexOptions.CultureInvariant);

    /// <summary>Palabras que nunca identifican un producto ni un cliente.</summary>
    private static readonly string[] Vacias =
    {
        "precio", "cuanto", "cuesta", "cuestan", "tiene", "tienen", "hay", "existencia", "existencias", "stock", "producto", "productos",
        "pulgadas", "pies", "litros", "tazas", "para", "con", "del", "los", "las", "una", "uno", "que", "cual", "cuales", "como",
        "esta", "estan", "pedido", "pedidos", "cliente", "clientes", "ruta", "rutas", "datos", "dame", "quiero", "saber", "mostrar",
        "muestra", "ver", "sobre", "informacion", "info", "favor", "por", "sus", "este", "esa", "ese", "almacen", "vehiculo", "envio"
    };

    /// <summary>Extrae las entidades del mensaje ya normalizado.</summary>
    public static EntidadesMensaje Extraer(string normalizado, SistemaElectro sistema)
    {
        EntidadesMensaje e = new EntidadesMensaje();
        if (normalizado.Length == 0)
        {
            return e;
        }

        Match m = Folio.Match(normalizado);
        if (!m.Success)
        {
            m = PedidoNumero.Match(normalizado);
        }
        if (m.Success && long.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long idPedido))
        {
            e.IdPedido = idPedido;
        }

        m = Guia.Match(normalizado);
        if (m.Success)
        {
            e.Guia = m.Value.ToUpperInvariant();
        }

        m = Sku.Match(normalizado);
        if (m.Success)
        {
            e.Sku = m.Value.ToUpperInvariant();
        }

        m = Tramo.Match(normalizado);
        if (m.Success && long.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long idTramo))
        {
            e.IdTramo = idTramo;
        }

        e.EstadoPedido = DetectarEstado(normalizado);
        DetectarVehiculo(normalizado, sistema, e);
        DetectarNodos(normalizado, sistema, e);
        DetectarCliente(normalizado, sistema, e);
        if (e.Sku == null)
        {
            e.TerminoProducto = DetectarTerminoProducto(normalizado, sistema);
        }
        return e;
    }

    /// <summary>Estado del pedido nombrado en el texto, si hay uno.</summary>
    public static EstadoPedido? DetectarEstado(string normalizado)
    {
        string t = " " + normalizado + " ";
        if (t.Contains(" en ruta ", StringComparison.Ordinal) || t.Contains(" en camino ", StringComparison.Ordinal)) { return Dominio.Ventas.EstadoPedido.EnRuta; }
        if (Contiene(t, "pendiente")) { return Dominio.Ventas.EstadoPedido.Pendiente; }
        if (Contiene(t, "asignado")) { return Dominio.Ventas.EstadoPedido.Asignado; }
        if (Contiene(t, "entregado")) { return Dominio.Ventas.EstadoPedido.Entregado; }
        if (Contiene(t, "cancelado")) { return Dominio.Ventas.EstadoPedido.Cancelado; }
        if (Contiene(t, "devuelto")) { return Dominio.Ventas.EstadoPedido.Devuelto; }
        return null;
    }

    private static bool Contiene(string texto, string raiz) =>
        texto.Contains(" " + raiz + " ", StringComparison.Ordinal) || texto.Contains(" " + raiz + "s ", StringComparison.Ordinal)
        || texto.Contains(" " + raiz.Substring(0, raiz.Length - 1) + "as ", StringComparison.Ordinal);

    private static void DetectarVehiculo(string normalizado, SistemaElectro sistema, EntidadesMensaje e)
    {
        string t = " " + normalizado + " ";
        Match numero = VehiculoNumero.Match(normalizado);
        foreach (Vehiculo v in sistema.Despacho.Vehiculos())
        {
            string placa = v.Placa.ToLowerInvariant();
            if (t.Contains(" " + placa + " ", StringComparison.Ordinal) || t.Contains(" " + placa.Replace("-", "", StringComparison.Ordinal) + " ", StringComparison.Ordinal)
                || (numero.Success && numero.Groups[1].Value == v.Id.ToString(CultureInfo.InvariantCulture)))
            {
                e.Vehiculo = v;
                return;
            }
        }
    }

    private static void DetectarNodos(string normalizado, SistemaElectro sistema, EntidadesMensaje e)
    {
        // Se ordenan por la posición en que aparecen para distinguir origen y destino.
        ArregloDinamico<NodoDistribucion> encontrados = new ArregloDinamico<NodoDistribucion>();
        ArregloDinamico<int> posiciones = new ArregloDinamico<int>();
        string t = " " + normalizado + " ";
        foreach (NodoDistribucion nodo in sistema.Rutas.Nodos())
        {
            string codigo = nodo.Codigo.ToLowerInvariant();
            int posicion = t.IndexOf(" " + codigo + " ", StringComparison.Ordinal);
            if (posicion < 0)
            {
                posicion = t.IndexOf(" " + codigo.Replace("-", "", StringComparison.Ordinal) + " ", StringComparison.Ordinal);
            }
            if (posicion < 0)
            {
                continue;
            }
            int i = posiciones.Cantidad;
            while (i > 0 && posiciones[i - 1] > posicion)
            {
                i--;
            }
            posiciones.InsertarEn(i, posicion);
            encontrados.InsertarEn(i, nodo);
        }
        for (int i = 0; i < encontrados.Cantidad; i++)
        {
            e.AgregarNodo(encontrados[i]);
        }
    }

    private static void DetectarCliente(string normalizado, SistemaElectro sistema, EntidadesMensaje e)
    {
        ArregloDinamico<string> palabras = NormalizadorTexto.Tokenizar(normalizado);
        bool mencionaCliente = normalizado.Contains("cliente", StringComparison.Ordinal);
        int mejorPuntaje = 0;
        Cliente? mejor = null;
        foreach (Cliente cliente in sistema.Ventas.Clientes())
        {
            int puntaje = 0;
            foreach (string parte in NormalizadorTexto.Tokenizar(NormalizadorTexto.Normalizar(cliente.Nombre)))
            {
                if (parte.Length >= 3 && !EsVacia(parte) && ContienePalabra(palabras, parte, exacta: true))
                {
                    puntaje++;
                }
            }
            if (puntaje > mejorPuntaje)
            {
                mejorPuntaje = puntaje;
                mejor = cliente;
            }
        }
        if (mejor != null && (mejorPuntaje >= 2 || mencionaCliente))
        {
            e.Cliente = mejor;
        }
    }

    /// <summary>Primera palabra del mensaje que aparece en el nombre de algún producto activo.</summary>
    private static string? DetectarTerminoProducto(string normalizado, SistemaElectro sistema)
    {
        ArregloDinamico<string> palabras = NormalizadorTexto.Tokenizar(normalizado);
        for (int i = 0; i < palabras.Cantidad; i++)
        {
            string palabra = palabras[i];
            if (palabra.Length < 4 || EsVacia(palabra) || char.IsDigit(palabra[0]))
            {
                continue;
            }
            foreach (Electrodomestico producto in sistema.Catalogo.RecorrerInorden())
            {
                if (CoincideConNombre(producto, palabra))
                {
                    return palabra;
                }
            }
        }
        return null;
    }

    /// <summary>La palabra coincide (con tolerancia) con alguna palabra del nombre o, si se permite, de la marca o la categoría.</summary>
    public static bool CoincideConNombre(Electrodomestico producto, string palabra, bool soloNombre = false)
    {
        string texto = NormalizadorTexto.Normalizar(soloNombre ? producto.Nombre : producto.Nombre + " " + producto.Marca + " " + producto.Categoria);
        return ContienePalabra(NormalizadorTexto.Tokenizar(texto), palabra, exacta: false);
    }

    private static bool ContienePalabra(ArregloDinamico<string> palabras, string buscada, bool exacta)
    {
        for (int i = 0; i < palabras.Cantidad; i++)
        {
            if (exacta ? palabras[i] == buscada : palabras[i].Length >= 4 && NormalizadorTexto.Coincidencia(buscada, palabras[i]) > 0)
            {
                return true;
            }
        }
        return false;
    }

    private static bool EsVacia(string palabra)
    {
        foreach (string vacia in Vacias)
        {
            if (vacia == palabra)
            {
                return true;
            }
        }
        return false;
    }
}
