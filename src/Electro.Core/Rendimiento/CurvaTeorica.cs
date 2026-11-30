// Ruta: src/Electro.Core/Rendimiento/CurvaTeorica.cs · Responsable: A
using System;

namespace Electro.Core.Rendimiento;

/// <summary>
/// Curvas de complejidad teórica. Para compararlas con los tiempos medidos se escalan con un
/// factor k = tiempo medido ÷ valor teórico en el primer punto (el n más pequeño de la serie):
/// así la curva teórica pasa por el primer punto empírico y la forma de ambas se puede comparar.
/// </summary>
public static class CurvaTeorica
{
    public static double NLogN(int n) => n <= 1 ? 0 : n * Math.Log2(n);

    public static double NCuadrada(int n) => (double)n * n;

    public static double LogN(int n) => n <= 1 ? 0 : Math.Log2(n);

    public static double Lineal(int n) => n;

    /// <summary>Factor de escala k; 0 si el valor teórico es 0.</summary>
    public static double Factor(double empiricoPrimerPunto, double teoricoPrimerPunto) =>
        teoricoPrimerPunto == 0 ? 0 : empiricoPrimerPunto / teoricoPrimerPunto;
}
