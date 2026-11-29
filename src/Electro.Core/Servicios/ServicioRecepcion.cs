// Ruta: src/Electro.Core/Servicios/ServicioRecepcion.cs · Responsable: B
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;

namespace Electro.Core.Servicios;

public enum TipoBuffer
{
    Circular,
    Enlazado
}

/// <summary>Resumen de procesar el buffer de recepción.</summary>
public sealed class ResultadoProcesamiento
{
    public int Procesadas { get; init; }

    public int Fallidas { get; init; }

    public required ArregloDinamico<string> Errores { get; init; }
}

/// <summary>
/// Buffer de recepción de solicitudes de venta (Fase 2, B). Las solicitudes esperan en orden de
/// llegada y se convierten en ventas al procesarlas; una solicitud que falla (sin stock, SKU
/// inexistente) se informa y no detiene a las demás.
/// </summary>
public sealed class ServicioRecepcion
{
    private readonly ServicioVentas _ventas;

    public ServicioRecepcion(IBufferPedidos<SolicitudVenta> buffer, ServicioVentas ventas)
    {
        Buffer = Validar.NoNulo(buffer, "buffer");
        _ventas = Validar.NoNulo(ventas, "ventas");
    }

    public static IBufferPedidos<SolicitudVenta> CrearBuffer(TipoBuffer tipo, int capacidad) => tipo switch
    {
        TipoBuffer.Circular => new ColaCircular<SolicitudVenta>(capacidad),
        TipoBuffer.Enlazado => new ListaEnlazadaCola<SolicitudVenta>(),
        _ => throw new DatosInvalidosException("tipo", $"tipo de buffer desconocido: {tipo}.")
    };

    public IBufferPedidos<SolicitudVenta> Buffer { get; }

    public int EnEspera => Buffer.Cantidad;

    /// <summary>false si el buffer está lleno: la solicitud se rechaza y no se pierde en silencio.</summary>
    public bool Recibir(SolicitudVenta solicitud)
    {
        Validar.NoNulo(solicitud, "solicitud");
        return Buffer.Encolar(solicitud);
    }

    public ResultadoProcesamiento ProcesarTodo()
    {
        int procesadas = 0;
        int fallidas = 0;
        ArregloDinamico<string> errores = new ArregloDinamico<string>();
        while (!Buffer.EstaVacio)
        {
            SolicitudVenta solicitud = Buffer.Desencolar();
            try
            {
                _ventas.RegistrarVenta(solicitud);
                procesadas++;
            }
            catch (ElectroException ex)
            {
                fallidas++;
                errores.Agregar($"{solicitud}: {ex.Message}");
            }
        }
        return new ResultadoProcesamiento { Procesadas = procesadas, Fallidas = fallidas, Errores = errores };
    }
}
