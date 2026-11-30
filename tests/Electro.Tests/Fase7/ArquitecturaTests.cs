// Ruta: tests/Electro.Tests/Fase7/ArquitecturaTests.cs · Responsable: A
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Electro.Core.Servicios;
using Electro.Tests.Infraestructura;
using Xunit;

namespace Electro.Tests.Fase7;

/// <summary>
/// Reglas de arquitectura verificadas automáticamente: Electro.App no contiene SQL ni lógica de
/// negocio; App y Consola comparten Electro.Core; Core no usa colecciones nativas ni LINQ.
/// </summary>
public class ArquitecturaTests
{
    private static string[] Fuentes(string proyecto) =>
        Directory.GetFiles(RutasRepositorio.Proyecto(proyecto), "*.cs", SearchOption.AllDirectories)
            .Where(ruta => !ruta.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                        && !ruta.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToArray();

    [Fact]
    public void App_NoContieneSqlNiAccesoADatos()
    {
        Regex sql = new Regex(@"\b(SELECT\s+.+\s+FROM|INSERT\s+INTO|UPDATE\s+\w+\s+SET|DELETE\s+FROM|CREATE\s+TABLE|PRAGMA)\b");
        string[] prohibidos = { "Microsoft.Data.Sqlite", "SqliteConnection", "SqliteCommand", "FabricaConexiones", "EjecutorTransaccional",
            "InicializadorBaseDatos", "CargadorMemoria", "Dao(", "Dao ", "ServicioRespaldo(" };
        List<string> violaciones = new List<string>();
        foreach (string archivo in Fuentes("Electro.App"))
        {
            string texto = File.ReadAllText(archivo);
            if (sql.IsMatch(texto))
            {
                violaciones.Add($"{Path.GetFileName(archivo)}: contiene SQL");
            }
            foreach (string prohibido in prohibidos)
            {
                if (texto.Contains(prohibido, StringComparison.Ordinal))
                {
                    violaciones.Add($"{Path.GetFileName(archivo)}: usa {prohibido}");
                }
            }
        }

        Assert.Empty(violaciones);
    }

    [Fact]
    public void App_SoloDeclaraVentanasPestanasYSuPuntoDeEntrada()
    {
        Regex declaracion = new Regex(@"\b(class|record|struct)\s+(\w+)");
        List<string> ajenos = new List<string>();
        foreach (string archivo in Fuentes("Electro.App"))
        {
            string texto = File.ReadAllText(archivo);
            // Diseno/ guarda solo presentación (colores, controles con estilo, diálogos): se permite
            // siempre que no use nada de Electro.Core, es decir, que no tenga dominio ni datos.
            if (Path.GetFileName(Path.GetDirectoryName(archivo)) == "Diseno")
            {
                if (texto.Contains("Electro.Core", StringComparison.Ordinal))
                {
                    ajenos.Add($"{Path.GetFileName(archivo)}: usa Electro.Core desde Diseno");
                }
                continue;
            }
            foreach (Match m in declaracion.Matches(texto))
            {
                string tipo = m.Groups[2].Value;
                // Pestana* = secciones; Panel* = paneles laterales (el asistente). Ambos solo muestran datos de Core.
                if (tipo != "Program" && tipo != "FormPrincipal" && !tipo.StartsWith("Pestana", StringComparison.Ordinal)
                    && !tipo.StartsWith("Panel", StringComparison.Ordinal))
                {
                    ajenos.Add($"{Path.GetFileName(archivo)}: {tipo}");
                }
            }
        }

        Assert.Empty(ajenos);   // ninguna clase de dominio, cálculo o persistencia vive en la ventana
    }

    [Fact]
    public void App_NoReferenciaSqliteYAmbasInterfacesCompartenCore()
    {
        string app = File.ReadAllText(Path.Combine(RutasRepositorio.Proyecto("Electro.App"), "Electro.App.csproj"));
        string consola = File.ReadAllText(Path.Combine(RutasRepositorio.Proyecto("Electro.Consola"), "Electro.Consola.csproj"));
        string core = File.ReadAllText(Path.Combine(RutasRepositorio.Proyecto("Electro.Core"), "Electro.Core.csproj"));

        Assert.DoesNotContain("<PackageReference Include=\"Microsoft.Data.Sqlite\"", app, StringComparison.Ordinal);
        Assert.Contains(@"..\Electro.Core\Electro.Core.csproj", app, StringComparison.Ordinal);
        Assert.Contains(@"..\Electro.Core\Electro.Core.csproj", consola, StringComparison.Ordinal);
        Assert.Contains("PrivateAssets=\"compile\"", core, StringComparison.Ordinal);
    }

    [Fact]
    public void Core_NoUsaColeccionesNativasNiLinqEnElCodigoFuente()
    {
        string[] prohibidos =
        {
            "List<", "Dictionary<", "HashSet<", "Queue<", "Stack<", "SortedSet<", "SortedList<", "SortedDictionary<",
            "PriorityQueue<", "LinkedList<", "ArrayList", "Hashtable", "System.Linq", "System.Collections.Concurrent",
            "System.Collections.ObjectModel", "System.Collections.Specialized", "ImmutableArray", ".ToList(", ".ToArray("
        };
        Regex usingColecciones = new Regex(@"using\s+System\.Collections(\.\w+)*\s*;");
        List<string> violaciones = new List<string>();
        foreach (string archivo in Fuentes("Electro.Core"))
        {
            string texto = File.ReadAllText(archivo);
            foreach (string prohibido in prohibidos)
            {
                if (texto.Contains(prohibido, StringComparison.Ordinal))
                {
                    violaciones.Add($"{Path.GetFileName(archivo)}: {prohibido}");
                }
            }
            foreach (Match m in usingColecciones.Matches(texto))
            {
                if (m.Value.Replace(" ", "", StringComparison.Ordinal) != "usingSystem.Collections.Generic;")
                {
                    violaciones.Add($"{Path.GetFileName(archivo)}: {m.Value}");
                }
            }
        }

        Assert.Empty(violaciones);
    }

    [Fact]
    public void Core_NingunCampoEsUnaColeccionDelFramework()
    {
        // Solo se toleran IEnumerable/IEnumerator: los genera el compilador para los iteradores con yield.
        HashSet<string> permitidos = new HashSet<string> { "IEnumerable`1", "IEnumerator`1", "IEnumerable", "IEnumerator" };
        List<string> violaciones = new List<string>();
        Assembly core = typeof(SistemaElectro).Assembly;
        foreach (Type tipo in core.GetTypes())
        {
            foreach (FieldInfo campo in tipo.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                Type t = campo.FieldType.IsArray ? campo.FieldType.GetElementType()! : campo.FieldType;
                if (t.Namespace != null && t.Namespace.StartsWith("System.Collections", StringComparison.Ordinal) && !permitidos.Contains(t.Name))
                {
                    violaciones.Add($"{tipo.FullName}.{campo.Name}: {t.FullName}");
                }
            }
        }

        Assert.Empty(violaciones);
    }

    [Fact]
    public void ImplicitUsingsDesactivadoEnTodaLaSolucion()
    {
        string propiedades = File.ReadAllText(Path.Combine(RutasRepositorio.Raiz(), "Directory.Build.props"));

        Assert.Contains("<ImplicitUsings>disable</ImplicitUsings>", propiedades, StringComparison.Ordinal);
        Assert.Contains("<Nullable>enable</Nullable>", propiedades, StringComparison.Ordinal);
    }
}

internal static class EnumerableArquitectura
{
    internal static IEnumerable<string> Where(this string[] origen, Func<string, bool> condicion)
    {
        foreach (string elemento in origen)
        {
            if (condicion(elemento))
            {
                yield return elemento;
            }
        }
    }

    internal static string[] ToArray(this IEnumerable<string> origen) => new List<string>(origen).ToArray();
}
