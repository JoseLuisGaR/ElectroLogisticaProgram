// Ruta: src/Electro.Core/Asignacion/ComparadorPaqueteVolumenDesc.cs · Responsable: A
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Asignacion;

/// <summary>
/// Orden «decreciente» de First-Fit Decreasing: mayor volumen primero; a igual volumen, mayor
/// peso; a igualdad total, menor id de envío (orden determinista).
/// </summary>
public sealed class ComparadorPaqueteVolumenDesc : IComparador<Paquete>
{
    public int Comparar(Paquete x, Paquete y)
    {
        int porVolumen = y.VolumenM3.CompareTo(x.VolumenM3);
        if (porVolumen != 0)
        {
            return porVolumen;
        }
        int porPeso = y.PesoKg.CompareTo(x.PesoKg);
        if (porPeso != 0)
        {
            return porPeso;
        }
        return x.IdEnvio.CompareTo(y.IdEnvio);
    }
}
