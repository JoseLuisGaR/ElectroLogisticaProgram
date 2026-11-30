// Ruta: src/Electro.Consola/Escenarios/EscenarioRespaldo.cs · Responsable: C
using System.IO;
using Electro.Core.Datos;
using Electro.Core.Datos.Respaldo;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 7 · C: respaldo en línea con la API de backup de SQLite y verificación de integridad.
/// Uso: <c>--respaldo [destino.db]</c> (por omisión respaldos/electro_aaaammdd_hhmmss.db,
/// carpeta excluida en .gitignore).
/// </summary>
public sealed class EscenarioRespaldo : IEscenarioConsola
{
    public string Clave => "resp";

    public string Titulo => "Respaldo de la base e integridad (PRAGMA integrity_check / foreign_key_check)";

    public int Orden => 80;

    public string? ArgumentoCli => "--respaldo";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        ServicioRespaldo servicio = new ServicioRespaldo(new FabricaConexiones(contexto.RutaBaseDatos));
        string raiz = ContextoConsola.BuscarRaizRepositorio() ?? Path.GetDirectoryName(contexto.RutaBaseDatos)!;
        string destino = contexto.ArgumentoPosicional(0)
            ?? Path.Combine(raiz, "respaldos", $"electro_{System.DateTime.Now:yyyyMMdd_HHmmss}.db");

        ResultadoIntegridad origen = servicio.VerificarIntegridad();
        o.WriteLine($"Base: {contexto.RutaBaseDatos}");
        o.WriteLine($"   integrity_check: {origen.IntegrityCheck} · violaciones de llave foránea: {origen.ViolacionesLlaveForanea}");
        string ruta = servicio.Respaldar(destino);
        ResultadoIntegridad copia = new ServicioRespaldo(new FabricaConexiones(ruta)).VerificarIntegridad();
        o.WriteLine($"Respaldo: {ruta} ({new FileInfo(ruta).Length:N0} bytes)");
        o.WriteLine($"   integrity_check: {copia.IntegrityCheck} · violaciones de llave foránea: {copia.ViolacionesLlaveForanea}");
        return origen.Correcta && copia.Correcta ? 0 : 1;
    }
}
