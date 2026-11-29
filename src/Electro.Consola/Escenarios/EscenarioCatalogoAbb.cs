// Ruta: src/Electro.Consola/Escenarios/EscenarioCatalogoAbb.cs · Responsable: B
using System.Globalization;
using System.IO;
using System.Text;
using Electro.Core.Contratos;
using Electro.Core.Datos;
using Electro.Core.Datos.Dao;
using Electro.Core.Dominio.Ventas;
using Electro.Core.Estructuras.Arboles;
using Electro.Core.Estructuras.Lineales;
using Electro.Core.Servicios;

namespace Electro.Consola.Escenarios;

/// <summary>
/// Fase 4 · B: traza de la construcción balanceada del ABB con los SKU del DML (exporta
/// resultados/traza_abb.csv), búsquedas, recorridos, filtros SQL y eliminación de un nodo con
/// dos hijos (baja de producto). Trabaja sobre una copia de la base.
/// </summary>
public sealed class EscenarioCatalogoAbb : IEscenarioConsola
{
    public string Clave => "abb";

    public string Titulo => "Catálogo e indexación con ABB (traza de construcción)";

    public int Orden => 40;

    public string? ArgumentoCli => "--catalogo";

    public int Ejecutar(ContextoConsola contexto)
    {
        TextWriter o = contexto.Salida;
        string ruta = contexto.CrearCopiaDeTrabajo("escenario_catalogo");
        o.WriteLine($"Base de trabajo (copia): {ruta}");

        // 1) Traza de la construcción con la lista ordenada que devuelve SQLite.
        ArregloDinamico<Electrodomestico> productos = new CatalogoDao(new FabricaConexiones(ruta)).ObtenerActivosOrdenadosPorSku();
        ParClaveValor<string, Electrodomestico>[] pares = new ParClaveValor<string, Electrodomestico>[productos.Cantidad];
        for (int i = 0; i < pares.Length; i++)
        {
            pares[i] = new ParClaveValor<string, Electrodomestico>(productos[i].Sku, productos[i]);
        }
        ArbolBinarioBusqueda<string, Electrodomestico> arbol = new ArbolBinarioBusqueda<string, Electrodomestico>(new ComparadorTextoOrdinal());
        ArregloDinamico<PasoConstruccionAbb<string>> traza = arbol.ConstruirBalanceadoConTraza(pares, pares.Length);

        o.WriteLine();
        o.WriteLine($"1) Construcción balanceada: n = {pares.Length}, altura = {arbol.Altura()}, ⌈log₂(n+1)⌉ = {ArbolBinarioBusqueda<string, Electrodomestico>.AlturaTeoricaMinima(pares.Length)}, profundidad máxima de recursión = {arbol.ProfundidadMaximaUltimaConstruccion}");
        o.WriteLine($"   {"Paso",4} {"Prof.",5} {"Rango",9} {"Medio",5}  {"Clave (SKU)",-12} {"Lado",-10} Padre");
        StringBuilder csv = new StringBuilder("paso,profundidad,inicio,fin,medio,clave,lado,padre\n");
        foreach (PasoConstruccionAbb<string> p in traza)
        {
            o.WriteLine($"   {p.Paso,4} {p.Profundidad,5} {"[" + p.Inicio + "," + p.Fin + "]",9} {p.Medio,5}  {p.Clave,-12} {p.Lado,-10} {p.ClavePadre}");
            csv.Append(p.Paso.ToString(CultureInfo.InvariantCulture)).Append(',').Append(p.Profundidad.ToString(CultureInfo.InvariantCulture)).Append(',')
               .Append(p.Inicio.ToString(CultureInfo.InvariantCulture)).Append(',').Append(p.Fin.ToString(CultureInfo.InvariantCulture)).Append(',')
               .Append(p.Medio.ToString(CultureInfo.InvariantCulture)).Append(',').Append(p.Clave).Append(',').Append(p.Lado).Append(',').Append(p.ClavePadre).Append('\n');
        }
        string rutaCsv = Path.Combine(contexto.CarpetaResultados, "traza_abb.csv");
        File.WriteAllText(rutaCsv, csv.ToString(), new UTF8Encoding(false));
        o.WriteLine($"   Traza exportada: {rutaCsv}");

        // 2) Servicio de catálogo sobre el ABB cargado por el sistema.
        SistemaElectro sistema = SistemaElectro.Abrir(ruta);
        o.WriteLine();
        o.WriteLine("2) Búsquedas en el ABB (sin acceso a disco)");
        o.WriteLine($"   BuscarPorSku(\"lav-bri-001\") → {sistema.Catalogo.BuscarPorSku("lav-bri-001")}");
        o.WriteLine($"   BuscarPorSku(\"NO-EXISTE\")   → {(sistema.Catalogo.BuscarPorSku("NO-EXISTE") == null ? "no encontrado" : "?")}");
        o.WriteLine($"   BuscarGuia(\"EL261104000003\") → {sistema.Catalogo.BuscarGuia("EL261104000003")}");

        o.WriteLine();
        o.WriteLine("3) Recorridos (primeros 6 de cada uno)");
        o.WriteLine("   Inorden:   " + Primeros(sistema.Catalogo.RecorrerInorden()));
        o.WriteLine("   Preorden:  " + Primeros(sistema.Catalogo.RecorrerPreorden()));
        o.WriteLine("   Postorden: " + Primeros(sistema.Catalogo.RecorrerPostorden()));

        o.WriteLine();
        o.WriteLine("4) Consulta parametrizada en SQLite: precio entre $5,000 y $15,000, marca Brisa");
        foreach (Electrodomestico e in sistema.Catalogo.Filtrar(new FiltroCatalogo { PrecioMinimo = 5_000m, PrecioMaximo = 15_000m, Marca = "Brisa" }))
        {
            o.WriteLine($"   {e}");
        }

        o.WriteLine();
        string raiz = traza[0].Clave;
        o.WriteLine($"5) Eliminación de un nodo con dos hijos: baja de la raíz {raiz}");
        sistema.Catalogo.DarDeBaja(raiz);
        o.WriteLine($"   Nueva raíz: {sistema.Memoria.IndiceSku.Raiz?.Clave} (el sucesor inorden) · productos indexados: {sistema.Catalogo.CantidadSku} · altura: {sistema.Catalogo.AlturaIndiceSku}");
        o.WriteLine($"   BuscarPorSku(\"{raiz}\") → {(sistema.Catalogo.BuscarPorSku(raiz) == null ? "no encontrado (dado de baja)" : "?")}");
        return 0;
    }

    private static string Primeros(System.Collections.Generic.IEnumerable<Electrodomestico> recorrido)
    {
        StringBuilder texto = new StringBuilder();
        int i = 0;
        foreach (Electrodomestico e in recorrido)
        {
            if (i == 6)
            {
                texto.Append(", …");
                break;
            }
            texto.Append(i == 0 ? "" : ", ").Append(e.Sku);
            i++;
        }
        return texto.ToString();
    }
}
