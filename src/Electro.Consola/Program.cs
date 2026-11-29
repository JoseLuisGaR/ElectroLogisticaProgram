// Ruta: src/Electro.Consola/Program.cs · Responsable: A
using System;
using System.Text;

namespace Electro.Consola;

/// <summary>
/// Punto de entrada. Sin argumentos abre el menú; con un comando (<c>--buffers</c>,
/// <c>--crear-bd</c>, <c>--bench-orden</c>, …) ejecuta ese escenario y termina con su código.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        ContextoConsola contexto = ContextoConsola.Crear(args);
        string? comando = ContextoConsola.PrimerComando(args);
        return comando == null
            ? new MenuPrincipal().Ejecutar(contexto)
            : MenuPrincipal.EjecutarPorArgumento(comando, contexto);
    }
}
