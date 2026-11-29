// Ruta: tests/Electro.Tests/Fase4/ConstruccionBalanceadaTests.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Comun;
using Electro.Core.Contratos;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;
using Electro.Tests.Infraestructura;
using Xunit;
using Xunit.Abstractions;

namespace Electro.Tests.Fase4;

public class ConstruccionBalanceadaTests
{
    private readonly ITestOutputHelper _salida;

    public ConstruccionBalanceadaTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    private static ParClaveValor<long, long>[] Ordenados(int n)
    {
        ParClaveValor<long, long>[] pares = new ParClaveValor<long, long>[n];
        for (int i = 0; i < n; i++)
        {
            pares[i] = new ParClaveValor<long, long>(i * 2L + 1, i);
        }
        return pares;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    [InlineData(7, 3)]
    [InlineData(8, 4)]
    [InlineData(100, 7)]
    [InlineData(10_000, 14)]
    [InlineData(100_000, 17)]
    public void AlturaMinima_EsCeilLog2NMasUno(int n, int esperada)
    {
        ArbolBinarioBusqueda<long, long> arbol = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());

        arbol.ConstruirBalanceado(Ordenados(n), n);

        Assert.Equal(esperada, ArbolBinarioBusqueda<long, long>.AlturaTeoricaMinima(n));
        Assert.Equal(esperada, arbol.Altura());
        Assert.Equal(esperada, arbol.ProfundidadMaximaUltimaConstruccion);
        Assert.Equal(n, arbol.Cantidad);
    }

    [Fact]
    public void Construccion_ConservaTodasLasClavesEnOrden()
    {
        ArbolBinarioBusqueda<long, long> arbol = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());
        arbol.ConstruirBalanceado(Ordenados(1_000), 1_000);

        long esperado = 1;
        foreach (ParClaveValor<long, long> par in arbol.Inorden())
        {
            Assert.Equal(esperado, par.Clave);
            esperado += 2;
        }
        Assert.True(arbol.EsValido());
        Assert.True(arbol.Contiene(999));
        Assert.False(arbol.Contiene(1_000));
    }

    [Fact]
    public void EntradaDesordenadaODuplicada_Lanza()
    {
        ArbolBinarioBusqueda<long, long> arbol = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());
        ParClaveValor<long, long>[] desordenada = { new(3, 0), new(1, 0), new(5, 0) };
        ParClaveValor<long, long>[] duplicada = { new(1, 0), new(1, 0) };

        Assert.Throws<DatosInvalidosException>(() => arbol.ConstruirBalanceado(desordenada, 3));
        Assert.Throws<DatosInvalidosException>(() => arbol.ConstruirBalanceado(duplicada, 2));
    }

    [Fact]
    public void Traza_TomaElCentralEnCadaSubarreglo()
    {
        ArbolBinarioBusqueda<long, long> arbol = new ArbolBinarioBusqueda<long, long>(new ComparadorEntero64());

        ArregloDinamico<PasoConstruccionAbb<long>> traza = arbol.ConstruirBalanceadoConTraza(Ordenados(7), 7);

        Assert.Equal(7, traza.Cantidad);
        Assert.Equal(3, traza[0].Medio);           // raíz = posición central de [0, 6]
        Assert.Equal("raíz", traza[0].Lado);
        Assert.Equal(1, traza[1].Medio);           // central de [0, 2]
        Assert.Equal("izquierdo", traza[1].Lado);
        Assert.Equal(2, traza[1].Profundidad);
        Assert.Equal(5, traza[4].Medio);           // central de [4, 6]
    }

    [Fact]
    public void TrazaConLosSkuDelDml()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        ArregloDinamico<Electrodomestico> productos = new CatalogoDao(bd.Fabrica).ObtenerActivosOrdenadosPorSku();
        ParClaveValor<string, Electrodomestico>[] pares = new ParClaveValor<string, Electrodomestico>[productos.Cantidad];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = new ParClaveValor<string, Electrodomestico>(productos[i].Sku, productos[i]);
        }
        ArbolBinarioBusqueda<string, Electrodomestico> arbol = new ArbolBinarioBusqueda<string, Electrodomestico>(new ComparadorTextoOrdinal());

        ArregloDinamico<PasoConstruccionAbb<string>> traza = arbol.ConstruirBalanceadoConTraza(pares, pares.Length);

        _salida.WriteLine("| Paso | Profundidad | Rango | Medio | SKU | Lado | Padre |");
        _salida.WriteLine("|---:|---:|---|---:|---|---|---|");
        foreach (PasoConstruccionAbb<string> p in traza)
        {
            _salida.WriteLine($"| {p.Paso} | {p.Profundidad} | [{p.Inicio}, {p.Fin}] | {p.Medio} | {p.Clave} | {p.Lado} | {p.ClavePadre} |");
        }
        Assert.Equal(24, traza.Cantidad);
        Assert.Equal(pares[11].Clave, traza[0].Clave);   // central de [0, 23]
        Assert.Equal(5, arbol.Altura());                  // ⌈log₂ 25⌉ = 5
        List<string> enOrden = new List<string>();
        foreach (ParClaveValor<string, Electrodomestico> par in arbol.Inorden())
        {
            enOrden.Add(par.Clave);
        }
        for (int i = 1; i < enOrden.Count; i++)
        {
            Assert.True(string.CompareOrdinal(enOrden[i - 1], enOrden[i]) < 0);
        }
    }
}
