// Ruta: src/Electro.Consola/IEscenarioConsola.cs · Responsable: A
namespace Electro.Consola;

/// <summary>
/// Escenario ejecutable desde el menú o por argumento de línea de comandos.
/// MenuPrincipal descubre por reflexión toda clase que lo implemente, así que agregar un
/// escenario no obliga a editar el menú (principio abierto/cerrado).
/// </summary>
public interface IEscenarioConsola
{
    /// <summary>Atajo corto para el menú (por ejemplo «buf»).</summary>
    string Clave { get; }

    string Titulo { get; }

    /// <summary>Posición en el menú.</summary>
    int Orden { get; }

    /// <summary>Argumento que lo ejecuta sin menú (por ejemplo «--buffers»); null si solo va en el menú.</summary>
    string? ArgumentoCli { get; }

    /// <summary>Ejecuta el escenario y devuelve el código de salida (0 = éxito).</summary>
    int Ejecutar(ContextoConsola contexto);
}
