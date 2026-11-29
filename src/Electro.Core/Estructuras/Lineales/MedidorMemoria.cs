// Ruta: src/Electro.Core/Estructuras/Lineales/MedidorMemoria.cs · Responsable: B
using System;
using Electro.Core.Comun;

namespace Electro.Core.Estructuras.Lineales;

/// <summary>Resultado de comparar el consumo de memoria de los dos buffers de recepción.</summary>
public sealed class ComparacionBuffers
{
    public ComparacionBuffers(int capacidad, int elementos, long bytesMedidosCircular, long bytesMedidosEnlazada,
        long bytesEstimadosCircular, long bytesEstimadosEnlazada)
    {
        Capacidad = capacidad;
        Elementos = elementos;
        BytesMedidosCircular = bytesMedidosCircular;
        BytesMedidosEnlazada = bytesMedidosEnlazada;
        BytesEstimadosCircular = bytesEstimadosCircular;
        BytesEstimadosEnlazada = bytesEstimadosEnlazada;
    }

    public int Capacidad { get; }

    public int Elementos { get; }

    public long BytesMedidosCircular { get; }

    public long BytesMedidosEnlazada { get; }

    public long BytesEstimadosCircular { get; }

    public long BytesEstimadosEnlazada { get; }
}

/// <summary>
/// Medición y estimación de memoria de los buffers. La medición usa
/// <see cref="GC.GetAllocatedBytesForCurrentThread"/>, que cuenta exactamente los bytes que el
/// hilo pidió al heap administrado. La estimación usa el modelo de objetos de .NET en 64 bits:
/// cabecera de objeto de 16 B (encabezado de sincronización + puntero al tipo), cabecera de
/// arreglo de 24 B (agrega la longitud) y referencias de 8 B, con tamaños alineados a 8 B.
/// Ambas cuentan solo la memoria estructural: los elementos apuntados son los mismos en los
/// dos buffers y no se incluyen.
/// </summary>
public static class MedidorMemoria
{
    private const int CabeceraObjeto = 16;
    private const int CabeceraArreglo = 24;
    private const int TamanoMinimoObjeto = 24;

    /// <summary>Bytes asignados por el hilo actual mientras se ejecuta la acción.</summary>
    public static long MedirBytesAsignados(Action accion)
    {
        Validar.NoNulo(accion, "accion");
        long antes = GC.GetAllocatedBytesForCurrentThread();
        accion();
        return GC.GetAllocatedBytesForCurrentThread() - antes;
    }

    /// <summary>Estimación para una cola circular de referencias: objeto + arreglo de <paramref name="capacidad"/> casillas.</summary>
    public static long EstimarBytesColaCircular(int capacidad) => EstimarColaCircular(capacidad, IntPtr.Size);

    /// <summary>Estimación para una lista enlazada de referencias con <paramref name="elementos"/> nodos.</summary>
    public static long EstimarBytesListaEnlazada(int elementos) => EstimarListaEnlazada(elementos, IntPtr.Size);

    /// <summary>
    /// Mide ambos buffers creando cada uno y encolando <paramref name="elementos"/> referencias
    /// ya existentes (la cola circular acepta como máximo su capacidad).
    /// </summary>
    public static ComparacionBuffers CompararBuffers(int capacidad, int elementos)
    {
        Validar.Positivo(capacidad, "capacidad");
        Validar.NoNegativo(elementos, "elementos");

        object[] cargas = new object[elementos];
        for (int i = 0; i < elementos; i++)
        {
            cargas[i] = new object();
        }

        // Calentamiento: compila los métodos para que el JIT no se cuente en la medición.
        ColaCircular<object> calientaCircular = new ColaCircular<object>(1);
        calientaCircular.Encolar(cargas.Length > 0 ? cargas[0] : new object());
        ListaEnlazadaCola<object> calientaLista = new ListaEnlazadaCola<object>();
        calientaLista.Encolar(new object());

        ColaCircular<object>? circular = null;
        long medidosCircular = MedirBytesAsignados(() =>
        {
            circular = new ColaCircular<object>(capacidad);
            for (int i = 0; i < elementos; i++)
            {
                circular.Encolar(cargas[i]);
            }
        });

        ListaEnlazadaCola<object>? lista = null;
        long medidosLista = MedirBytesAsignados(() =>
        {
            lista = new ListaEnlazadaCola<object>();
            for (int i = 0; i < elementos; i++)
            {
                lista.Encolar(cargas[i]);
            }
        });

        long estimadosCircular = circular!.BytesEstimados();
        long estimadosLista = lista!.BytesEstimados();
        GC.KeepAlive(cargas);
        return new ComparacionBuffers(capacidad, elementos, medidosCircular, medidosLista, estimadosCircular, estimadosLista);
    }

    /// <summary>
    /// Objeto ColaCircular (cabecera + referencia al arreglo + frente + cantidad + versión +
    /// rechazados) más el arreglo de casillas.
    /// </summary>
    internal static long EstimarColaCircular(int capacidad, int tamanoCasilla)
    {
        long objeto = Alinear(CabeceraObjeto + IntPtr.Size + sizeof(int) * 3 + sizeof(long));
        long arreglo = Alinear(CabeceraArreglo + (long)capacidad * tamanoCasilla);
        return objeto + arreglo;
    }

    /// <summary>
    /// Objeto ListaEnlazadaCola (cabecera + frente + final + cantidad + versión) más
    /// un NodoSimple por elemento (cabecera + valor + siguiente).
    /// </summary>
    internal static long EstimarListaEnlazada(int elementos, int tamanoCasilla)
    {
        long objeto = Alinear(CabeceraObjeto + IntPtr.Size * 2 + sizeof(int) * 2);
        long nodo = Math.Max(TamanoMinimoObjeto, Alinear(CabeceraObjeto + Alinear(tamanoCasilla) + IntPtr.Size));
        return objeto + elementos * nodo;
    }

    private static long Alinear(long bytes) => (bytes + 7) & ~7L;
}
