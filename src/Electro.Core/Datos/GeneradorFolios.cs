// Ruta: src/Electro.Core/Datos/GeneradorFolios.cs · Responsable: C
using System;
using System.Globalization;

namespace Electro.Core.Datos;

/// <summary>
/// Folios y números de guía derivados del id, que se calcula dentro de una transacción
/// IMMEDIATE (ningún otro escritor puede tomar el mismo id). Así son únicos por construcción
/// y además lo garantizan los índices únicos de la base (RI-13).
/// </summary>
public static class GeneradorFolios
{
    /// <summary>PED-000001.</summary>
    public static string FolioPedido(long idPedido) =>
        "PED-" + idPedido.ToString("000000", CultureInfo.InvariantCulture);

    /// <summary>EL + yyMMdd + id con 6 dígitos, por ejemplo EL261104000001.</summary>
    public static string NumeroGuia(long idEnvio, DateTime fecha) =>
        "EL" + fecha.ToString("yyMMdd", CultureInfo.InvariantCulture) + idEnvio.ToString("000000", CultureInfo.InvariantCulture);
}
