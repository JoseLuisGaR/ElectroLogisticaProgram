<!-- Ruta: docs/reporte/00_portada.md · Responsable: C (José Luis García Robinson) -->

<!--
GENERAR EL PDF (desde docs/reporte, con Pandoc y una distribución de LaTeX con XeLaTeX, por ejemplo MiKTeX):

pandoc metadata.yaml 00_portada.md 01_resumen_ejecutivo.md 10_viabilidad_costo_beneficio.md 11_requerimientos_casos_uso.md 12_integridad_riesgos_gantt.md 13_arquitectura_uml.md 14_modelo_relacional.md 15_plan_pruebas_resultados.md 20_estructuras_lineales_buffer.md 21_despacho_deshacer_ffd.md 22_abb_catalogo.md 23_grafo_dijkstra_ruteo.md 24_ordenamiento_rendimiento.md 25_memoria_recursos.md 26_red_capacidades_auditoria.md 30_conclusiones.md 40_referencias.md 50_cumplimiento_rubricas.md --resource-path=.:../../resultados:capturas --pdf-engine=xelatex -o Reporte_Tecnico.pdf

Diagramas Mermaid: Pandoc no los dibuja por sí solo. Opción 1: instalar el filtro (npm install --global mermaid-filter)
y agregar  --filter mermaid-filter  al comando. Opción 2: exportar cada diagrama a PNG en https://mermaid.live
y reemplazar el bloque por ![Figura N](capturas/figura_n.png).
Antes de generar: sustituir cada [PEGAR RESULTADO: …] por la tabla o la imagen medida.
-->

\begin{titlepage}
\centering

**Instituto Tecnológico de Monclova**

Ingeniería en Informática

\vspace{2cm}

**ElectroLogística: aplicación de venta de electrodomésticos con gestión logística, despacho priorizado y ruteo dinámico sobre SQLite**

Reporte técnico del proyecto integrador

\vspace{1.5cm}

Stephanny Elizabeth Torres Romo (I2505386) · Perfil A: arquitectura, grafos y rendimiento

Bárbara Sofía Pérez Romo ([MATRÍCULA]) · Perfil B: despacho, estructuras lineales, ABB y QA

José Luis García Robinson (I22050340) · Perfil C: persistencia SQLite y gestión

\vspace{1.5cm}

Estructura de Datos (AED-1026) e Ingeniería de Software

3.er semestre

Docente: Rubén Riojas

\vspace{1.5cm}

Monclova, Coahuila, 25 de noviembre de 2026

\end{titlepage}

\newpage
