// Ruta: src/Electro.Consola/ContextoConsola.cs · Responsable: A
using System;
using System.IO;

namespace Electro.Consola;

/// <summary>Datos compartidos por todos los escenarios: rutas, argumentos y E/S.</summary>
public sealed class ContextoConsola
{
    public const string OpcionBaseDatos = "--bd";

    public required string RutaBaseDatos { get; init; }

    public required string CarpetaResultados { get; init; }

    public required string[] Argumentos { get; init; }

    public TextWriter Salida { get; init; } = Console.Out;

    public Func<string?> LeerLinea { get; init; } = Console.ReadLine;

    /// <summary>
    /// Construye el contexto. La base es la indicada con <c>--bd ruta</c>; si no se indica, se
    /// usa <c>datos/electro.db</c> de la raíz del repositorio (la carpeta que contiene
    /// ElectroLogistica.sln) o, si no se encuentra, la carpeta del ejecutable.
    /// </summary>
    public static ContextoConsola Crear(string[] argumentos)
    {
        string raiz = BuscarRaizRepositorio() ?? AppContext.BaseDirectory;
        string? rutaIndicada = ValorDeOpcion(argumentos, OpcionBaseDatos);
        string rutaBase = rutaIndicada != null
            ? Path.GetFullPath(rutaIndicada)
            : Path.Combine(raiz, "datos", "electro.db");
        string resultados = Path.Combine(raiz, "resultados");
        Directory.CreateDirectory(resultados);
        string? carpetaBase = Path.GetDirectoryName(rutaBase);
        if (!string.IsNullOrEmpty(carpetaBase))
        {
            Directory.CreateDirectory(carpetaBase);
        }
        return new ContextoConsola
        {
            RutaBaseDatos = rutaBase,
            CarpetaResultados = resultados,
            Argumentos = argumentos
        };
    }

    /// <summary>Primer argumento con forma de comando (<c>--algo</c>), sin contar <c>--bd</c> ni su valor.</summary>
    public static string? PrimerComando(string[] argumentos)
    {
        for (int i = 0; i < argumentos.Length; i++)
        {
            if (string.Equals(argumentos[i], OpcionBaseDatos, StringComparison.OrdinalIgnoreCase))
            {
                i++;
                continue;
            }
            if (argumentos[i].StartsWith("--", StringComparison.Ordinal))
            {
                return argumentos[i];
            }
        }
        return null;
    }

    /// <summary>Argumentos posicionales que siguen al comando (por ejemplo, <c>--aleatorios 1000 42</c>).</summary>
    public string? ArgumentoPosicional(int posicion)
    {
        string? comando = PrimerComando(Argumentos);
        if (comando == null)
        {
            return null;
        }
        int indice = Array.IndexOf(Argumentos, comando) + 1 + posicion;
        if (indice < Argumentos.Length && !Argumentos[indice].StartsWith("--", StringComparison.Ordinal))
        {
            return Argumentos[indice];
        }
        return null;
    }

    /// <summary>Lee una línea mostrando un mensaje; devuelve el valor por omisión si se responde vacío.</summary>
    public string Preguntar(string mensaje, string valorPorOmision)
    {
        Salida.Write($"{mensaje} [{valorPorOmision}]: ");
        string? linea = LeerLinea();
        return string.IsNullOrWhiteSpace(linea) ? valorPorOmision : linea.Trim();
    }

    /// <summary>
    /// Copia la base a resultados/tmp/&lt;nombre&gt;.db para que un escenario que escribe no modifique
    /// la base entregable datos/electro.db. La carpeta tmp está excluida en el .gitignore.
    /// </summary>
    public string CrearCopiaDeTrabajo(string nombre)
    {
        if (!File.Exists(RutaBaseDatos))
        {
            throw new FileNotFoundException($"No existe la base {RutaBaseDatos}. Ejecute primero --crear-bd.", RutaBaseDatos);
        }
        string carpeta = Path.Combine(CarpetaResultados, "tmp");
        Directory.CreateDirectory(carpeta);
        string destino = Path.Combine(carpeta, nombre + ".db");
        File.Copy(RutaBaseDatos, destino, overwrite: true);
        return destino;
    }

    public static string? BuscarRaizRepositorio()
    {
        DirectoryInfo? directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio != null)
        {
            if (File.Exists(Path.Combine(directorio.FullName, "ElectroLogistica.sln")))
            {
                return directorio.FullName;
            }
            directorio = directorio.Parent;
        }
        return null;
    }

    private static string? ValorDeOpcion(string[] argumentos, string opcion)
    {
        for (int i = 0; i < argumentos.Length - 1; i++)
        {
            if (string.Equals(argumentos[i], opcion, StringComparison.OrdinalIgnoreCase))
            {
                return argumentos[i + 1];
            }
        }
        return null;
    }
}
