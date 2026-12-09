// Ruta: tests/Electro.Tests/Fase8/BitacoraAuditoriaTests.cs · Responsable: B
using System;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase8;

/// <summary>Pila de auditoría: LIFO, solo apilar, siembra desde SQLite y registro de rechazos.</summary>
public class BitacoraAuditoriaTests
{
    [Fact]
    public void Recientes_VaDelTopeAlFondo()
    {
        BitacoraAuditoria pila = new BitacoraAuditoria(new RelojFijo(BaseDatosTemporal.FechaPruebas));
        pila.Registrar(CategoriaAuditoria.Ventas, "a", "");
        pila.Registrar(CategoriaAuditoria.Rutas, "b", "");
        pila.Registrar(CategoriaAuditoria.Almacen, "c", "", ResultadoAuditoria.Rechazada);

        string orden = "";
        foreach (EventoAuditoria e in pila.Recientes())
        {
            orden += e.Accion;
        }

        Assert.Equal("cba", orden);
        Assert.Equal(3, pila.Ultimo()!.Secuencia);
        Assert.Equal(1, pila.Filtrar(null, soloRechazados: true).Cantidad);
        Assert.Equal(1, pila.Filtrar(CategoriaAuditoria.Rutas).Cantidad);
    }

    [Fact]
    public void Sistema_SiembraLaPilaConLaBitacoraYAuditaElDeshacerComoEventoNuevo()
    {
        using BaseDatosTemporal bd = BaseDatosTemporal.Crear();
        SistemaElectro sistema = bd.AbrirSistema();
        long persistidas = bd.Contar("SELECT COUNT(*) FROM bitacora_operaciones WHERE estado = 'APLICADA'");
        Assert.Equal(persistidas, sistema.Auditoria.Cantidad);

        int antes = sistema.Auditoria.Cantidad;
        try
        {
            sistema.Deshacer.Deshacer();
        }
        catch (ElectroException)
        {
            // si la operación del tope ya no es reversible, también queda auditado como rechazo
        }

        Assert.Equal(antes + 1, sistema.Auditoria.Cantidad);   // la pila de auditoría nunca hace pop
        Assert.Equal(CategoriaAuditoria.Deshacer, sistema.Auditoria.Ultimo()!.Categoria);
    }
}
