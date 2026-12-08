// Ruta: src/Electro.Core/Grafos/MatrizAdyacencia.cs · Responsable: A
using System;
using Electro.Core.Comun;
using Electro.Core.Dominio.Logistica;

namespace Electro.Core.Grafos;

/// <summary>
/// Matriz de adyacencia de la red logística: la celda [i, j] guarda el costo (minutos) del tramo
/// i → j, o ∞ si no hay tramo. Es una vista densa del <see cref="GrafoLogistico"/> (que se guarda
/// como lista de adyacencia) para consultarla y editarla celda por celda.
/// </summary>
/// <remarks>
/// <para>Lista vs. matriz: la lista ocupa O(V + E) y recorre los vecinos en O(grado), ideal para
/// Dijkstra en una red dispersa como esta (E ≈ 2V). La matriz ocupa O(V²) pero responde
/// «¿hay tramo i → j y cuánto cuesta?» en O(1) y es la forma natural de mostrar y modificar
/// toda la red en una tabla.</para>
/// <para>Modificar una celda (ver <c>ServicioRutas.ModificarCeldaMatriz</c>) se traduce en una
/// operación sobre la lista: valor nuevo en celda vacía = conectar tramo; valor en celda con
/// tramo = cambiar costo (y abrirlo si estaba cerrado); vaciar la celda = cerrar el tramo.</para>
/// <para>Construir: O(V² + E). Consultar: O(1).</para>
/// </remarks>
public sealed class MatrizAdyacencia
{
    private readonly double[,] _costos;
    private readonly long[,] _tramos;
    private readonly bool[,] _abiertos;
    private readonly string[] _codigos;
    private readonly long[] _idsNodo;

    private MatrizAdyacencia(int v)
    {
        _costos = new double[v, v];
        _tramos = new long[v, v];
        _abiertos = new bool[v, v];
        _codigos = new string[v];
        _idsNodo = new long[v];
        Tamano = v;
    }

    /// <summary>Número de nodos (la matriz es Tamano × Tamano).</summary>
    public int Tamano { get; }

    /// <summary>Tramos existentes (abiertos y cerrados).</summary>
    public int CantidadTramos { get; private set; }

    public static MatrizAdyacencia Construir(GrafoLogistico grafo)
    {
        Validar.NoNulo(grafo, "grafo");
        int v = grafo.CantidadNodos;
        MatrizAdyacencia matriz = new MatrizAdyacencia(v);
        for (int i = 0; i < v; i++)
        {
            NodoDistribucion nodo = grafo.NodoEn(i);
            matriz._codigos[i] = nodo.Codigo;
            matriz._idsNodo[i] = nodo.Id;
            for (int j = 0; j < v; j++)
            {
                matriz._costos[i, j] = i == j ? 0 : double.PositiveInfinity;
            }
        }
        for (int i = 0; i < v; i++)
        {
            foreach (AristaVial arista in grafo.NodoEn(i).Salidas(soloHabilitadas: false))
            {
                int j = arista.Destino.Indice;
                matriz._costos[i, j] = arista.Costo;
                matriz._tramos[i, j] = arista.IdTramo;
                matriz._abiertos[i, j] = arista.Habilitada;
                matriz.CantidadTramos++;
            }
        }
        return matriz;
    }

    public string Codigo(int indice) => _codigos[Revisar(indice)];

    public long IdNodo(int indice) => _idsNodo[Revisar(indice)];

    /// <summary>Costo del tramo i → j; ∞ si no existe; 0 en la diagonal.</summary>
    public double Costo(int i, int j) => _costos[Revisar(i), Revisar(j)];

    /// <summary>Id del tramo i → j, o 0 si no existe.</summary>
    public long IdTramo(int i, int j) => _tramos[Revisar(i), Revisar(j)];

    public bool ExisteTramo(int i, int j) => IdTramo(i, j) != 0;

    public bool EstaAbierto(int i, int j) => _abiertos[Revisar(i), Revisar(j)];

    /// <summary>Costo efectivo para un algoritmo: ∞ si no hay tramo o está cerrado.</summary>
    public double CostoEfectivo(int i, int j) => i == j ? 0 : EstaAbierto(i, j) ? _costos[i, j] : double.PositiveInfinity;

    /// <summary>Grado de salida abierto del nodo i (fila i).</summary>
    public int GradoSalida(int i)
    {
        int grado = 0;
        for (int j = 0; j < Tamano; j++)
        {
            if (j != i && EstaAbierto(i, j))
            {
                grado++;
            }
        }
        return grado;
    }

    /// <summary>Proporción de celdas ocupadas fuera de la diagonal (E / (V² − V)).</summary>
    public double Densidad => Tamano < 2 ? 0 : (double)CantidadTramos / ((double)Tamano * Tamano - Tamano);

    private int Revisar(int indice)
    {
        if (indice < 0 || indice >= Tamano)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de [0, {Tamano}).");
        }
        return indice;
    }
}
