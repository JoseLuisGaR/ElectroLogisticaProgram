# Ruta: scripts/graficas.py · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 6
"""Genera las gráficas del reporte a partir de los CSV que exporta Electro.Consola.

Uso (desde la raíz del repositorio):
    python -m pip install -r scripts/requirements.txt
    python scripts/graficas.py                 # lee resultados/*.csv y escribe resultados/graficas/*.png
    python scripts/graficas.py --carpeta otra  # otra carpeta de resultados

Archivos de entrada (los que no existan se omiten con un aviso):
    bench_ordenamiento.csv   ->  ordenamiento_<escenario>.png, ordenamiento_comparacion.png y
                                 ordenamiento_comparacion_log.png (escala logarítmica en ambos ejes)
    bench_abb.csv            ->  abb_vs_secuencial.png y altura_abb.png
    bench_carga_masiva.csv   ->  carga_masiva.png
    bench_indices.csv        ->  indices.png

Criterios de diseño: una sola escala por panel (sin doble eje); cada algoritmo en su propio panel
con la curva empírica (línea continua con marcadores) y la teórica escalada al primer punto
(línea punteada del mismo color); colores categóricos en orden fijo por entidad; cuadrícula tenue;
texto en tinta neutra; leyenda siempre presente cuando hay más de una serie.
"""

import argparse
import csv
import os
import re
import sys

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

# Paleta categórica de referencia (orden fijo; el color sigue a la entidad, no al rango).
AZUL, NARANJA, AQUA, AMARILLO = "#2a78d6", "#eb6834", "#1baf7a", "#eda100"
MORADO, ROSA = "#7a5af5", "#d6457a"
TINTA, TINTA_SECUNDARIA, REJILLA, SUPERFICIE = "#0b0b0b", "#52514e", "#e4e3df", "#fcfcfb"

COLOR_POR_ENTIDAD = {
    "QuickSort (mediana de 3, 3 vías)": AZUL,
    "MergeSort": NARANJA,
    "HeapSort": MORADO,
    "RadixSort LSD": ROSA,
    "InsertionSort (referencia)": AQUA,
    "ABB (construcción balanceada)": AZUL,
    "ABB (inserción en orden aleatorio)": NARANJA,
    "Búsqueda secuencial (arreglo)": AQUA,
    "Inserción fila por fila (autocommit)": AZUL,
    "Inserción por lote (1 transacción)": NARANJA,
}

TEORIA_POR_ENTIDAD = {
    "QuickSort (mediana de 3, 3 vías)": ("teorica_nlogn_ms", "n log n"),
    "MergeSort": ("teorica_nlogn_ms", "n log n"),
    "HeapSort": ("teorica_nlogn_ms", "n log n"),
    "RadixSort LSD": ("teorica_n_ms", "n"),
    "InsertionSort (referencia)": ("teorica_n2_ms", "n²"),
    "ABB (construcción balanceada)": ("teorica_logn_ms", "log n"),
    "ABB (inserción en orden aleatorio)": ("teorica_logn_ms", "log n"),
    "Búsqueda secuencial (arreglo)": ("teorica_n_ms", "n"),
    "Inserción fila por fila (autocommit)": ("teorica_n_ms", "n"),
    "Inserción por lote (1 transacción)": ("teorica_n_ms", "n"),
}


def estilo():
    plt.rcParams.update({
        "figure.facecolor": SUPERFICIE,
        "axes.facecolor": SUPERFICIE,
        "axes.edgecolor": REJILLA,
        "axes.labelcolor": TINTA_SECUNDARIA,
        "axes.titlecolor": TINTA,
        "axes.titlesize": 11,
        "axes.grid": True,
        "grid.color": REJILLA,
        "grid.linewidth": 0.8,
        "xtick.color": TINTA_SECUNDARIA,
        "ytick.color": TINTA_SECUNDARIA,
        "font.size": 9.5,
        "legend.frameon": False,
        "axes.spines.top": False,
        "axes.spines.right": False,
    })


def leer(ruta):
    if not os.path.exists(ruta):
        print(f"[aviso] no existe {ruta}; se omite.")
        return []
    with open(ruta, newline="", encoding="utf-8") as archivo:
        filas = list(csv.DictReader(archivo))
    for fila in filas:
        for clave, valor in list(fila.items()):
            if clave not in ("algoritmo", "escenario"):
                try:
                    fila[clave] = float(valor)
                except (TypeError, ValueError):
                    pass
    return filas


def series(filas, campo="algoritmo"):
    """Agrupa filas por campo conservando el orden de aparición y ordena cada serie por n."""
    agrupadas = {}
    for fila in filas:
        agrupadas.setdefault(fila[campo], []).append(fila)
    for nombre in agrupadas:
        agrupadas[nombre].sort(key=lambda f: f["n"])
    return agrupadas


def color_de(nombre, posicion):
    if nombre in COLOR_POR_ENTIDAD:
        return COLOR_POR_ENTIDAD[nombre]
    return [AZUL, NARANJA, AQUA, AMARILLO][posicion % 4]


