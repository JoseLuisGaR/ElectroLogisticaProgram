// Ruta: src/Electro.Consola/Escenarios/EscenarioVentasDeshacer.cs · Responsable: B
using System.Globalization;
using System.IO;
using Electro.Core.Comun;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 3 · B: venta, venta sin stock, cancelación y deshacer persistente tras «cerrar y reabrir»
/// el sistema (ESC-01, ESC-02, ESC-03). Trabaja sobre una copia de la base.
/// </summary>
public sealed class EscenarioVentasDeshacer : IEscenarioConsola
{
    public string Clave => "ven";

    public string Titulo => "Ventas, cancelación y deshacer persistente";

    public int Orden => 30;

    public string? ArgumentoCli => "--ventas";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        string ruta = contexto.CrearCopiaDeTrabajo("escenario_ventas");
        o.WriteLine($"Base de trabajo (copia): {ruta}");
        InventarioDao inventario = new InventarioDao(new FabricaConexiones(ruta));

        SistemaElectro sistema = SistemaElectro.Abrir(ruta);
        o.WriteLine($"Pedidos en cola: {sistema.Despacho.Pendientes} · operaciones en la pila: {sistema.Memoria.Pila.Cantidad}");

        o.WriteLine();
        o.WriteLine("ESC-01 · Venta exitosa (cliente 3, almacén 1: REF-NOR-001 × 1 y PEQ-CUL-001 × 2, urgencia 5 Express)");
        int stockAntes = inventario.ObtenerStock(1, 1);
        SolicitudVenta solicitud = new SolicitudVenta(3, 1, 5, TipoEntrega.Express);
        solicitud.AgregarRenglon("REF-NOR-001", 1);
        solicitud.AgregarRenglon("PEQ-CUL-001", 2);
        ResultadoVenta venta = sistema.Ventas.RegistrarVenta(solicitud);
        o.WriteLine($"   Folio {venta.Pedido.Folio} · guía {venta.Paquete.NumeroGuia} · total {venta.Pedido.Total().ToString("C2", CultureInfo.GetCultureInfo("es-MX"))}");
        o.WriteLine($"   Stock REF-NOR-001 en almacén 1: {stockAntes} → {inventario.ObtenerStock(1, 1)}");
        o.WriteLine($"   Siguiente en la cola: {sistema.Despacho.VerSiguiente()}");

        o.WriteLine();
        o.WriteLine("ESC-02 · Venta sin stock (REF-HOG-003 en la sucursal 3, que no tiene existencias)");
        int pilaAntes = sistema.Memoria.Pila.Cantidad;
        try
        {
            SolicitudVenta sinStock = new SolicitudVenta(1, 3, 3, TipoEntrega.Estandar);
            sinStock.AgregarRenglon("REF-HOG-003", 1);
            sistema.Ventas.RegistrarVenta(sinStock);
            o.WriteLine("   ERROR: la venta no debió registrarse.");
            return 1;
        }
        catch (StockInsuficienteException ex)
        {
            o.WriteLine($"   Rechazada: {ex.Message}");
            o.WriteLine($"   Pila sin cambios: {pilaAntes} → {sistema.Memoria.Pila.Cantidad}");
        }

        o.WriteLine();
        o.WriteLine("Cancelación del pedido 2 (pendiente)");
        int stockLavadora = inventario.ObtenerStock(1, 5);
        sistema.Ventas.CancelarPedido(2, "El cliente cambió de modelo");
        o.WriteLine($"   Stock LAV-BRI-001 en almacén 1: {stockLavadora} → {inventario.ObtenerStock(1, 5)} · ¿en la cola?: {sistema.Memoria.Cola.Contiene(2)}");
        o.WriteLine($"   Tope de la pila: {sistema.Deshacer.UltimaOperacion()?.Descripcion()}");

        o.WriteLine();
        o.WriteLine("ESC-03 · Se «cierra» la aplicación y se vuelve a abrir: la pila se reconstruye desde la bitácora");
        sistema = SistemaElectro.Abrir(ruta);
        o.WriteLine($"   Tope tras reabrir: {sistema.Deshacer.UltimaOperacion()?.Descripcion()}");
        for (int i = 1; i <= 2; i++)
        {
            ResultadoReversion r = sistema.Deshacer.Deshacer();
            o.WriteLine($"   Deshacer {i}: {r.Descripcion}");
        }
        o.WriteLine($"   Stock LAV-BRI-001: {inventario.ObtenerStock(1, 5)} (vuelve a descontarse) · REF-NOR-001: {inventario.ObtenerStock(1, 1)} (devuelto)");
        o.WriteLine($"   Pedido 2 en la cola: {sistema.Memoria.Cola.Contiene(2)} · venta {venta.Pedido.Folio} en la cola: {sistema.Memoria.Cola.Contiene(venta.Pedido.Id)}");
        o.WriteLine($"   Tope actual: {sistema.Deshacer.UltimaOperacion()?.Descripcion()}");
        return 0;
    }
}
