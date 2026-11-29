// Ruta: src/Electro.Core/Servicios/ServicioAsignacion.cs · Responsable: A
using Electro.Core.Asignacion;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Dominio.Ventas;

namespace Electro.Core.Servicios;

/// <summary>
/// Despacho de un lote: (1) toma de la cola los pedidos de mayor prioridad (sobre una copia);
/// (2) los agrupa por almacén de origen y acomoda cada grupo con First-Fit Decreasing usando
/// solo los vehículos con base en ese almacén; (3) persiste todas las asignaciones en una
/// transacción; (4) solo tras el COMMIT los saca de la cola y suma la carga a cada vehículo.
/// Los paquetes que no caben siguen en la cola.
/// </summary>
public sealed class ServicioAsignacion
{
    private readonly IFlotaDao _flota;
    private readonly IEnvioDao _envios;
    private readonly IPedidoDao _pedidos;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;

    public ServicioAsignacion(IFlotaDao flota, IEnvioDao envios, IPedidoDao pedidos, EstadoMemoria memoria, IReloj reloj)
    {
        _flota = Validar.NoNulo(flota, "flota");
        _envios = Validar.NoNulo(envios, "envios");
        _pedidos = Validar.NoNulo(pedidos, "pedidos");
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public ResultadoAsignacion AsignarSiguienteLote(int maximoPedidos = 50)
    {
        Validar.Positivo(maximoPedidos, "maximoPedidos");
        ResumenPedido[] porPrioridad = _memoria.Cola.EnOrdenDePrioridad();
        int tamano = porPrioridad.Length < maximoPedidos ? porPrioridad.Length : maximoPedidos;

        Paquete[] paquetes = new Paquete[tamano];
        long[] almacenDe = new long[tamano];
        long[] almacenes = new long[tamano];
        int cantidad = 0;
        int distintos = 0;
        for (int i = 0; i < tamano; i++)
        {
            Paquete? paquete = _envios.ObtenerPorPedido(porPrioridad[i].IdPedido);
            Pedido? pedido = _pedidos.ObtenerPorId(porPrioridad[i].IdPedido);
            if (paquete == null || pedido == null || paquete.Estado != EstadoEnvio.Preparacion)
            {
                continue;
            }
            paquetes[cantidad] = paquete;
            almacenDe[cantidad] = pedido.IdAlmacenOrigen;
            cantidad++;
            if (!Contiene(almacenes, distintos, pedido.IdAlmacenOrigen))
            {
                almacenes[distintos++] = pedido.IdAlmacenOrigen;
            }
        }

        ResultadoAsignacion[] partes = new ResultadoAsignacion[distintos];
        for (int a = 0; a < distintos; a++)
        {
            Paquete[] grupo = new Paquete[cantidad];
            int enGrupo = 0;
            for (int i = 0; i < cantidad; i++)
            {
                if (almacenDe[i] == almacenes[a])
                {
                    grupo[enGrupo++] = paquetes[i];
                }
            }
            partes[a] = FirstFitDecreasing.Asignar(grupo, enGrupo, _memoria.Flota, almacenes[a]);
        }
        ResultadoAsignacion resultado = ResultadoAsignacion.Combinar(partes, distintos);

        if (resultado.CantidadAsignados > 0)
        {
            _flota.RegistrarAsignaciones(resultado, _reloj.Ahora);
            _memoria.AplicarAsignaciones(resultado);
        }
        return resultado;
    }

    private static bool Contiene(long[] valores, int cantidad, long buscado)
    {
        for (int i = 0; i < cantidad; i++)
        {
            if (valores[i] == buscado)
            {
                return true;
            }
        }
        return false;
    }
}