def panel(eje, filas, nombre, color, columna_teorica, etiqueta_teorica, unidad="ms"):
    n = [f["n"] for f in filas]
    medido = [f["promedio_ms"] for f in filas]
    desviacion = [f.get("desviacion_ms", 0.0) for f in filas]
    eje.errorbar(n, medido, yerr=desviacion, color=color, linewidth=2, marker="o", markersize=6,
                 capsize=3, label="Medido (promedio ± desv.)")
    if columna_teorica and columna_teorica in filas[0]:
        teorica = [f[columna_teorica] for f in filas]
        eje.plot(n, teorica, color=color, linewidth=1.5, linestyle="--", alpha=0.8,
                 label=f"Teórica {etiqueta_teorica} (ajustada al 1.er punto)")
    eje.set_title(nombre)
    eje.set_xlabel("n (elementos)")
    eje.set_ylabel(f"Tiempo ({unidad})")
    eje.ticklabel_format(axis="x", style="plain")
    eje.legend(loc="upper left", fontsize=8.5)


def nombre_archivo(texto):
    texto = texto.lower().replace("·", "-")
    reemplazos = {"á": "a", "é": "e", "í": "i", "ó": "o", "ú": "u", "ñ": "n"}
    for origen, destino in reemplazos.items():
        texto = texto.replace(origen, destino)
    return re.sub(r"[^a-z0-9]+", "_", texto).strip("_")


def guardar(figura, carpeta, nombre):
    ruta = os.path.join(carpeta, nombre)
    figura.tight_layout()
    figura.savefig(ruta, dpi=160)
    plt.close(figura)
    print(f"[ok] {ruta}")


def graficar_ordenamiento(filas, salida):
    if not filas:
        return
    por_escenario = series(filas, "escenario")
    for escenario, filas_escenario in por_escenario.items():
        por_algoritmo = series(filas_escenario)
        figura, ejes = plt.subplots(1, len(por_algoritmo), figsize=(4.6 * len(por_algoritmo), 3.8), squeeze=False)
        for i, (algoritmo, filas_algoritmo) in enumerate(por_algoritmo.items()):
            columna, etiqueta = TEORIA_POR_ENTIDAD.get(algoritmo, ("teorica_nlogn_ms", "n log n"))
            panel(ejes[0][i], filas_algoritmo, algoritmo, color_de(algoritmo, i), columna, etiqueta)
        figura.suptitle(f"Ordenamiento · {escenario}: empírico vs. teórico", color=TINTA, fontsize=12)
        guardar(figura, salida, f"ordenamiento_{nombre_archivo(escenario)}.png")

    # Comparación directa QuickSort vs. MergeSort (mismas magnitudes: una escala por panel).
    figura, ejes = plt.subplots(1, len(por_escenario), figsize=(4.4 * len(por_escenario), 3.8), squeeze=False)
    for i, (escenario, filas_escenario) in enumerate(por_escenario.items()):
        eje = ejes[0][i]
        for j, (algoritmo, filas_algoritmo) in enumerate(series(filas_escenario).items()):
            if algoritmo.startswith("InsertionSort"):
                continue
            n = [f["n"] for f in filas_algoritmo]
            eje.plot(n, [f["promedio_ms"] for f in filas_algoritmo], color=color_de(algoritmo, j),
                     linewidth=2, marker="o", markersize=6, label=algoritmo)
        eje.set_title(escenario)
        eje.set_xlabel("n (elementos)")
        eje.set_ylabel("Tiempo (ms)")
        eje.ticklabel_format(axis="x", style="plain")
        eje.legend(loc="upper left", fontsize=8.5)
    figura.suptitle("Comparativa de ordenamientos (escala lineal)", color=TINTA, fontsize=12)
    guardar(figura, salida, "ordenamiento_comparacion.png")

    # Comparativa logarítmica (log-log): todos los algoritmos, incluido InsertionSort. En log-log una
    # curva n^k es una recta de pendiente k, así se distingue a simple vista n (Radix), n log n
    # (Quick/Merge/Heap) y n² (Insertion) aunque sus tiempos difieran en órdenes de magnitud.
    figura, ejes = plt.subplots(1, len(por_escenario), figsize=(4.8 * len(por_escenario), 4.0), squeeze=False)
    for i, (escenario, filas_escenario) in enumerate(por_escenario.items()):
        eje = ejes[0][i]
        for j, (algoritmo, filas_algoritmo) in enumerate(series(filas_escenario).items()):
            n = [f["n"] for f in filas_algoritmo]
            tiempos = [max(f["promedio_ms"], 1e-4) for f in filas_algoritmo]
            eje.plot(n, tiempos, color=color_de(algoritmo, j), linewidth=2, marker="o", markersize=5, label=algoritmo)
        eje.set_xscale("log")
        eje.set_yscale("log")
        eje.set_title(escenario)
        eje.set_xlabel("n (elementos, escala log)")
        eje.set_ylabel("Tiempo (ms, escala log)")
        eje.grid(True, which="both", alpha=0.6)
        eje.legend(loc="upper left", fontsize=8)
    figura.suptitle("Comparativa de ordenamientos · escala logarítmica", color=TINTA, fontsize=12)
    guardar(figura, salida, "ordenamiento_comparacion_log.png")


