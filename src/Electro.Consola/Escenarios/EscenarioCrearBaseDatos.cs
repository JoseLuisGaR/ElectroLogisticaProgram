// Ruta: src/Electro.Consola/Escenarios/EscenarioCrearBaseDatos.cs · Responsable: C
using System;
using System.IO;
using Electro.Core.Datos;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 2 · C: crea la base desde sql/DDL.sql y sql/DML.sql (embebidos en Electro.Core).
/// Uso: <c>Electro.Consola --crear-bd [--forzar] [--sin-datos] [--bd ruta.db]</c>.
/// Sin <c>--forzar</c> no sobrescribe una base existente (en el menú pregunta).
/// </summary>
public sealed class EscenarioCrearBaseDatos : IEscenarioConsola
{
    public string Clave => "bd";

    public string Titulo => "Crear la base de datos SQLite (DDL + datos de prueba)";

    public int Orden => 10;

    public string? ArgumentoCli => "--crear-bd";

    public int Ejecutar(ContextoConsola contexto)
    {
        string ruta = contexto.RutaBaseDatos;
        bool modoComando = string.Equals(ContextoConsola.PrimerComando(contexto.Argumentos), ArgumentoCli, StringComparison.OrdinalIgnoreCase);
        bool forzar = Array.Exists(contexto.Argumentos, a => a.Equals("--forzar", StringComparison.OrdinalIgnoreCase));
        bool conDatos = !Array.Exists(contexto.Argumentos, a => a.Equals("--sin-datos", StringComparison.OrdinalIgnoreCase));

        if (File.Exists(ruta) && !forzar)
        {
            if (modoComando)
            {
                contexto.Salida.WriteLine($"La base ya existe: {ruta}. Agregue --forzar para sobrescribirla.");
                return 1;
            }
            string respuesta = contexto.Preguntar($"La base {ruta} ya existe. ¿Sobrescribir? (s/n)", "n");
            if (!respuesta.Equals("s", StringComparison.OrdinalIgnoreCase))
            {
                contexto.Salida.WriteLine("Operación cancelada; la base no se modificó.");
                return 0;
            }
            forzar = true;
        }

        InicializadorBaseDatos.Crear(ruta, conDatos, sobrescribir: forzar);
        contexto.Salida.WriteLine($"Base creada: {ruta} ({(conDatos ? "con" : "sin")} datos de prueba)");
        contexto.Salida.WriteLine();
        contexto.Salida.WriteLine($"   {"Tabla",-26} {"Filas",8}");
        foreach (ConteoTabla conteo in InicializadorBaseDatos.ContarFilas(new FabricaConexiones(ruta)))
        {
            contexto.Salida.WriteLine($"   {conteo.Tabla,-26} {conteo.Filas,8}");
        }
        return 0;
    }
}
