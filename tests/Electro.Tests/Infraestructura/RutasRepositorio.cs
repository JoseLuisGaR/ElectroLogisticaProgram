// Ruta: tests/Electro.Tests/Infraestructura/RutasRepositorio.cs · Responsable: B
using System;
using System.IO;

namespace Electro.Tests.Infraestructura;

/// <summary>Rutas del repositorio para pruebas de arquitectura y de recuperación.</summary>
public static class RutasRepositorio
{
    /// <summary>Carpeta que contiene ElectroLogistica.sln, buscada desde la salida de las pruebas.</summary>
    public static string Raiz()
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
        throw new DirectoryNotFoundException("No se encontró ElectroLogistica.sln por encima de " + AppContext.BaseDirectory);
    }

    /// <summary>Carpeta de un proyecto de código: src/&lt;nombre&gt;.</summary>
    public static string Proyecto(string nombre) => Path.Combine(Raiz(), "src", nombre);

    /// <summary>DLL de la consola copiada junto a las pruebas por la referencia de proyecto.</summary>
    public static string DllConsola() => Path.Combine(AppContext.BaseDirectory, "Electro.Consola.dll");
}