def graficar_abb(filas, salida):
    if not filas:
        return
    por_algoritmo = series(filas)
    figura, ejes = plt.subplots(1, len(por_algoritmo), figsize=(4.6 * len(por_algoritmo), 3.8), squeeze=False)
    for i, (algoritmo, filas_algoritmo) in enumerate(por_algoritmo.items()):
        columna, etiqueta = TEORIA_POR_ENTIDAD.get(algoritmo, ("teorica_logn_ms", "log n"))
        panel(ejes[0][i], filas_algoritmo, algoritmo, color_de(algoritmo, i), columna, etiqueta)
    figura.suptitle("Búsqueda: ABB vs. secuencial (tiempo de 10,000 búsquedas)", color=TINTA, fontsize=12)
    guardar(figura, salida, "abb_vs_secuencial.png")

    figura, eje = plt.subplots(figsize=(6.4, 4.0))
    teorica_dibujada = False
    for i, (algoritmo, filas_algoritmo) in enumerate(por_algoritmo.items()):
        if filas_algoritmo[0].get("altura_arbol", 0) == 0:
            continue
        n = [f["n"] for f in filas_algoritmo]
        eje.plot(n, [f["altura_arbol"] for f in filas_algoritmo], color=color_de(algoritmo, i), linewidth=2,
                 marker="o", markersize=7, label=f"Altura real · {algoritmo}")
        if not teorica_dibujada:
            eje.plot(n, [f["altura_teorica"] for f in filas_algoritmo], color=TINTA_SECUNDARIA, linewidth=1.5,
                     linestyle="--", label="⌈log₂(n+1)⌉ (altura mínima)")
            teorica_dibujada = True
    eje.set_title("Altura del ABB frente a la altura mínima teórica")
    eje.set_xlabel("n (claves)")
    eje.set_ylabel("Altura (niveles)")
    eje.ticklabel_format(axis="x", style="plain")
    eje.legend(loc="upper left", fontsize=8.5)
    guardar(figura, salida, "altura_abb.png")


def graficar_carga(filas, salida):
    if not filas:
        return
    por_algoritmo = series(filas)
    figura, ejes = plt.subplots(1, len(por_algoritmo), figsize=(5.0 * len(por_algoritmo), 3.8), squeeze=False)
    for i, (algoritmo, filas_algoritmo) in enumerate(por_algoritmo.items()):
        panel(ejes[0][i], filas_algoritmo, algoritmo, color_de(algoritmo, i), "teorica_n_ms", "n")
    figura.suptitle("Carga masiva en SQLite: fila por fila vs. por lote", color=TINTA, fontsize=12)
    guardar(figura, salida, "carga_masiva.png")


def graficar_indices(filas, salida):
    if not filas:
        return
    pares = [
        ("Consulta por SKU con índice", "Consulta por SKU sin índice"),
        ("Consulta por categoría con índice", "Consulta por categoría sin índice"),
        ("Inserción por lote con índices", "Inserción por lote sin índices"),
    ]
    por_algoritmo = series(filas)
    figura, ejes = plt.subplots(2, 3, figsize=(13.5, 7.2), squeeze=False)
    for columna_panel, (con, sin) in enumerate(pares):
        for fila_panel, nombre in enumerate((con, sin)):
            if nombre not in por_algoritmo:
                ejes[fila_panel][columna_panel].set_visible(False)
                continue
            es_consulta_indexada = nombre.startswith("Consulta") and "con índice" in nombre
            columna, etiqueta = ("teorica_logn_ms", "log n") if es_consulta_indexada else ("teorica_n_ms", "n")
            panel(ejes[fila_panel][columna_panel], por_algoritmo[nombre], nombre, AZUL if fila_panel == 0 else NARANJA, columna, etiqueta)
    figura.suptitle("Efecto de los índices de SQLite (fila superior: con índice; inferior: sin índice)", color=TINTA, fontsize=12)
    guardar(figura, salida, "indices.png")


def main():
    analizador = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    raiz = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    analizador.add_argument("--carpeta", default=os.path.join(raiz, "resultados"), help="carpeta con los CSV")
    argumentos = analizador.parse_args()
    salida = os.path.join(argumentos.carpeta, "graficas")
    os.makedirs(salida, exist_ok=True)
    estilo()
    graficar_ordenamiento(leer(os.path.join(argumentos.carpeta, "bench_ordenamiento.csv")), salida)
    graficar_abb(leer(os.path.join(argumentos.carpeta, "bench_abb.csv")), salida)
    graficar_carga(leer(os.path.join(argumentos.carpeta, "bench_carga_masiva.csv")), salida)
    graficar_indices(leer(os.path.join(argumentos.carpeta, "bench_indices.csv")), salida)
    return 0


if __name__ == "__main__":
    sys.exit(main())
