<!-- Ruta: docs/git/Prompt_Subir_Commits_Fase8.md · Responsable: A (Stephanny Elizabeth Torres Romo) · Fase 8 -->

# Prompt para subir la Fase 8 (revisión y correcciones) a GitHub

Copie el bloque completo y péguelo en Claude Code abierto en la carpeta `ElectroLogistica`. El repositorio es `https://github.com/JoseLuisGaR/ElectroLogisticaProgram` y su rama base es `main` (no existe `develop`). Al 8/12/2026 el `main` remoto coincide con esta carpeta salvo los archivos de la Fase 8 listados abajo.

Los commits siguen `docs/git/Flujo_Git.md`: ramas `fix/…` y `feature/…`, mensajes `tipo(ámbito): descripción`, y una fase de **revisión** antes de la fase de **correcciones**. Cada commit deja la solución compilable.

---

```text
Sube a GitHub los cambios de la Fase 8 (revisión y correcciones) de ElectroLogística, en commits
ordenados por fase. Repositorio remoto: https://github.com/JoseLuisGaR/ElectroLogisticaProgram.git

0. Preparación
   - Comprueba si la carpeta ya es un repositorio git (`git rev-parse --is-inside-work-tree`).
     · Si NO lo es: `git init`, `git remote add origin https://github.com/JoseLuisGaR/ElectroLogisticaProgram.git`,
       `git fetch origin`, `git switch -c fix/f8-revision-lista-verificacion` y `git reset origin/main`
       (reset mixto: no toca los archivos locales; deja los cambios como diferencias sobre main).
       Comprueba con `git status` que solo aparecen como modificados o nuevos los archivos listados
       abajo (más bin/obj ignorados). Si aparece otro archivo, detente y pregúntame.
     · Si SÍ lo es: verifica el remoto con `git remote -v`, actualiza la base (`git fetch`) y crea
       la rama `fix/f8-revision-lista-verificacion` desde `origin/main`.
   - Muéstrame `git status` y confirma que la base es origin/main antes de hacer el primer commit.
   - Respeta .gitignore: no subas bin/, obj/, resultados/tmp/ ni bases temporales. datos/electro.db
     SÍ se versiona.
   - Antes de cada commit ejecuta `dotnet build ElectroLogistica.sln` (debe quedar sin advertencias).
     Antes del push final ejecuta `dotnet test ElectroLogistica.sln` (deben pasar 437 de 437).

FASE 8.1 · REVISIÓN
1. docs(fase8): hallazgos de la revisión contra la lista de verificación
   - docs/fases/Desglose_Fases_Rubrica.md
   - docs/fases/Uso_Estructuras.md

FASE 8.2 · CORRECCIONES (FIXES)
2. feat(bd): capacidad volumétrica de almacenes con CHECK y migración idempotente
   - sql/DDL.sql, sql/DML.sql, sql/ESQUEMA_FINAL.sql, datos/electro.db
   - src/Electro.Core/Datos/InicializadorBaseDatos.cs
   - src/Electro.Core/Dominio/Logistica/Almacen.cs
   - src/Electro.Core/Datos/Dao/RedDao.cs, src/Electro.Core/Datos/Dao/ContratosDao.cs,
     src/Electro.Core/Datos/Dao/RegistrosDatos.cs
   - tests/Electro.Tests/Fase7/RestriccionesCheckTests.cs
   - docs/esquema/Esquema_SQLite.md, docs/diagramas/entidad_relacion.md
   Cuerpo: corrige R-3 (inventario sin límite). Agrega InsertarTramo, ObtenerOcupacion y VolumenOcupado al DAO de red.

3. feat(auditoria): pila de auditoría de solo apilar en todos los servicios
   - src/Electro.Core/Auditoria/EventoAuditoria.cs, src/Electro.Core/Auditoria/BitacoraAuditoria.cs
   - src/Electro.Core/Servicios/ServicioVentas.cs, ServicioDeshacer.cs, ServicioDespacho.cs,
     ServicioAsignacion.cs
   Cuerpo: corrige R-4. La pila de deshacer hace pop; esta solo apila y registra también los rechazos.

4. feat(almacen): validar la capacidad al recibir mercancía con sugerencia de desborde
   - src/Electro.Core/Comun/Excepciones.cs
   - src/Electro.Core/Servicios/ServicioAlmacen.cs
   - src/Electro.Core/Servicios/ServicioCatalogo.cs
   Cuerpo: corrige R-3 y R-8. Rechazo completo dentro de la transacción; sugiere el almacén con más espacio libre.

