// Ruta: src/Electro.Core/Asistente/AsistenteElectro.Consultas.cs · Responsable: C
using System;
using System.Globalization;
using System.Text;
using Electro.Core.Caminos;
using Electro.Core.Contratos;
using Electro.Core.Datos.Dao;
using Electro.Core.Despacho;
using Electro.Core.Dominio.Logistica;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Grafos;

namespace Electro.Core.Asistente;

/// <summary>Consultas con datos en vivo. Solo leen: ninguna llama a un método que escriba.</summary>
public sealed partial class AsistenteElectro
{
    private const int MaximoListado = 8;

    // ── Resumen ──

    private RespuestaAsistente ResumenGeneral()
    {
        StringBuilder t = new StringBuilder("📊 Resumen al ").Append(_sistema.Reloj.Ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)).Append("\n\n");

        int totalPedidos = 0;
        decimal ingresos = 0m;
        StringBuilder porEstado = new StringBuilder();
        foreach (EstadoPedido estado in Enum.GetValues<EstadoPedido>())
        {
            ArregloDinamico<ResumenPedido> pedidos = _sistema.Ventas.Pedidos(estado);
            totalPedidos += pedidos.Cantidad;
            if (estado is not (Dominio.Ventas.EstadoPedido.Cancelado or Dominio.Ventas.EstadoPedido.Devuelto))
            {
                foreach (ResumenPedido p in pedidos) { ingresos += p.Total; }
            }
            if (pedidos.Cantidad > 0)
            {
                porEstado.Append(porEstado.Length == 0 ? "" : " · ").Append(NombreEstado(estado)).Append(' ').Append(pedidos.Cantidad);
            }
        }
        t.Append("Pedidos: ").Append(totalPedidos).Append(" (").Append(porEstado).Append(")\n");
        t.Append("Ingresos vigentes: ").Append(Dinero(ingresos)).Append(" (sin cancelados ni devueltos)\n");
        t.Append("En cola de despacho: ").Append(_sistema.Despacho.Pendientes).Append(" pedido(s)\n");

