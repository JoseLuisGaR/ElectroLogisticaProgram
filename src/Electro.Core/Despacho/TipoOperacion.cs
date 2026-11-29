// Ruta: src/Electro.Core/Despacho/TipoOperacion.cs · Responsable: B
namespace Electro.Core.Despacho;

/// <summary>Operaciones revertibles que se guardan en la pila de deshacer y en bitacora_operaciones.</summary>
public enum TipoOperacion
{
    Venta,
    Cancelacion,
    Devolucion,
    Reasignacion
}
