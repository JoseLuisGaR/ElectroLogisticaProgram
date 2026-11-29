// Ruta: src/Electro.Core/Dominio/Logistica/Vehiculo.cs · Responsable: A
using System.Globalization;
using Electro.Core.Comun;

namespace Electro.Core.Dominio.Logistica;

/// <summary>
/// TDA vehículo de reparto con doble capacidad (volumen y peso). Es también un nodo de la
/// lista enlazada de <see cref="FlotaVehicular"/> mediante <see cref="Siguiente"/>.
/// </summary>
public sealed class Vehiculo
{
    /// <summary>Tolerancia para comparar sumas de números de punto flotante.</summary>
    internal const double Tolerancia = 1e-9;

    public Vehiculo(long id, string placa, string descripcion, double capacidadVolumenM3, double capacidadPesoKg, long idAlmacenBase)
    {
        if (id <= 0)
        {
            throw new DatosInvalidosException("id", "debe ser mayor que cero.");
        }
        if (idAlmacenBase <= 0)
        {
            throw new DatosInvalidosException("idAlmacenBase", "debe ser mayor que cero.");
        }
        Id = id;
        Placa = Validar.TextoNoVacio(placa, "placa");
        Descripcion = Validar.TextoNoVacio(descripcion, "descripcion");
        CapacidadVolumenM3 = Validar.Positivo(capacidadVolumenM3, "capacidadVolumenM3");
        CapacidadPesoKg = Validar.Positivo(capacidadPesoKg, "capacidadPesoKg");
        IdAlmacenBase = idAlmacenBase;
    }

    public long Id { get; }

    public string Placa { get; }

    public string Descripcion { get; }

    public double CapacidadVolumenM3 { get; }

    public double CapacidadPesoKg { get; }

    public long IdAlmacenBase { get; }

    public double VolumenUsadoM3 { get; private set; }

    public double PesoUsadoKg { get; private set; }

    public double VolumenLibreM3 => CapacidadVolumenM3 - VolumenUsadoM3;

    public double PesoLibreKg => CapacidadPesoKg - PesoUsadoKg;

    /// <summary>Siguiente vehículo de la flota.</summary>
    public Vehiculo? Siguiente { get; internal set; }

    /// <summary>true si caben a la vez el volumen y el peso indicados.</summary>
    public bool Cabe(double volumenM3, double pesoKg)
    {
        return volumenM3 <= VolumenLibreM3 + Tolerancia && pesoKg <= PesoLibreKg + Tolerancia;
    }

    public void Cargar(double volumenM3, double pesoKg)
    {
        Validar.Positivo(volumenM3, "volumenM3");
        Validar.Positivo(pesoKg, "pesoKg");
        if (!Cabe(volumenM3, pesoKg))
        {
            throw new DatosInvalidosException("carga",
                string.Format(CultureInfo.InvariantCulture,
                    "no cabe en {0}: libre {1:F3} m³ / {2:F1} kg, solicitado {3:F3} m³ / {4:F1} kg.",
                    Placa, VolumenLibreM3, PesoLibreKg, volumenM3, pesoKg));
        }
        VolumenUsadoM3 += volumenM3;
        PesoUsadoKg += pesoKg;
    }

    public void Descargar(double volumenM3, double pesoKg)
    {
        Validar.Positivo(volumenM3, "volumenM3");
        Validar.Positivo(pesoKg, "pesoKg");
        if (volumenM3 > VolumenUsadoM3 + Tolerancia || pesoKg > PesoUsadoKg + Tolerancia)
        {
            throw new DatosInvalidosException("descarga", $"{Placa} no lleva esa carga.");
        }
        VolumenUsadoM3 = Ajustar(VolumenUsadoM3 - volumenM3);
        PesoUsadoKg = Ajustar(PesoUsadoKg - pesoKg);
    }

    public void VaciarCarga()
    {
        VolumenUsadoM3 = 0;
        PesoUsadoKg = 0;
    }

    private static double Ajustar(double valor) => valor < Tolerancia ? 0 : valor;

    public override string ToString() => $"{Placa} · {Descripcion}";
}
