// Ruta: src/Electro.Core/Rendimiento/Estadistica.cs · Responsable: A
using System;
using Electro.Core.Comun;

namespace Electro.Core.Rendimiento;

/// <summary>Estadística descriptiva de las corridas medidas.</summary>
public static class Estadistica
{
    public static double Promedio(double[] valores, int n)
    {
        Validar.NoNulo(valores, "valores");
        Validar.Positivo(n, "n");
        if (n > valores.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(n));
        }
        double suma = 0;
        for (int i = 0; i < n; i++)
        {
            suma += valores[i];
        }
        return suma / n;
    }

    /// <summary>Desviación estándar muestral (divide entre n − 1); 0 si hay una sola corrida.</summary>
    public static double DesviacionEstandar(double[] valores, int n)
    {
        double promedio = Promedio(valores, n);
        if (n < 2)
        {
            return 0;
        }
        double sumaCuadrados = 0;
        for (int i = 0; i < n; i++)
        {
            double diferencia = valores[i] - promedio;
            sumaCuadrados += diferencia * diferencia;
        }
        return Math.Sqrt(sumaCuadrados / (n - 1));
    }
}
