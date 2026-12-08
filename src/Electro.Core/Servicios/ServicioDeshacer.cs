// Ruta: src/Electro.Core/Servicios/ServicioDeshacer.cs · Responsable: B
using System.Collections.Generic;
using Electro.Core.Auditoria;
using Electro.Core.Comun;
using Electro.Core.Datos.Dao;
using Electro.Core.Datos.Sincronizacion;
using Electro.Core.Despacho;

namespace Electro.Core.Servicios;

/// <summary>
/// Deshacer persistente (regla 5). Orden estricto: (1) leer el tope sin sacarlo; (2) ejecutar la
/// operación inversa en su propia transacción, que marca la bitácora como REVERTIDA; (3) solo
/// después del COMMIT, hacer pop y actualizar cola y flota. Si la inversa falla (por ejemplo,
/// ya no hay stock para deshacer una cancelación), la operación permanece en la pila.
/// </summary>
public sealed class ServicioDeshacer
{
    private readonly IRegistroVentasDao _ventas;
    private readonly EstadoMemoria _memoria;
    private readonly IReloj _reloj;
    private readonly BitacoraAuditoria _auditoria;

    public ServicioDeshacer(IRegistroVentasDao ventas, EstadoMemoria memoria, IReloj reloj, BitacoraAuditoria? auditoria = null)
    {
        _auditoria = auditoria ?? new BitacoraAuditoria(Validar.NoNulo(reloj, "reloj"));
        _ventas = Validar.NoNulo(ventas, "ventas");
        _memoria = Validar.NoNulo(memoria, "memoria");
        _reloj = Validar.NoNulo(reloj, "reloj");
    }

    public bool PuedeDeshacer => !_memoria.Pila.EstaVacia;

    public OperacionRegistrada? UltimaOperacion() => _memoria.Pila.EstaVacia ? null : _memoria.Pila.VerTope();

    public ResultadoReversion Deshacer()
    {
        if (_memoria.Pila.EstaVacia)
        {
            throw new EstructuraVaciaException("Pila de deshacer");
        }
        OperacionRegistrada tope = _memoria.Pila.VerTope();
        return _auditoria.Auditar(CategoriaAuditoria.Deshacer, "Deshacer " + tope.Descripcion(), () =>
        {
            ResultadoReversion resultado = _ventas.Revertir(tope, _reloj.Ahora);
            _memoria.AplicarReversion(resultado);
            return resultado;
        }, r => r.Descripcion);
    }

    /// <summary>Del tope (la más reciente) al fondo.</summary>
    public IEnumerable<OperacionRegistrada> Historial() => _memoria.Pila;
}
