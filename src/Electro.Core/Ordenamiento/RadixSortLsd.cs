// Ruta: src/Electro.Core/Ordenamiento/RadixSortLsd.cs · Responsable: C
using System;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Ordenamiento;

/// <summary>Extrae una clave entera no negativa cuyo orden coincide con el del criterio.</summary>
public interface IClaveEntera<T>
{
    ulong Clave(T elemento);
}

/// <summary>
/// RadixSort LSD (dígito menos significativo primero) en base 256 sobre una clave entera de 64 bits.
/// Cada pasada es un conteo estable (counting sort) O(n + 256); se omiten las pasadas cuyo byte es
/// igual en todos los elementos.
/// </summary>
/// <remarks>
/// <para>Tiempo O(d · (n + b)) con d ≤ 8 pasadas y b = 256: lineal en n, por eso supera a los
/// algoritmos por comparación (cota inferior Ω(n log n)) cuando n es grande. Espacio O(n + b).
/// Es estable. No usa el comparador para ordenar (solo la clave), así que únicamente sirve para
/// criterios con clave numérica: precio, peso, código postal y urgencia de los pedidos.</para>
/// </remarks>
public sealed class RadixSortLsd<T> : IOrdenador<T>
{
    private readonly IClaveEntera<T> _clave;

    public RadixSortLsd(IClaveEntera<T> clave)
    {
        _clave = Validar.NoNulo(clave, "clave");
    }

    public string Nombre => "RadixSort LSD";

    public void Ordenar(T[] datos, int cantidad, IComparador<T> comparador)
    {
        Validar.NoNulo(datos, "datos");
        if (cantidad < 0 || cantidad > datos.Length)
        {
            throw new DatosInvalidosException("cantidad", $"debe estar entre 0 y {datos.Length}.");
        }
        if (cantidad < 2)
        {
            return;
        }
        ulong[] claves = new ulong[cantidad];
        ulong[] clavesAux = new ulong[cantidad];
        T[] aux = new T[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            claves[i] = _clave.Clave(datos[i]);
        }
        T[] origen = datos;
        T[] destino = aux;
        int[] conteo = new int[257];
        for (int desplazamiento = 0; desplazamiento < 64; desplazamiento += 8)
        {
            Array.Clear(conteo);
            for (int i = 0; i < cantidad; i++)
            {
                conteo[(int)((claves[i] >> desplazamiento) & 0xFF) + 1]++;
            }
            if (conteo[(int)((claves[0] >> desplazamiento) & 0xFF) + 1] == cantidad)
            {
                continue;   // todos comparten este byte: la pasada no cambiaría nada
            }
            for (int b = 0; b < 256; b++)
            {
                conteo[b + 1] += conteo[b];
            }
            for (int i = 0; i < cantidad; i++)
            {
                int posicion = conteo[(int)((claves[i] >> desplazamiento) & 0xFF)]++;
                destino[posicion] = origen[i];
                clavesAux[posicion] = claves[i];
            }
            (origen, destino) = (destino, origen);
            (claves, clavesAux) = (clavesAux, claves);
        }
        if (!ReferenceEquals(origen, datos))
        {
            for (int i = 0; i < cantidad; i++)
            {
                datos[i] = origen[i];
            }
        }
        Array.Clear(aux);   // no retener referencias en el arreglo auxiliar
    }
}

/// <summary>Claves enteras de los pedidos para cada criterio, con el mismo orden que su comparador.</summary>
public sealed class ClavePedido : IClaveEntera<ResumenPedido>
{
    private readonly CriterioOrden _criterio;

    public ClavePedido(CriterioOrden criterio)
    {
        _criterio = criterio;
    }

    public ulong Clave(ResumenPedido p) => _criterio switch
    {
        CriterioOrden.Precio => DesdeReal((double)p.Total),
        CriterioOrden.Peso => DesdeReal(p.PesoKg),
        CriterioOrden.CodigoPostal => CodigoPostal(p.CodigoPostal),
        CriterioOrden.Urgencia => (ulong)p.Urgencia,
        _ => throw new DatosInvalidosException("criterio", $"criterio desconocido: {_criterio}.")
    };

    /// <summary>Los bits IEEE-754 de un real no negativo conservan el orden como entero sin signo.</summary>
    private static ulong DesdeReal(double valor) => valor <= 0 ? 0 : (ulong)BitConverter.DoubleToInt64Bits(valor);

    /// <summary>CP de 5 dígitos: el orden numérico coincide con el ordinal de la cadena.</summary>
    private static ulong CodigoPostal(string cp)
    {
        ulong valor = 0;
        foreach (char c in cp)
        {
            valor = valor * 10 + (ulong)(c - '0');
        }
        return valor;
    }
}