5. feat(grafo): conectar tramos nuevos y matriz de adyacencia editable
   - src/Electro.Core/Grafos/MatrizAdyacencia.cs, GrafoLogistico.cs, ResultadoRecalculo.cs,
     RuteadorDinamico.cs
   - src/Electro.Core/Servicios/ServicioRutas.cs
   Cuerpo: corrige R-1 y R-2. TipoCambioTramo.Conexion se recalcula como una apertura.

6. feat(sistema): exponer auditoría y almacenes en la fachada, con pruebas de la Fase 8
   - src/Electro.Core/Servicios/SistemaElectro.cs
   - tests/Electro.Tests/Fase8/RedModificableTests.cs
   - tests/Electro.Tests/Fase8/CapacidadAlmacenTests.cs
   - tests/Electro.Tests/Fase8/BitacoraAuditoriaTests.cs

7. feat(ordenamiento): HeapSort y RadixSort LSD con fichas de complejidad y gráfica log-log
   - src/Electro.Core/Ordenamiento/HeapSort.cs, RadixSortLsd.cs, ComplejidadOrdenamiento.cs
   - src/Electro.Core/Rendimiento/BancoBenchmarks.cs
   - scripts/graficas.py
   - tests/Electro.Tests/Fase8/OrdenamientosEficientesTests.cs
   - tests/Electro.Tests/Fase6/EstadisticaCsvTests.cs
   Cuerpo: corrige R-5 y R-6 (script). El banco compara ahora 5 algoritmos.

8. fix(ui): números a la derecha con decimales fijos, como en una hoja de cálculo
   - src/Electro.App/Diseno/Tema.cs
   - src/Electro.App/Pestanas/PestanaVentas.cs, src/Electro.App/Pestanas/PestanaInventario.cs
   Cuerpo: corrige R-7. Dinero C2, enteros N0, peso N1, volumen y ms N3, resto N2.

9. feat(ui): conectar tramo y editor de la matriz de adyacencia en la pestaña Rutas
   - src/Electro.App/Pestanas/PestanaRutas.cs

10. feat(ui): pestañas Capacidades, Ordenamiento (gráfica logarítmica) y Auditoría
   - src/Electro.App/Diseno/GraficaLogaritmica.cs
   - src/Electro.App/Pestanas/PestanaAlmacenes.cs
   - src/Electro.App/Pestanas/PestanaOrdenamiento.cs
   - src/Electro.App/Pestanas/PestanaAuditoria.cs

11. feat(consola): escenario --red-capacidades
   - src/Electro.Consola/Escenarios/EscenarioRedYCapacidades.cs

12. docs(reporte): sección de la Fase 8, cifras de pruebas y README
   - docs/reporte/26_red_capacidades_auditoria.md, docs/reporte/00_portada.md
   - docs/reporte/01_resumen_ejecutivo.md, docs/reporte/15_plan_pruebas_resultados.md,
     docs/reporte/30_conclusiones.md, docs/reporte/50_cumplimiento_rubricas.md
   - docs/video/Guion_Video.md, README.md
   - docs/git/Prompt_Subir_Commits_Fase8.md

Cierre
   - Si al terminar `git status` muestra archivos modificados que no están en la lista, enséñamelos
     y pregúntame en qué commit van; no los subas sin preguntar.
   - Ejecuta `dotnet test ElectroLogistica.sln` y muéstrame el total.
   - Haz push de la rama: `git push -u origin fix/f8-revision-lista-verificacion`.
   - Abre un pull request hacia main con `gh pr create`, título
     «Fase 8: revisión y correcciones de la lista de verificación», y en la descripción la tabla de
     hallazgos R-1…R-8 de docs/fases/Desglose_Fases_Rubrica.md y el resultado de dotnet test.
     Pide la revisión según Flujo_Git.md (A revisa B y C; B revisa A). No hagas merge.
   - Al final dame el enlace del PR y la lista de commits (`git log --oneline origin/main..HEAD`).
```

---

**Nota sobre la autoría.** El reparto de la rúbrica pide commits equilibrados entre A, B y C. Si quieren que cada commit cuente para su responsable (columna «Responsable» de la tabla de correcciones en `docs/fases/Desglose_Fases_Rubrica.md`), cada integrante debe hacer sus commits desde su propia cuenta con `git config user.name` y `user.email` propios, en vez de subir todo una sola persona.
