// Ruta: src/Electro.Core/Dominio/Ventas/Paquete.cs · Responsable: B
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Ventas;

/// <summary>
/// TDA paquete: el envío físico de un pedido, identificado por su número de guía.
/// Lo indexa el ABB de guías y lo acomoda First-Fit Decreasing en los vehículos.
/// </summary>
public sealed class Paquete
{
    public Paquete(long idEnvio, string numeroGuia, long idPedido, double pesoKg, double volumenM3,
        long idNodoDestino, EstadoEnvio estado, int urgencia)
    {
        if (idEnvio <= 0)
        {
            throw new DatosInvalidosException("idEnvio", "debe ser mayor que cero.");
        }
        if (idPedido <= 0)
        {
            throw new DatosInvalidosException("idPedido", "debe ser mayor que cero.");
        }
        IdEnvio = idEnvio;
        NumeroGuia = Validar.TextoNoVacio(numeroGuia, "numeroGuia").ToUpperInvariant();
        IdPedido = idPedido;
        PesoKg = Validar.Positivo(pesoKg, "pesoKg");
        VolumenM3 = Validar.Positivo(volumenM3, "volumenM3");
        IdNodoDestino = idNodoDestino;
        Estado = estado;
        Urgencia = Validar.EnRango(urgencia, Pedido.UrgenciaMinima, Pedido.UrgenciaMaxima, "urgencia");
    }

    public long IdEnvio { get; }

    public string NumeroGuia { get; }

    public long IdPedido { get; }

    public double PesoKg { get; }

    public double VolumenM3 { get; }

    public long IdNodoDestino { get; }

    public EstadoEnvio Estado { get; internal set; }

    public int Urgencia { get; }

    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "{0} · {1:F3} m³ · {2:F1} kg · {3}",
            NumeroGuia, VolumenM3, PesoKg, Estado);
}
