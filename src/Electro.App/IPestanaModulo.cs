// Ruta: src/Electro.App/IPestanaModulo.cs · Responsable: A
using Electro.Core.Servicios;

namespace Electro.App;

/// <summary>
/// Pestaña de la ventana principal. FormPrincipal instancia por reflexión todo UserControl que
/// implemente esta interfaz, así cada integrante agrega su pestaña sin tocar archivos ajenos.
/// Las pestañas solo llaman a servicios de Electro.Core: sin lógica de negocio ni SQL.
/// </summary>
public interface IPestanaModulo
{
    string Titulo { get; }

    /// <summary>Posición de la pestaña (menor = más a la izquierda).</summary>
    int Orden { get; }

    void Inicializar(SistemaElectro sistema);

    /// <summary>Vuelve a leer los datos que muestra (se llama al seleccionar la pestaña).</summary>
    void Refrescar();
}
