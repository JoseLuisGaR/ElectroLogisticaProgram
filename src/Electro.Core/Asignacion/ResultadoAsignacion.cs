// Ruta: src/Electro.Core/Asignacion/ResultadoAsignacion.cs · Responsable: A
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Asignacion;

/// <summary>Un paquete colocado en un vehículo.</summary>
public sealed class AsignacionPaquete
{
    public AsignacionPaquete(Paquete paquete, Vehiculo vehiculo)
    {
        Paquete = Validar.NoNulo(paquete, "paquete");
        Vehiculo = Validar.NoNulo(vehiculo, "vehiculo");
    }

    public Paquete Paquete { get; }

    public Vehiculo Vehiculo { get; }

    public override string ToString() => $"{Paquete.NumeroGuia} → {Vehiculo.Placa}";
}

/// <summary>Resultado de First-Fit Decreasing (todavía no persistido).</summary>
public sealed class ResultadoAsignacion
{
    internal ResultadoAsignacion(AsignacionPaquete[] asignaciones, Paquete[] noAsignados, int vehiculosUsados)
    {
        Asignaciones = asignaciones;
        NoAsignados = noAsignados;
        VehiculosUsados = vehiculosUsados;
    }

    /// <summary>En el orden en que se colocaron (volumen decreciente).</summary>
    public AsignacionPaquete[] Asignaciones { get; }

    public int CantidadAsignados => Asignaciones.Length;

    /// <summary>Paquetes que no cupieron en ningún vehículo; siguen pendientes en la cola.</summary>
    public Paquete[] NoAsignados { get; }

    public int CantidadNoAsignados => NoAsignados.Length;

    public int VehiculosUsados { get; }

    /// <summary>Une resultados de flotas disjuntas (un resultado por almacén).</summary>
    internal static ResultadoAsignacion Combinar(ResultadoAsignacion[] partes, int cantidadPartes)
    {
        int asignados = 0;
        int sinLugar = 0;
        int vehiculos = 0;
        for (int i = 0; i < cantidadPartes; i++)
        {
            asignados += partes[i].CantidadAsignados;
            sinLugar += partes[i].CantidadNoAsignados;
            vehiculos += partes[i].VehiculosUsados;
        }
        AsignacionPaquete[] todasAsignaciones = new AsignacionPaquete[asignados];
        Paquete[] todosSinLugar = new Paquete[sinLugar];
        int a = 0;
        int s = 0;
        for (int i = 0; i < cantidadPartes; i++)
        {
            foreach (AsignacionPaquete asignacion in partes[i].Asignaciones)
            {
                todasAsignaciones[a++] = asignacion;
            }
            foreach (Paquete paquete in partes[i].NoAsignados)
            {
                todosSinLugar[s++] = paquete;
            }
        }
        return new ResultadoAsignacion(todasAsignaciones, todosSinLugar, vehiculos);
    }

    public double VolumenAsignadoA(long idVehiculo)
    {
        double total = 0;
        for (int i = 0; i < Asignaciones.Length; i++)
        {
            if (Asignaciones[i].Vehiculo.Id == idVehiculo)
            {
                total += Asignaciones[i].Paquete.VolumenM3;
            }
        }
        return total;
    }

    public double PesoAsignadoA(long idVehiculo)
    {
        double total = 0;
        for (int i = 0; i < Asignaciones.Length; i++)
        {
            if (Asignaciones[i].Vehiculo.Id == idVehiculo)
            {
                total += Asignaciones[i].Paquete.PesoKg;
            }
        }
        return total;
    }
}
