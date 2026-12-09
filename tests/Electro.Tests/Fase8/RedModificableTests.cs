// Ruta: tests/Electro.Tests/Fase8/RedModificableTests.cs · Responsable: A
using System;
using Electro.Core.Auditoria;
using Electro.Core.Caminos;
using Electro.Core.Comun;
using Electro.Core.Grafos;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase8;

/// <summary>Conectar tramos nuevos y editar la red como matriz de adyacencia (persistencia + grafo + rutas).</summary>
public class RedModificableTests
{
    private const long AlmNte = 1, DomOcho = 13, DomNueve = 14;

    [Fact]
    public void Matriz_ReflejaLaListaDeAdyacenciaDelDml()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        MatrizAdyacencia matriz = sistema.Rutas.Matriz();

        Assert.Equal(14, matriz.Tamano);
        Assert.Equal(42, matriz.CantidadTramos);
        int i = sistema.Memoria.Grafo.IndiceDe(5), j = sistema.Memoria.Grafo.IndiceDe(DomNueve);
        Assert.True(matriz.ExisteTramo(i, j));
        Assert.False(matriz.EstaAbierto(i, j));                       // tramo 41 cerrado en el DML
        Assert.Equal(double.PositiveInfinity, matriz.CostoEfectivo(i, j));
        Assert.Equal(0, matriz.Costo(i, i));
        Assert.Equal(double.PositiveInfinity, matriz.Costo(sistema.Memoria.Grafo.IndiceDe(DomOcho), j));   // no hay tramo DOM-08 → DOM-09
    }

    [Fact]
    public void ConectarTramo_HaceAlcanzableUnDestinoAisladoYLoPersiste()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        int destino = sistema.Memoria.Grafo.IndiceDe(DomNueve);
        Assert.False(sistema.Rutas.Camino(AlmNte, DomNueve).Alcanzable);

        ResultadoRecalculo r = sistema.Rutas.ConectarTramo(DomOcho, DomNueve, 3.5, 7);

        Assert.Equal(TipoCambioTramo.Conexion, r.Tipo);
        ResultadoCamino camino = sistema.Rutas.Camino(AlmNte, DomNueve);
        Assert.True(camino.Alcanzable);
        Assert.Equal(destino, camino.Nodos[camino.Longitud - 1]);
        Assert.Equal(43, bd.Contar("SELECT COUNT(*) FROM tramos"));
        Assert.Equal(1, bd.Contar("SELECT COUNT(*) FROM tramos WHERE id_nodo_origen = 13 AND id_nodo_destino = 14 AND habilitado = 1"));
        Assert.Equal("Conectar tramo DOM-08 → DOM-09", sistema.Auditoria.Ultimo()!.Accion);

        // Tras reiniciar, el grafo reconstruido desde SQLite conserva la conexión.
        SistemaElectro reabierto = bd.AbrirSistema();
        Assert.True(reabierto.Rutas.Camino(AlmNte, DomNueve).Alcanzable);
    }

    [Fact]
    public void ConectarTramo_Duplicado_SeRechazaYQuedaAuditado()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();

        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.ConectarTramo(1, 3, 2, 2));   // ALM-NTE → ACO-CEN ya existe
        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.ConectarTramo(3, 3, 2, 2));

        Assert.Equal(42, bd.Contar("SELECT COUNT(*) FROM tramos"));
        Assert.Equal(ResultadoAuditoria.Rechazada, sistema.Auditoria.Ultimo()!.Resultado);
    }

    [Fact]
    public void ModificarCelda_VaciaConecta_ConCostoCambia_SinValorCierra()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        int o = sistema.Memoria.Grafo.IndiceDe(DomOcho), d = sistema.Memoria.Grafo.IndiceDe(DomNueve);

        Assert.Single(sistema.Rutas.ModificarCeldaMatriz(DomOcho, DomNueve, 6));     // celda vacía → conectar
        Assert.Equal(6, sistema.Rutas.Matriz().Costo(o, d));

        Assert.Single(sistema.Rutas.ModificarCeldaMatriz(DomOcho, DomNueve, 9));     // celda con tramo → cambiar costo
        Assert.Equal(9, sistema.Rutas.Matriz().Costo(o, d));

        Assert.Single(sistema.Rutas.ModificarCeldaMatriz(DomOcho, DomNueve, null));  // vaciar → cerrar
        Assert.False(sistema.Rutas.Matriz().EstaAbierto(o, d));

        Assert.Equal(2, sistema.Rutas.ModificarCeldaMatriz(DomOcho, DomNueve, 4).Length);   // cerrado → abrir + costo
        Assert.True(sistema.Rutas.Matriz().EstaAbierto(o, d));
        Assert.Equal(4.0, Convert.ToDouble(bd.Escalar("SELECT costo FROM tramos WHERE id_nodo_origen = 13 AND id_nodo_destino = 14"),
            System.Globalization.CultureInfo.InvariantCulture));

        Assert.Throws<DatosInvalidosException>(() => sistema.Rutas.ModificarCeldaMatriz(DomOcho, DomOcho, 3));   // diagonal
    }
}
