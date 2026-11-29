// Ruta: src/Electro.Consola/MenuPrincipal.cs · Responsable: A
using System;
using System.Collections.Generic;
using System.Reflection;
using Electro.Core.Comun;

namespace Electro.Consola;

/// <summary>Menú interactivo y despachador de comandos. Los escenarios se descubren por reflexión.</summary>
public sealed class MenuPrincipal
{
    private readonly IEscenarioConsola[] _escenarios;

    public MenuPrincipal()
    {
        _escenarios = DescubrirEscenarios();
    }

    public IReadOnlyList<IEscenarioConsola> Escenarios => _escenarios;

    /// <summary>Instancia todas las clases concretas que implementan IEscenarioConsola, ordenadas por Orden.</summary>
    public static IEscenarioConsola[] DescubrirEscenarios()
    {
        List<IEscenarioConsola> encontrados = new List<IEscenarioConsola>();
        foreach (Type tipo in typeof(MenuPrincipal).Assembly.GetTypes())
        {
            if (tipo.IsClass && !tipo.IsAbstract && typeof(IEscenarioConsola).IsAssignableFrom(tipo)
                && tipo.GetConstructor(Type.EmptyTypes) != null)
            {
                encontrados.Add((IEscenarioConsola)Activator.CreateInstance(tipo)!);
            }
        }
        encontrados.Sort((a, b) => a.Orden != b.Orden ? a.Orden.CompareTo(b.Orden) : string.CompareOrdinal(a.Clave, b.Clave));
        return encontrados.ToArray();
    }

    /// <summary>Bucle del menú. Termina con «0», «salir» o fin de la entrada estándar.</summary>
    public int Ejecutar(ContextoConsola contexto)
    {
        while (true)
        {
            MostrarMenu(contexto);
            string? opcion = contexto.LeerLinea();
            if (opcion == null)
            {
                return 0;
            }
            opcion = opcion.Trim();
            if (opcion == "0" || opcion.Equals("salir", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }
            IEscenarioConsola? escenario = Seleccionar(opcion);
            if (escenario == null)
            {
                contexto.Salida.WriteLine("Opción no válida.");
                continue;
            }
            EjecutarSeguro(escenario, contexto);
            contexto.Salida.WriteLine();
            contexto.Salida.Write("Presione Entrar para volver al menú...");
            if (contexto.LeerLinea() == null)
            {
                return 0;
            }
        }
    }

    /// <summary>Ejecuta el escenario cuyo ArgumentoCli coincide con el comando; 2 si no existe.</summary>
    public static int EjecutarPorArgumento(string comando, ContextoConsola contexto)
    {
        MenuPrincipal menu = new MenuPrincipal();
        if (comando.Equals("--ayuda", StringComparison.OrdinalIgnoreCase) || comando.Equals("--help", StringComparison.OrdinalIgnoreCase))
        {
            menu.MostrarAyuda(contexto);
            return 0;
        }
        foreach (IEscenarioConsola escenario in menu._escenarios)
        {
            if (escenario.ArgumentoCli != null && escenario.ArgumentoCli.Equals(comando, StringComparison.OrdinalIgnoreCase))
            {
                return EjecutarSeguro(escenario, contexto);
            }
        }
        contexto.Salida.WriteLine($"Comando desconocido: {comando}. Use --ayuda para ver la lista.");
        return 2;
    }

    private static int EjecutarSeguro(IEscenarioConsola escenario, ContextoConsola contexto)
    {
        contexto.Salida.WriteLine();
        contexto.Salida.WriteLine($"=== {escenario.Titulo} ===");
        try
        {
            return escenario.Ejecutar(contexto);
        }
        catch (ElectroException ex)
        {
            contexto.Salida.WriteLine($"[Regla de negocio] {ex.Message}");
            return 1;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            contexto.Salida.WriteLine($"[Error] {ex.GetType().Name}: {ex.Message}");
            return 1;
        }
    }

    private IEscenarioConsola? Seleccionar(string opcion)
    {
        if (int.TryParse(opcion, out int numero) && numero >= 1 && numero <= _escenarios.Length)
        {
            return _escenarios[numero - 1];
        }
        foreach (IEscenarioConsola escenario in _escenarios)
        {
            if (escenario.Clave.Equals(opcion, StringComparison.OrdinalIgnoreCase))
            {
                return escenario;
            }
        }
        return null;
    }

    private void MostrarMenu(ContextoConsola contexto)
    {
        contexto.Salida.WriteLine();
        contexto.Salida.WriteLine("╔══════════════════════════════════════════════════════════╗");
        contexto.Salida.WriteLine("║  ElectroLogística · Consola de escenarios y benchmarks   ║");
        contexto.Salida.WriteLine("╚══════════════════════════════════════════════════════════╝");
        contexto.Salida.WriteLine($"Base de datos: {contexto.RutaBaseDatos}");
        for (int i = 0; i < _escenarios.Length; i++)
        {
            IEscenarioConsola e = _escenarios[i];
            contexto.Salida.WriteLine($"  {i + 1,2}. [{e.Clave}] {e.Titulo}");
        }
        contexto.Salida.WriteLine("   0. Salir");
        contexto.Salida.Write("Opción (número o clave): ");
    }

    private void MostrarAyuda(ContextoConsola contexto)
    {
        contexto.Salida.WriteLine("Uso: Electro.Consola [--bd ruta.db] [comando] [argumentos]");
        contexto.Salida.WriteLine("Sin comando se abre el menú interactivo. Comandos:");
        foreach (IEscenarioConsola e in _escenarios)
        {
            if (e.ArgumentoCli != null)
            {
                contexto.Salida.WriteLine($"  {e.ArgumentoCli,-28} {e.Titulo}");
            }
        }
    }
}