        int vehiculos = 0;
        double ocupacionTotal = 0;
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            vehiculos++;
            ocupacionTotal += Ocupacion(v);
        }
        t.Append("Vehículos: ").Append(vehiculos).Append(", ocupación promedio ").Append((vehiculos == 0 ? 0 : ocupacionTotal / vehiculos).ToString("P0", Mx)).Append('\n');

        int rutas = 0;
        double minutos = 0, km = 0;
        foreach (RutaPlanificada r in _sistema.Rutas.RutasActivas())
        {
            rutas++;
            minutos += r.CostoTotal;
            km += r.DistanciaTotalKm;
        }
        t.Append("Rutas activas: ").Append(rutas);
        if (rutas > 0)
        {
            t.Append(" (").Append(Numero(minutos)).Append(" min, ").Append(Numero(km, "0.0")).Append(" km en total)");
        }
        t.Append('\n');

        int cerrados = 0;
        foreach (AristaVial a in _sistema.Rutas.Tramos()) { if (!a.Habilitada) { cerrados++; } }
        t.Append("Tramos cerrados: ").Append(cerrados).Append('\n');

        int bajos = ContarStockBajo();
        t.Append("Productos con existencias bajo el mínimo: ").Append(bajos).Append(bajos > 0 ? " ⚠" : "");

        return new RespuestaAsistente(Intencion.ResumenGeneral, t.ToString(),
            new[] { "¿Qué sigue en la cola de despacho?", "¿Qué productos tienen stock bajo?", "¿Cuánto hemos vendido?", "¿Qué rutas están activas?" });
    }

    // ── Pedidos ──

    private RespuestaAsistente ConsultarPedido(long? idPedido)
    {
        if (!idPedido.HasValue)
        {
            return PedirDato(Intencion.EstadoPedido, "¿Qué pedido quiere consultar? Escriba el folio (PED-000003) o el número del pedido.", SugerenciasDePedidos("¿Cómo va el pedido {0}?"));
        }
        Pedido pedido = _sistema.Ventas.ObtenerPedido(idPedido.Value);
        StringBuilder t = new StringBuilder("📦 Pedido ").Append(pedido.Folio).Append('\n');
        t.Append("Estado: ").Append(NombreEstado(pedido.Estado)).Append('\n');
        t.Append("Cliente: ").Append(NombreCliente(pedido.IdCliente)).Append('\n');
        t.Append("Total: ").Append(Dinero(pedido.Total())).Append('\n');
        t.Append("Urgencia ").Append(pedido.Urgencia).Append(" · entrega ").Append(pedido.TipoEntrega)
         .Append(" · prioridad ").Append(CalculadoraPrioridad.Puntaje(pedido.Urgencia, pedido.TipoEntrega)).Append('\n');
        t.Append("Destino: ").Append(CodigoNodo(pedido.IdNodoDestino)).Append(" (CP ").Append(pedido.CodigoPostal).Append(")\n");
        t.Append("Creado: ").Append(pedido.FechaCreacion.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)).Append("\n\nProductos:\n");
        foreach (LineaPedido linea in pedido.Lineas())
        {
            t.Append("• ").Append(linea).Append('\n');
        }

        if (pedido.Estado == Dominio.Ventas.EstadoPedido.Pendiente)
        {
            ResumenPedido[] cola = _sistema.Despacho.PendientesPorPrioridad();
            for (int i = 0; i < cola.Length; i++)
            {
                if (cola[i].IdPedido == pedido.Id)
                {
                    t.Append("\nLugar en la cola de despacho: ").Append(i + 1).Append(" de ").Append(cola.Length).Append('\n');
                    break;
                }
            }
        }
        Paquete? paquete = PaqueteDePedido(pedido.Id);
        string[] sugerencias;
        if (paquete != null)
        {
            t.Append("\nGuía: ").Append(paquete.NumeroGuia).Append(" (").Append(NombreEnvio(paquete.Estado)).Append(')');
            Vehiculo? vehiculo = VehiculoDeEnvio(paquete.IdEnvio, out int orden);
            if (vehiculo != null)
            {
                t.Append("\nVehículo: ").Append(vehiculo.Placa).Append(orden > 0 ? $", parada {orden} de su ruta" : "");
            }
            sugerencias = new[] { $"Historial del pedido {pedido.Id}", $"Rastrear guía {paquete.NumeroGuia}", "¿Qué sigue en la cola de despacho?" };
        }
        else
        {
            sugerencias = new[] { $"Historial del pedido {pedido.Id}", "Pedidos pendientes" };
        }
        return new RespuestaAsistente(Intencion.EstadoPedido, t.ToString().TrimEnd(), sugerencias, "Ventas");
    }

    private RespuestaAsistente HistorialPedido(long? idPedido)
    {
        if (!idPedido.HasValue)
        {
            return PedirDato(Intencion.HistorialPedido, "¿De qué pedido quiere el historial? Escriba el folio o el número.", SugerenciasDePedidos("Historial del pedido {0}"));
        }
        Pedido pedido = _sistema.Ventas.ObtenerPedido(idPedido.Value);
        StringBuilder t = new StringBuilder("🕒 Historial de ").Append(pedido.Folio).Append('\n');
        foreach (HistorialEstadoPedido h in _sistema.Ventas.Historial(pedido.Id))
        {
            t.Append("• ").Append(h.Fecha.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)).Append("  ")
             .Append(h.Anterior.HasValue ? NombreEstado(h.Anterior.Value) : "—").Append(" → ").Append(NombreEstado(h.Nuevo));
            if (h.Motivo.Length > 0)
            {
                t.Append(" (").Append(h.Motivo).Append(')');
            }
            t.Append('\n');
        }
        return new RespuestaAsistente(Intencion.HistorialPedido, t.ToString().TrimEnd(), new[] { $"¿Cómo va el pedido {pedido.Id}?", "¿Cómo deshago una operación?" }, "Ventas");
    }

    private RespuestaAsistente PedidosPorEstado(EstadoPedido? estado)
    {
        if (!estado.HasValue)
        {
            StringBuilder resumen = new StringBuilder("📋 Pedidos por estado\n");
            foreach (EstadoPedido e in Enum.GetValues<EstadoPedido>())
            {
                resumen.Append("• ").Append(NombreEstado(e)).Append(": ").Append(_sistema.Ventas.Pedidos(e).Cantidad).Append('\n');
            }
            return new RespuestaAsistente(Intencion.PedidosPorEstado, resumen.ToString().TrimEnd(),
                new[] { "Pedidos pendientes", "Pedidos entregados", "Pedidos cancelados" }, "Ventas");
        }
        ArregloDinamico<ResumenPedido> pedidos = _sistema.Ventas.Pedidos(estado.Value);
        StringBuilder t = new StringBuilder("📋 Pedidos ").Append(EstadoEnPlural(estado.Value)).Append(": ").Append(pedidos.Cantidad).Append('\n');
        decimal suma = 0m;
        int mostrados = 0;
        foreach (ResumenPedido p in pedidos)
        {
            suma += p.Total;
            if (mostrados++ < MaximoListado)
            {
                t.Append("• ").Append(p.Folio).Append(" · ").Append(Dinero(p.Total)).Append(" · urgencia ").Append(p.Urgencia).Append(" · ").Append(p.TipoEntrega).Append('\n');
            }
        }
        if (pedidos.Cantidad > MaximoListado)
        {
            t.Append("… y ").Append(pedidos.Cantidad - MaximoListado).Append(" más (véalos en Ventas filtrando por estado)\n");
        }
        if (pedidos.Cantidad > 0)
        {
            t.Append("Suma: ").Append(Dinero(suma));
        }
        else
        {
            t.Append("No hay pedidos en este estado.");
        }
        string[] sugerencias = pedidos.Cantidad > 0
            ? new[] { $"¿Cómo va el pedido {pedidos[0].Folio}?", "Pedidos por estado" }
            : new[] { "Pedidos por estado" };
        return new RespuestaAsistente(Intencion.PedidosPorEstado, t.ToString().TrimEnd(), sugerencias, "Ventas");
    }

    // ── Envíos ──

    private RespuestaAsistente RastrearGuia(string? guia)
    {
        if (guia == null)
        {
            ArregloDinamico<string> sugerencias = new ArregloDinamico<string>();
            foreach (ParClaveValor<string, Paquete> par in _sistema.Memoria.IndiceGuias.Inorden())
            {
                if (sugerencias.Cantidad < 3) { sugerencias.Agregar("Rastrear guía " + par.Clave); }
            }
            return PedirDato(Intencion.RastrearGuia, "¿Qué guía quiere rastrear? Escriba el número completo, por ejemplo EL261105000006.", sugerencias.ACopia());
        }
        Paquete? paquete = _sistema.Catalogo.BuscarGuia(guia);
        if (paquete == null)
        {
            return new RespuestaAsistente(Intencion.RastrearGuia, $"No encontré la guía {guia}. Revise el número; si su envío fue cancelado ya no aparece.", new[] { "¿Qué envíos se han hecho?" }, "Inventario");
        }
        StringBuilder t = new StringBuilder("🚚 Guía ").Append(paquete.NumeroGuia).Append('\n');
        t.Append("Estado del envío: ").Append(NombreEnvio(paquete.Estado)).Append('\n');
        string folio = FolioDe(paquete.IdPedido);
        t.Append("Pedido: ").Append(folio).Append('\n');
        t.Append("Destino: ").Append(CodigoNodo(paquete.IdNodoDestino)).Append('\n');
        t.Append("Paquete: ").Append(Numero(paquete.PesoKg, "0.0")).Append(" kg · ").Append(Numero(paquete.VolumenM3, "0.000")).Append(" m³\n");
        Vehiculo? vehiculo = VehiculoDeEnvio(paquete.IdEnvio, out int orden);
        t.Append(vehiculo == null
            ? "Vehículo: aún sin asignar (sigue en la cola de despacho)."
            : $"Vehículo: {vehiculo.Placa}" + (orden > 0 ? $", parada {orden} de su ruta" : " (sin ruta planificada)"));
        return new RespuestaAsistente(Intencion.RastrearGuia, t.ToString(),
            new[] { $"¿Cómo va el pedido {paquete.IdPedido}?", vehiculo != null ? $"¿Cuál es la ruta de {vehiculo.Placa}?" : "¿Qué sigue en la cola de despacho?" }, "Inventario");
    }

    private RespuestaAsistente EnviosRealizados()
    {
        int total = 0;
        int[] porEstado = new int[Enum.GetValues<EstadoEnvio>().Length];
        StringBuilder enCamino = new StringBuilder();
        StringBuilder entregados = new StringBuilder();
        int listadosCamino = 0, listadosEntregados = 0;
        foreach (ParClaveValor<string, Paquete> par in _sistema.Memoria.IndiceGuias.Inorden())
        {
            Paquete p = par.Valor;
            total++;
            porEstado[(int)p.Estado]++;
            if (p.Estado == EstadoEnvio.Entregado && listadosEntregados++ < MaximoListado)
            {
                entregados.Append("• ").Append(p.NumeroGuia).Append(" · ").Append(FolioDe(p.IdPedido)).Append(" → ").Append(CodigoNodo(p.IdNodoDestino)).Append('\n');
            }
            else if (p.Estado is EstadoEnvio.Preparacion or EstadoEnvio.EnTransito && listadosCamino++ < MaximoListado)
            {
                Vehiculo? v = VehiculoDeEnvio(p.IdEnvio, out _);
                enCamino.Append("• ").Append(p.NumeroGuia).Append(" · ").Append(FolioDe(p.IdPedido)).Append(" · ").Append(NombreEnvio(p.Estado))
                        .Append(v != null ? " · " + v.Placa : " · sin vehículo").Append('\n');
            }
        }
        StringBuilder t = new StringBuilder("🚚 Envíos registrados: ").Append(total).Append('\n');
        foreach (EstadoEnvio e in Enum.GetValues<EstadoEnvio>())
        {
            if (porEstado[(int)e] > 0)
            {
                t.Append("• ").Append(NombreEnvio(e)).Append(": ").Append(porEstado[(int)e]).Append('\n');
            }
        }
        if (entregados.Length > 0)
        {
            t.Append("\nEntregados:\n").Append(entregados);
        }
        if (enCamino.Length > 0)
        {
            t.Append("\nEn preparación o en tránsito:\n").Append(enCamino);
        }
        return new RespuestaAsistente(Intencion.EnviosRealizados, t.ToString().TrimEnd(),
            new[] { "Rastrear una guía", "¿Qué rutas están activas?", "Pedidos entregados" }, "Despacho");
    }

    private RespuestaAsistente ColaDespacho()
    {
        ResumenPedido[] cola = _sistema.Despacho.PendientesPorPrioridad();
        if (cola.Length == 0)
        {
            return new RespuestaAsistente(Intencion.ColaDespacho, "✅ La cola de despacho está vacía: no hay pedidos pendientes.", new[] { "¿Qué envíos se han hecho?" }, "Despacho");
        }
        StringBuilder t = new StringBuilder("⏱ Cola de despacho: ").Append(cola.Length).Append(" pedido(s) pendiente(s)\n\n");
        double volumen = 0;
        for (int i = 0; i < cola.Length; i++)
        {
            ResumenPedido p = cola[i];
            volumen += p.VolumenM3;
            if (i < 5)
            {
                t.Append(i + 1).Append(". ").Append(p.Folio).Append(" · prioridad ").Append(CalculadoraPrioridad.Puntaje(p.Urgencia, p.TipoEntrega))
                 .Append(" (urgencia ").Append(p.Urgencia).Append(", ").Append(p.TipoEntrega).Append(") · ").Append(Numero(p.VolumenM3, "0.000")).Append(" m³\n");
            }
        }
        if (cola.Length > 5)
        {
            t.Append("… y ").Append(cola.Length - 5).Append(" más\n");
        }
        t.Append("\nVolumen total en espera: ").Append(Numero(volumen, "0.000")).Append(" m³\nSale primero ").Append(cola[0].Folio).Append('.');
        return new RespuestaAsistente(Intencion.ColaDespacho, t.ToString(),
            new[] { $"¿Cómo va el pedido {cola[0].Folio}?", "¿Cómo se calcula la prioridad?", "¿Cómo está la carga de los vehículos?" }, "Despacho");
    }

    // ── Vehículos y rutas ──

    private RespuestaAsistente Vehiculos(Vehiculo? vehiculo)
    {
        if (vehiculo != null)
        {
            StringBuilder d = new StringBuilder("🚛 ").Append(vehiculo.Placa).Append(" · ").Append(vehiculo.Descripcion).Append('\n');
            d.Append("Almacén base: ").Append(NombreAlmacen(vehiculo.IdAlmacenBase)).Append('\n');
            d.Append("Volumen: ").Append(Numero(vehiculo.VolumenUsadoM3)).Append(" / ").Append(Numero(vehiculo.CapacidadVolumenM3)).Append(" m³ (libre ").Append(Numero(vehiculo.VolumenLibreM3)).Append(")\n");
            d.Append("Peso: ").Append(Numero(vehiculo.PesoUsadoKg, "0.0")).Append(" / ").Append(Numero(vehiculo.CapacidadPesoKg, "0")).Append(" kg (libre ").Append(Numero(vehiculo.PesoLibreKg, "0.0")).Append(")\n");
            d.Append("Ocupación: ").Append(Barra(Ocupacion(vehiculo))).Append(' ').Append(Ocupacion(vehiculo).ToString("P0", Mx)).Append('\n');
            RutaPlanificada? ruta = _sistema.Memoria.Ruteador.BuscarPorVehiculo(vehiculo.Id);
            d.Append(ruta == null ? "Sin ruta planificada." : $"Ruta activa: {ruta.CantidadParadas} parada(s), {Numero(ruta.CostoTotal)} min, {Numero(ruta.DistanciaTotalKm, "0.0")} km.");
            return new RespuestaAsistente(Intencion.Vehiculos, d.ToString(), new[] { $"¿Cuál es la ruta de {vehiculo.Placa}?", "¿Cómo está la carga de los vehículos?" }, "Despacho");
        }
        StringBuilder t = new StringBuilder("🚛 Flota y carga actual\n");
        string? primeraPlaca = null;
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            primeraPlaca ??= v.Placa;
            t.Append("• ").Append(v.Placa).Append("  ").Append(Barra(Ocupacion(v))).Append(' ').Append(Ocupacion(v).ToString("P0", Mx))
             .Append(" · ").Append(Numero(v.VolumenUsadoM3)).Append('/').Append(Numero(v.CapacidadVolumenM3)).Append(" m³ · ")
             .Append(Numero(v.PesoUsadoKg, "0")).Append('/').Append(Numero(v.CapacidadPesoKg, "0")).Append(" kg\n");
        }
        t.Append("\nLa ocupación es el mayor porcentaje entre volumen y peso.");
        return new RespuestaAsistente(Intencion.Vehiculos, t.ToString(),
            primeraPlaca == null ? Array.Empty<string>() : new[] { $"Detalle de {primeraPlaca}", "¿Qué rutas están activas?", "¿Qué es First-Fit Decreasing?" }, "Despacho");
    }

    private RespuestaAsistente RutaVehiculo(Vehiculo? vehiculo)
    {
        if (vehiculo == null)
        {
            ArregloDinamico<string> sugerencias = new ArregloDinamico<string>();
            foreach (RutaPlanificada r in _sistema.Rutas.RutasActivas())
            {
                Vehiculo? v = VehiculoPorId(r.IdVehiculo);
                if (v != null && sugerencias.Cantidad < 4) { sugerencias.Agregar($"¿Cuál es la ruta de {v.Placa}?"); }
            }
            return PedirDato(Intencion.RutaVehiculo, "¿De qué vehículo? Escriba su placa, por ejemplo CLM-101.", sugerencias.ACopia());
        }
        RutaPlanificada? ruta = _sistema.Memoria.Ruteador.BuscarPorVehiculo(vehiculo.Id);
        if (ruta == null)
        {
            return new RespuestaAsistente(Intencion.RutaVehiculo,
                $"{vehiculo.Placa} no tiene una ruta planificada. Puede crearla en Rutas → elija el vehículo → «Planificar ruta».",
                new[] { "¿Qué rutas están activas?", $"Detalle de {vehiculo.Placa}" }, "Rutas");
        }
        HojaDeRuta hoja = _sistema.Rutas.HojaDeRuta(ruta.IdRuta);
        StringBuilder t = new StringBuilder("🗺 Ruta de ").Append(vehiculo.Placa).Append(" desde ").Append(hoja.Origen).Append('\n');
        foreach (TramoHojaDeRuta tramo in hoja.Tramos)
        {
            t.Append(tramo.Numero).Append(". ").Append(tramo.Hasta);
            if (tramo.NumeroGuia.Length > 0)
            {
                t.Append(" (guía ").Append(tramo.NumeroGuia).Append(')');
            }
            t.Append(" · +").Append(Numero(tramo.Costo)).Append(" min · acumulado ").Append(Numero(tramo.CostoAcumulado)).Append(" min\n");
        }
        t.Append("\nTotal: ").Append(Numero(hoja.CostoTotal)).Append(" min · ").Append(Numero(hoja.DistanciaTotalKm, "0.0")).Append(" km");
        if (hoja.CantidadInalcanzables > 0)
        {
            t.Append("\n⚠ Inalcanzables: ").Append(string.Join(", ", hoja.Inalcanzables)).Append(" (hay tramos cerrados en el camino)");
        }
        return new RespuestaAsistente(Intencion.RutaVehiculo, t.ToString(), new[] { "¿Hay tramos cerrados?", "¿Qué rutas están activas?", "¿Cuánto cuestan las rutas?" }, "Rutas");
    }

    private RespuestaAsistente RutasActivas()
    {
        StringBuilder t = new StringBuilder("🗺 Rutas activas\n");
        int cantidad = 0;
        double minutos = 0, km = 0;
        string? primera = null;
        foreach (RutaPlanificada r in _sistema.Rutas.RutasActivas())
        {
            cantidad++;
            minutos += r.CostoTotal;
            km += r.DistanciaTotalKm;
            string placa = VehiculoPorId(r.IdVehiculo)?.Placa ?? $"vehículo {r.IdVehiculo}";
            primera ??= placa;
            t.Append("• ").Append(placa).Append(": ").Append(r.CantidadParadas).Append(" parada(s), ").Append(Numero(r.CostoTotal)).Append(" min, ")
             .Append(Numero(r.DistanciaTotalKm, "0.0")).Append(" km");
            if (r.CantidadInalcanzables > 0)
            {
                t.Append(" · ⚠ ").Append(r.CantidadInalcanzables).Append(" inalcanzable(s)");
            }
            t.Append('\n');
        }
        if (cantidad == 0)
        {
            return new RespuestaAsistente(Intencion.RutasActivas, "No hay rutas activas. Asigne un lote en Despacho y luego planifique la ruta del vehículo en Rutas.",
                new[] { "¿Cómo planifico la ruta de un vehículo?", "¿Qué sigue en la cola de despacho?" }, "Rutas");
        }
        t.Append("\nTotal: ").Append(cantidad).Append(" ruta(s), ").Append(Numero(minutos)).Append(" min y ").Append(Numero(km, "0.0")).Append(" km.");
        return new RespuestaAsistente(Intencion.RutasActivas, t.ToString(),
            new[] { $"¿Cuál es la ruta de {primera}?", "¿Hay tramos cerrados?", "¿Cuánto cuestan las rutas?" }, "Rutas");
    }

    private RespuestaAsistente CaminoEntreNodos(EntidadesMensaje e)
    {
        if (e.CantidadNodos < 2)
        {
            string falta = e.CantidadNodos == 1 ? $"Solo reconocí {e.Nodo(0).Codigo}. " : "";
            return PedirDato(Intencion.CaminoEntreNodos, falta + "Indique origen y destino con sus códigos, por ejemplo «de ALM-NTE a DOM-05».",
                new[] { "¿Cuánto tarda de ALM-NTE a DOM-05?", "¿Cuánto tarda de ALM-SUR a DOM-04?" });
        }
        NodoDistribucion origen = e.Nodo(0), destino = e.Nodo(1);
        ResultadoDijkstra r = _sistema.Rutas.CalcularDesde(origen.Id, registrarTraza: false);
        ResultadoCamino camino = r.CaminoA(destino.Indice);
        if (!camino.Alcanzable)
        {
            return new RespuestaAsistente(Intencion.CaminoEntreNodos,
                $"⚠ {destino.Codigo} es inalcanzable desde {origen.Codigo}: no hay un camino con tramos abiertos.",
                new[] { "¿Hay tramos cerrados?" }, "Rutas");
        }
        StringBuilder recorrido = new StringBuilder();
        foreach (int indice in camino.Nodos)
        {
            recorrido.Append(recorrido.Length == 0 ? "" : " → ").Append(_sistema.Memoria.Grafo.NodoEn(indice).Codigo);
        }
        string texto = $"🧭 Camino más rápido de {origen.Codigo} a {destino.Codigo}\n{recorrido}\n\n" +
                       $"Tiempo: {Numero(camino.CostoTotal)} min\nDistancia: {Numero(r.DistanciaKmA(destino.Indice, _sistema.Memoria.Grafo), "0.0")} km\n" +
                       $"Paradas intermedias: {Math.Max(0, camino.Longitud - 2)}\n\nCalculado con Dijkstra sobre los tramos abiertos.";
        return new RespuestaAsistente(Intencion.CaminoEntreNodos, texto,
            new[] { $"¿Cuánto tarda de {destino.Codigo} a {origen.Codigo}?", "¿Qué es Dijkstra?", "¿Hay tramos cerrados?" }, "Rutas");
    }

    private RespuestaAsistente TramosCerrados(long? idTramo)
    {
        if (idTramo.HasValue)
        {
            AristaVial? tramo = _sistema.Memoria.Grafo.BuscarTramo(idTramo.Value);
            if (tramo == null)
            {
                return new RespuestaAsistente(Intencion.TramosCerrados, $"No existe el tramo {idTramo.Value}.", new[] { "¿Hay tramos cerrados?" }, "Rutas");
            }
            string estado = tramo.Habilitada ? "abierto" : "CERRADO";
            return new RespuestaAsistente(Intencion.TramosCerrados,
                $"Tramo {tramo.IdTramo}: {tramo.Origen.Codigo} → {tramo.Destino.Codigo}\nEstado: {estado}\nCosto: {Numero(tramo.Costo)} min · {Numero(tramo.DistanciaKm, "0.0")} km",
                new[] { "¿Hay tramos cerrados?", "¿Cómo planifico la ruta de un vehículo?" }, "Rutas");
        }
        StringBuilder t = new StringBuilder();
        int cerrados = 0, total = 0;
        foreach (AristaVial a in _sistema.Rutas.Tramos())
        {
            total++;
            if (!a.Habilitada)
            {
                cerrados++;
                t.Append("• Tramo ").Append(a.IdTramo).Append(": ").Append(a.Origen.Codigo).Append(" → ").Append(a.Destino.Codigo).Append('\n');
            }
        }
        string texto = cerrados == 0
            ? $"✅ Todos los tramos están abiertos ({total} en la red)."
            : $"🚧 Tramos cerrados: {cerrados} de {total}\n{t}\nLos destinos que solo se alcanzan por ellos quedan inalcanzables. Puede reabrirlos en Rutas.";
        return new RespuestaAsistente(Intencion.TramosCerrados, texto.TrimEnd(), new[] { "¿Qué rutas están activas?", "¿Cómo cierro o abro un tramo?" }, "Rutas");
    }

    // ── Inventario ──

    private RespuestaAsistente Producto(string? sku, string? termino)
    {
        if (sku != null)
        {
            Electrodomestico? producto = _sistema.Catalogo.BuscarPorSku(sku);
            return producto == null
                ? new RespuestaAsistente(Intencion.Producto, $"No encontré el SKU {sku}, o está dado de baja.", new[] { "¿Qué productos tienen stock bajo?" }, "Inventario")
                : DetalleProducto(producto);
        }
        if (termino != null)
        {
            // Primero por nombre («lavadora» no debe traer la secadora); si nada coincide, por marca o categoría.
            ArregloDinamico<Electrodomestico> coincidencias = new ArregloDinamico<Electrodomestico>();
            foreach (Electrodomestico p in _sistema.Catalogo.RecorrerInorden())
            {
                if (ExtractorEntidades.CoincideConNombre(p, termino, soloNombre: true)) { coincidencias.Agregar(p); }
            }
            if (coincidencias.Cantidad == 0)
            {
                foreach (Electrodomestico p in _sistema.Catalogo.RecorrerInorden())
                {
                    if (ExtractorEntidades.CoincideConNombre(p, termino)) { coincidencias.Agregar(p); }
                }
            }
            if (coincidencias.Cantidad == 1)
            {
                return DetalleProducto(coincidencias[0]);
            }
            if (coincidencias.Cantidad > 1)
            {
                StringBuilder t = new StringBuilder("🔎 Encontré ").Append(coincidencias.Cantidad).Append(" productos para «").Append(termino).Append("»:\n");
                ArregloDinamico<string> sugerencias = new ArregloDinamico<string>();
                for (int i = 0; i < coincidencias.Cantidad && i < MaximoListado; i++)
                {
                    Electrodomestico p = coincidencias[i];
                    t.Append("• ").Append(p.Sku).Append(" · ").Append(p.Nombre).Append(" (").Append(p.Marca).Append(") · ").Append(Dinero(p.Precio)).Append('\n');
                    if (sugerencias.Cantidad < 3) { sugerencias.Agregar("Existencias de " + p.Sku); }
                }
                return new RespuestaAsistente(Intencion.Producto, t.ToString().TrimEnd(), sugerencias.ACopia(), "Inventario");
            }
        }
        return PedirDato(Intencion.Producto, "¿Qué producto? Escriba su SKU (por ejemplo LAV-BRI-001) o parte del nombre, como «lavadora» o «pantalla».",
            new[] { "Precio de la lavadora", "Existencias de REF-NOR-001", "¿Qué productos tienen stock bajo?" });
    }

    private RespuestaAsistente DetalleProducto(Electrodomestico producto)
    {
        StringBuilder t = new StringBuilder("🏷 ").Append(producto.Sku).Append(" · ").Append(producto.Nombre).Append('\n');
        t.Append(producto.Marca).Append(" · ").Append(producto.Categoria).Append('\n');
        t.Append("Precio vigente: ").Append(Dinero(producto.Precio)).Append('\n');
        t.Append("Peso ").Append(Numero(producto.PesoKg, "0.0")).Append(" kg · volumen ").Append(Numero(producto.VolumenM3, "0.000")).Append(" m³\n\nExistencias:\n");
        int total = 0;
        foreach (ExistenciaAlmacen ex in _sistema.Catalogo.Existencias(producto.Sku))
        {
            total += ex.Stock;
            t.Append("• ").Append(ex.Almacen).Append(": ").Append(ex.Stock).Append(" (mín. ").Append(ex.StockMinimo).Append(')')
             .Append(ex.Stock <= ex.StockMinimo ? " ⚠ bajo el mínimo" : "").Append('\n');
        }
        t.Append("Total: ").Append(total).Append(" pieza(s)");
        return new RespuestaAsistente(Intencion.Producto, t.ToString(), new[] { "¿Qué productos tienen stock bajo?", "¿Cómo cambio un precio?" }, "Inventario");
    }

    private RespuestaAsistente StockBajo()
    {
        StringBuilder t = new StringBuilder();
        int cantidad = 0;
        foreach (Electrodomestico p in _sistema.Catalogo.RecorrerInorden())
        {
            foreach (ExistenciaAlmacen ex in _sistema.Catalogo.Existencias(p.Sku))
            {
                if (ex.Stock <= ex.StockMinimo)
                {
                    cantidad++;
                    t.Append("• ").Append(p.Sku).Append(" ").Append(p.Nombre).Append(" — ").Append(ex.Almacen).Append(": ").Append(ex.Stock)
                     .Append(" (mín. ").Append(ex.StockMinimo).Append(")\n");
                }
            }
        }
        string texto = cantidad == 0
            ? "✅ Ningún producto está bajo su existencia mínima."
            : $"⚠ Existencias en o bajo el mínimo: {cantidad}\n{t}\nConviene reabastecer estos productos en esos almacenes.";
        return new RespuestaAsistente(Intencion.StockBajo, texto.TrimEnd(), new[] { "Dame un resumen general", "¿Cómo agrego un producto?" }, "Inventario");
    }

    private int ContarStockBajo()
    {
        int cantidad = 0;
        foreach (Electrodomestico p in _sistema.Catalogo.RecorrerInorden())
        {
            foreach (ExistenciaAlmacen ex in _sistema.Catalogo.Existencias(p.Sku))
            {
                if (ex.Stock <= ex.StockMinimo) { cantidad++; }
            }
        }
        return cantidad;
    }

    // ── Ventas, costos y clientes ──

    private RespuestaAsistente VentasEIngresos()
    {
        decimal vigentes = 0m, perdidos = 0m;
        int cuentaVigentes = 0, cuentaPerdidos = 0;
        ArregloDinamico<string> skus = new ArregloDinamico<string>();
        ArregloDinamico<decimal> importes = new ArregloDinamico<decimal>();
        foreach (EstadoPedido estado in Enum.GetValues<EstadoPedido>())
        {
            bool perdido = estado is Dominio.Ventas.EstadoPedido.Cancelado or Dominio.Ventas.EstadoPedido.Devuelto;
            foreach (ResumenPedido r in _sistema.Ventas.Pedidos(estado))
            {
                if (perdido)
                {
                    perdidos += r.Total;
                    cuentaPerdidos++;
                    continue;
                }
                vigentes += r.Total;
                cuentaVigentes++;
                foreach (LineaPedido linea in _sistema.Ventas.ObtenerPedido(r.IdPedido).Lineas())
                {
                    Acumular(skus, importes, linea.Sku, linea.Subtotal);
                }
            }
        }
        StringBuilder t = new StringBuilder("💰 Ventas\n");
        t.Append("Ingresos vigentes: ").Append(Dinero(vigentes)).Append(" en ").Append(cuentaVigentes).Append(" pedido(s)\n");
        t.Append("Ticket promedio: ").Append(Dinero(cuentaVigentes == 0 ? 0m : Math.Round(vigentes / cuentaVigentes, 2))).Append('\n');
        t.Append("Cancelados o devueltos: ").Append(cuentaPerdidos).Append(" (").Append(Dinero(perdidos)).Append(")\n");
        if (skus.Cantidad > 0)
        {
            t.Append("\nProductos que más ingresan:\n");
            for (int puesto = 1; puesto <= 3 && skus.Cantidad > 0; puesto++)
            {
                int mayor = 0;
                for (int i = 1; i < importes.Cantidad; i++) { if (importes[i] > importes[mayor]) { mayor = i; } }
                t.Append(puesto).Append(". ").Append(skus[mayor]).Append(" · ").Append(Dinero(importes[mayor])).Append('\n');
                skus.EliminarEn(mayor);
                importes.EliminarEn(mayor);
            }
        }
        return new RespuestaAsistente(Intencion.Ventas, t.ToString().TrimEnd(), new[] { "Pedidos por estado", "¿Cuánto cuestan las rutas?", "Pedidos cancelados" }, "Ventas");
    }

    private static void Acumular(ArregloDinamico<string> claves, ArregloDinamico<decimal> valores, string clave, decimal valor)
    {
        for (int i = 0; i < claves.Cantidad; i++)
        {
            if (claves[i] == clave)
            {
                decimal actual = valores.EliminarEn(i);
                valores.InsertarEn(i, actual + valor);
                return;
            }
        }
        claves.Agregar(clave);
        valores.Agregar(valor);
    }

    private RespuestaAsistente Costos()
    {
        StringBuilder t = new StringBuilder("🧾 Costos de las rutas activas\n");
        int rutas = 0, paradas = 0;
        double minutos = 0, km = 0;
        foreach (RutaPlanificada r in _sistema.Rutas.RutasActivas())
        {
            rutas++;
            paradas += r.CantidadParadas;
            minutos += r.CostoTotal;
            km += r.DistanciaTotalKm;
            t.Append("• ").Append(VehiculoPorId(r.IdVehiculo)?.Placa ?? $"vehículo {r.IdVehiculo}").Append(": ").Append(Numero(r.CostoTotal)).Append(" min, ")
             .Append(Numero(r.DistanciaTotalKm, "0.0")).Append(" km");
            if (r.CantidadParadas > 0)
            {
                t.Append(" (").Append(Numero(r.CostoTotal / r.CantidadParadas, "0.0")).Append(" min por parada)");
            }
            t.Append('\n');
        }
        if (rutas == 0)
        {
            t.Append("No hay rutas activas.\n");
        }
        else
        {
            t.Append("\nTotal: ").Append(Numero(minutos)).Append(" min y ").Append(Numero(km, "0.0")).Append(" km para ").Append(paradas).Append(" parada(s)");
            if (paradas > 0)
            {
                t.Append("; promedio ").Append(Numero(minutos / paradas, "0.0")).Append(" min por entrega");
            }
            t.Append(".\n");
        }
        t.Append("\nEl sistema mide el costo de cada tramo en minutos y kilómetros; no guarda costos en pesos de combustible ni de operación.");
        return new RespuestaAsistente(Intencion.Costos, t.ToString(), new[] { "¿Qué rutas están activas?", "¿Cuánto hemos vendido?", "¿Hay tramos cerrados?" }, "Rutas");
    }

    private RespuestaAsistente Clientes(Cliente? cliente)
    {
        if (cliente == null)
        {
            StringBuilder lista = new StringBuilder("👥 Clientes registrados\n");
            int n = 0;
            string? primero = null;
            foreach (Cliente c in _sistema.Ventas.Clientes())
            {
                n++;
                primero ??= c.Nombre;
                if (n <= MaximoListado) { lista.Append("• ").Append(c.Nombre).Append(" (CP ").Append(c.CodigoPostal).Append(")\n"); }
            }
            if (n > MaximoListado) { lista.Append("… y ").Append(n - MaximoListado).Append(" más\n"); }
            lista.Append("\nPregunte por uno: «pedidos del cliente ").Append(primero ?? "…").Append("».");
            return new RespuestaAsistente(Intencion.Clientes, lista.ToString(), primero == null ? Array.Empty<string>() : new[] { $"Pedidos del cliente {primero}" }, "Ventas");
        }
        StringBuilder t = new StringBuilder("👤 ").Append(cliente.Nombre).Append(" (CP ").Append(cliente.CodigoPostal).Append(")\n");
        int pedidos = 0;
        decimal total = 0m;
        foreach (ResumenPedido r in _sistema.Ventas.Pedidos(null))
        {
            Pedido p = _sistema.Ventas.ObtenerPedido(r.IdPedido);
            if (p.IdCliente != cliente.Id)
            {
                continue;
            }
            pedidos++;
            if (p.Estado is not (Dominio.Ventas.EstadoPedido.Cancelado or Dominio.Ventas.EstadoPedido.Devuelto)) { total += r.Total; }
            t.Append("• ").Append(p.Folio).Append(" · ").Append(NombreEstado(p.Estado)).Append(" · ").Append(Dinero(r.Total)).Append('\n');
        }
        t.Append(pedidos == 0 ? "No tiene pedidos registrados." : $"\n{pedidos} pedido(s); compras vigentes por {Dinero(total)}.");
        return new RespuestaAsistente(Intencion.Clientes, t.ToString(), new[] { "¿Cuánto hemos vendido?", "Clientes" }, "Ventas");
    }

    // ── Sistema ──

    private RespuestaAsistente UltimaOperacion()
    {
        OperacionRegistrada? tope = _sistema.Deshacer.UltimaOperacion();
        if (tope == null)
        {
            return new RespuestaAsistente(Intencion.UltimaOperacion, "No hay operaciones para deshacer.", new[] { "¿Cómo deshago una operación?" }, "Despacho");
        }
        StringBuilder t = new StringBuilder("↩ Última operación (se puede deshacer):\n").Append(tope.Descripcion()).Append("\n\nAnteriores:\n");
        int n = 0;
        foreach (OperacionRegistrada op in _sistema.Deshacer.Historial())
        {
            if (n++ == 0) { continue; }
            if (n > 5) { break; }
            t.Append("• ").Append(op.Descripcion()).Append('\n');
        }
        return new RespuestaAsistente(Intencion.UltimaOperacion, t.ToString().TrimEnd(), new[] { "¿Cómo deshago una operación?" }, "Despacho");
    }

    private RespuestaAsistente EstadoBaseDatos()
    {
        StringBuilder t = new StringBuilder("🗄 Base de datos: ").Append(System.IO.Path.GetFileName(_sistema.RutaBaseDatos)).Append('\n');
        long total = 0;
        foreach (ParClaveValor<string, long> conteo in _sistema.ConteoTablas())
        {
            total += conteo.Valor;
            t.Append("• ").Append(conteo.Clave).Append(": ").Append(conteo.Valor).Append('\n');
        }
        t.Append("Total: ").Append(total.ToString("N0", Mx)).Append(" fila(s)");
        return new RespuestaAsistente(Intencion.EstadoBaseDatos, t.ToString(), new[] { "¿Dónde se guardan los datos?" }, "Estado");
    }

    // ── Auxiliares ──

    private static RespuestaAsistente PedirDato(Intencion intencion, string pregunta, string[] sugerencias) =>
        new RespuestaAsistente(intencion, pregunta, sugerencias);

    private string[] SugerenciasDePedidos(string plantilla)
    {
        ArregloDinamico<string> s = new ArregloDinamico<string>();
        foreach (ResumenPedido r in _sistema.Ventas.Pedidos(null))
        {
            if (s.Cantidad == 3) { break; }
            s.Agregar(string.Format(CultureInfo.InvariantCulture, plantilla, r.Folio));
        }
        return s.ACopia();
    }

    private static double Ocupacion(Vehiculo v) =>
        Math.Max(v.CapacidadVolumenM3 <= 0 ? 0 : v.VolumenUsadoM3 / v.CapacidadVolumenM3, v.CapacidadPesoKg <= 0 ? 0 : v.PesoUsadoKg / v.CapacidadPesoKg);

    private Paquete? PaqueteDePedido(long idPedido)
    {
        foreach (ParClaveValor<string, Paquete> par in _sistema.Memoria.IndiceGuias.Inorden())
        {
            if (par.Valor.IdPedido == idPedido) { return par.Valor; }
        }
        return null;
    }

    /// <summary>Vehículo cuya ruta activa lleva el envío; <paramref name="orden"/> es la parada (0 si no está en ruta).</summary>
    private Vehiculo? VehiculoDeEnvio(long idEnvio, out int orden)
    {
        orden = 0;
        foreach (RutaPlanificada ruta in _sistema.Rutas.RutasActivas())
        {
            foreach (ParadaPlanificada parada in ruta.Paradas)
            {
                if (parada.IdEnvio == idEnvio)
                {
                    orden = parada.Orden;
                    return VehiculoPorId(ruta.IdVehiculo);
                }
            }
            foreach (DestinoEntrega destino in ruta.Inalcanzables)
            {
                if (destino.IdEnvio == idEnvio) { return VehiculoPorId(ruta.IdVehiculo); }
            }
        }
        return null;
    }

    private Vehiculo? VehiculoPorId(long idVehiculo)
    {
        foreach (Vehiculo v in _sistema.Despacho.Vehiculos())
        {
            if (v.Id == idVehiculo) { return v; }
        }
        return null;
    }

    private string CodigoNodo(long idNodo)
    {
        int indice = _sistema.Memoria.Grafo.IndiceDe(idNodo);
        return indice < 0 ? $"nodo {idNodo}" : _sistema.Memoria.Grafo.NodoEn(indice).Codigo;
    }

    private string NombreCliente(long idCliente)
    {
        foreach (Cliente c in _sistema.Ventas.Clientes())
        {
            if (c.Id == idCliente) { return c.Nombre; }
        }
        return $"cliente {idCliente}";
    }

    private string NombreAlmacen(long idAlmacen)
    {
        foreach (Almacen a in _sistema.Ventas.Almacenes())
        {
            if (a.Id == idAlmacen) { return a.ToString(); }
        }
        return $"almacén {idAlmacen}";
    }

    private string FolioDe(long idPedido)
    {
        try
        {
            return _sistema.Ventas.ObtenerPedido(idPedido).Folio;
        }
        catch (Comun.EntidadNoEncontradaException)
        {
            return $"pedido {idPedido}";
        }
    }

    private static string NombreEstado(EstadoPedido estado) => estado switch
    {
        Dominio.Ventas.EstadoPedido.Pendiente => "Pendiente",
        Dominio.Ventas.EstadoPedido.Asignado => "Asignado",
        Dominio.Ventas.EstadoPedido.EnRuta => "En ruta",
        Dominio.Ventas.EstadoPedido.Entregado => "Entregado",
        Dominio.Ventas.EstadoPedido.Cancelado => "Cancelado",
        _ => "Devuelto"
    };

    private static string EstadoEnPlural(EstadoPedido estado) =>
        estado == Dominio.Ventas.EstadoPedido.EnRuta ? "en ruta" : NombreEstado(estado).ToLowerInvariant() + "s";

    private static string NombreEnvio(EstadoEnvio estado) => estado switch
    {
        EstadoEnvio.Preparacion => "En preparación",
        EstadoEnvio.EnTransito => "En tránsito",
        EstadoEnvio.Entregado => "Entregado",
        EstadoEnvio.Devuelto => "Devuelto",
        _ => "Cancelado"
    };
}
