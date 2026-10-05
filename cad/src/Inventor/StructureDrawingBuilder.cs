using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Genera el plano de una estructura (subensamblaje de primer nivel): mismas 5 vistas estándar
/// que <see cref="PartDrawingBuilder"/>, pero en vez de recuperar Model Dimensions de un único
/// modelo, acota las posiciones entre sus piezas internas — **a partir de la posición real de
/// cada pieza** (bbox de su ocurrencia, leído directamente de Inventor), no de detección de
/// aristas en el papel. Cada tramo se reparte a UNA sola vista (round-robin por eje) y se
/// deduplica globalmente en espacio de modelo, así ninguna cota se repite en dos vistas.
///
/// Las DECISIONES (qué tramos medir, cómo repartirlos, qué vistas acotan cada eje, qué ángulos
/// merecen cota y dónde va su texto) viven en Core con tests (37ª tanda: patrón planner/executor,
/// igual que la Fase C de pieza) — <see cref="StructurePositionPlanner"/> y
/// <see cref="StructureAnglePlanner"/>. Esta clase es el EJECUTOR: aporta la geometría COM (bbox
/// de ocurrencias, sondeo de <c>ModelToSheetSpace</c>, curvas ancla, creación de cotas) y consume
/// esas decisiones.
/// </summary>
public class StructureDrawingBuilder
{
    /// <summary>F1a (86ª-ter): ejecutar el esquema BASELINE en las posiciones de estructura
    /// (todas desde el datum del eje — no acumula tolerancias de montaje).
    /// ⚠️ REVERTIDO A false (87ª-quater): la 1ª corrida F1a (`20260724_112025`) MIDIÓ que baseline
    /// REGRESA E01 98→85 y E03 96→91 con 3 errores `cobertura-union` — las cotas cumulativas desde
    /// el datum se CRUZAN y no se pueden colocar (cruce/sin_ancla), dejando tramos de unión sin
    /// cota. El banco (`20260723_195041`) es CHAIN (0 marcadores baseline) y cubría las uniones
    /// (98/96). CHAIN (consecutivo) es el esquema del delineante para estructuras. Reactivar solo
    /// si se garantiza cobertura de unión (p.ej. baseline SOLO donde no haya cruce) y con corrida.</summary>
    internal static bool EnableBaselineScheme = false;

    private const int    MaxCurvesScannedPerView = 4000;
    private const double MinimumEdgeLengthCm     = 0.3;

    /// <summary>
    /// ⭐ **EL FILTRO ANTI-RUIDO DE ANCLAS, EN CENTÍMETROS DE MODELO** (97ª, hallazgo perseguido por
    /// el usuario: *«¿por qué se pierde el ancla a veces?»*).
    ///
    /// **El defecto**: `MinimumEdgeLengthCm = 0,3` se compara contra la longitud **DIBUJADA** de la
    /// arista (`StartPoint`/`EndPoint` son coordenadas de HOJA), así que el criterio de «arista
    /// despreciable» cambia con la escala del plano:
    ///
    /// | Escala | 0,3 cm de papel equivalen a |
    /// |---|---|
    /// | 1:5 | 1,5 cm de modelo |
    /// | 1:10 | **3 cm** |
    /// | 1:20 | **6 cm** |
    /// | 1:50 | 15 cm |
    ///
    /// Es decir: al escalar de A2 1:10 a A3 1:20, **toda arista real de 3 a 6 cm deja de existir
    /// como ancla** —el ala de un angular, el espesor de una chapa— y con ella se pierden cotas de
    /// unión. Medido en E03: `sin_ancla` 1→2 y `cruce` 0→1 al cambiar de escala (menos candidatas ⇒
    /// menos pares entre los que buscar uno sin cruce).
    ///
    /// **El arreglo**: el umbral se declara en el MODELO y se convierte a papel con la escala de la
    /// vista, de modo que una arista de 3 cm sea despreciable —o no— **siempre**, dibuje el plano a
    /// la escala que dibuje. El suelo de <see cref="MinimumDrawnEdgeCm"/> sigue descartando lo
    /// degenerado (una arista que en papel no llega a medio milímetro no es ancla de nada).
    ///
    /// ⚠️ **A 1:10 la salida es IDÉNTICA** (3 × 0,1 = 0,3, el valor de siempre): la escala más común
    /// del banco no se mueve, y eso es lo que hace medible el resto. A 1:20 entran anclas nuevas; a
    /// 1:5 salen las de menos de 3 cm de modelo, que es lo correcto por el criterio nuevo.
    /// REVERT: false = umbral fijo de papel (comportamiento previo).
    /// </summary>
    internal static bool EnableScaleAwareAnchorFilter = true;

    /// <summary>Longitud MÍNIMA de arista, en cm de MODELO, para que cuente como ancla de montaje.
    /// 3 cm es exactamente lo que el umbral de papel valía a 1:10, la escala más común.</summary>
    // ✅ CALIBRADO POR DESCARTE (98ª, canario): 1,5 añade cruces sin ganar unión (E01 8→10 cruces,
    // banco rojo) y 4,5 da resultado idéntico con menos margen de anclas (93 vs 111 admitidas).
    // La unión fue INSENSIBLE al rango [1,5–4,5] — el umbral no era la restricción de unión.
    internal static double MinimumEdgeModelCm = 3.0;

    /// <summary>Suelo en cm de PAPEL: por debajo, la arista es degenerada y no ancla nada por larga
    /// que sea en el modelo (a 1:200 una viga de 6 m dibuja 3 cm; a 1:1000, 0,6).</summary>
    private const double MinimumDrawnEdgeCm = 0.05;
    private const double MinEdgeLengthFraction   = 0.03;
    // Máximo de anclas candidatas por extremo del tramo que considera el planner de pares (41ª):
    // con vértices hay muchas anclas casi equivalentes; 5 por extremo (25 pares) basta para
    // encontrar uno limpio sin encarecer la búsqueda.
    private const int    MaxAnchorCandidatesPerEnd = 5;

    private readonly Application _inventorApp;
    private readonly Action<string> _log;
    private readonly IPlaneProfile _profile;

    private double _minEdgeLengthCm      = 1.5;
    private double _modelClusterRadiusCm = 5.0;

    public StructureDrawingBuilder(Application inventorApp, Action<string> log, IPlaneProfile profile)
    {
        _inventorApp = inventorApp;
        _log = log;
        _profile = profile;
    }

    /// <summary>Señal de CONTACTO v1 (plan v5 Fase 1, `ContactDetector` de Core): pares de
    /// piezas cuyas cajas de mundo se tocan (hueco ≤ 1 mm) o interpenetran — las uniones
    /// reales de la estructura. Hoy es OBSERVABILIDAD (el log alimenta la calibración con el
    /// delineante); el consumidor semántico (peso crítico a las cotas entre piezas en
    /// contacto) llega cuando exista el mapeo cota→par. Cualquier fallo COM → sin señal.</summary>
    private void LogContactPairs(AssemblyDocument assembly)
    {
        try
        {
            var boxes = new List<WorldBox>();
            var names = new List<string>();
            foreach (ComponentOccurrence occ in assembly.ComponentDefinition.Occurrences)
            {
                try
                {
                    if (occ.Suppressed) continue;
                    var box = occ.RangeBox; // coordenadas ABSOLUTAS de mundo (INVENTOR_BUGS)
                    boxes.Add(new WorldBox(
                        box.MinPoint.X, box.MaxPoint.X,
                        box.MinPoint.Y, box.MaxPoint.Y,
                        box.MinPoint.Z, box.MaxPoint.Z));
                    names.Add(occ.Name);
                }
                catch { }
            }

            var contacts = ContactDetector.DetectContacts(boxes, toleranceCm: 0.1);
            if (contacts.Count > 0)
                _log($"[StructureDrawingBuilder] Contacto v1: {contacts.Count} par(es) de piezas en unión — " +
                     string.Join("; ", contacts.Take(6).Select(c => $"{names[c.A]}↔{names[c.B]}")) +
                     (contacts.Count > 6 ? "…" : "") + ".");
        }
        catch (Exception ex)
        {
            _log($"[StructureDrawingBuilder] Señal de contacto no disponible: {ex.Message}");
        }
    }

    public void Build(DrawingJob job)
    {
        if (!System.IO.File.Exists(job.Component.FullPath))
            throw new FileNotFoundException("No existe el archivo de la estructura.", job.Component.FullPath);

        var maxDimCm = Math.Max(job.Component.LengthMm,
                       Math.Max(job.Component.WidthMm, job.Component.HeightMm)) / 10.0;
        _minEdgeLengthCm      = Math.Max(1.5, maxDimCm * MinEdgeLengthFraction);
        _modelClusterRadiusCm = Math.Max(5.0, maxDimCm * 0.10);

        _log($"[StructureDrawingBuilder] Abriendo estructura: {job.Component.FileName}");
        var modelDocument = _inventorApp.Documents.Open(job.Component.FullPath, true);

        if (modelDocument is not AssemblyDocument assemblyDocument)
            throw new InvalidOperationException("La estructura no es un documento de ensamblaje.");

        DrawingLayoutHelpers.SuppressUnresolvedReferences(assemblyDocument.ComponentDefinition.Occurrences);

        LogContactPairs(assemblyDocument);

        var templatePath = DrawingLayoutHelpers.ResolveTemplatePath(_inventorApp, job.TemplatePath);

        var drawingDocument = (DrawingDocument)_inventorApp.Documents.Add(
            DocumentTypeEnum.kDrawingDocumentObject, templatePath, true);

        try
        {
            var sheet = drawingDocument.ActiveSheet;
            var (orthoScale, isoScale) = DrawingLayoutHelpers.ChooseSheetSizeAndScale(
                sheet, job.Component, _log, "[StructureDrawingBuilder]");

            // Cobertura de unión de la ÚLTIMA vuelta de la escalada de hoja (cada vuelta borra
            // vistas y cotas y vuelve a generar — solo la última describe el plano guardado).
            UnionCoverage? unionCoverage = null;

            // El NIVEL del plano, que es lo que decide el criterio de poda (montaje → cotas ·
            // conjunto → elementos propios). Se calcula ANTES de generar porque con la poda previa
            // (97ª) la decisión ocurre DENTRO de la escalada, no al final.
            var nivelPoda = DrawingLayoutHelpers.ConjuntoAcotadoEnCurso
                ? Core.Pke.PlanoLevel.Conjunto
                : Core.Pke.PlanoLevel.Montaje;

            var qualityReport = DrawingLayoutHelpers.BuildViewsAndArrangeDimensionsWithSheetEscalation(
                _inventorApp, sheet, modelDocument, job.Component, orthoScale, isoScale,
                _log, "[StructureDrawingBuilder]",
                buildViews: (sh, os, isoS) => DrawingLayoutHelpers.BuildStandardGridViews(
                    _inventorApp, sh, modelDocument, os, isoS, _log, _profile),
                produceDimensions: (orthoViews, _) =>
                {
                    _log("[StructureDrawingBuilder] Añadiendo cotas de posición entre piezas internas...");
                    var (created, coverage) = AddPositionDimensions(sheet, orthoViews, assemblyDocument, job.Component);
                    unionCoverage = coverage;
                    created.AddRange(AddAngularDimensions(sheet, orthoViews, assemblyDocument, job.Component));
                    return created;
                },
                checks: _profile.Qa,
                profile: _profile,
                prunePreLayoutLevel: nivelPoda);

            // ── PODA DE VISTAS MUDAS (96ª, petición del usuario) ─────────────────────────────────
            // Va AQUÍ y no antes: la regla es «tras la clasificación de cotas», y solo ahora se sabe
            // qué vista se llevó cada una.
            //
            // ⚠️ **El NIVEL importa y este builder sirve a DOS**: `DrawingCreator` lo reutiliza para
            // el CONJUNTO ACOTADO (D9) marcando `ConjuntoAcotadoEnCurso`. Sin distinguirlos se le
            // aplicaría al conjunto el criterio de montaje —la cota— y se borraría la Trasera, que en
            // conjunto es justo la vista con MÁS aristas exclusivas (24 medidas en el canario). El
            // usuario separó los criterios precisamente para eso:
            //   · montaje  → manda la COTA (el plano sirve para POSICIONAR)
            //   · conjunto → mandan los ELEMENTOS propios (el plano sirve para VER el ensamblaje)
            // Con `EnablePruneMuteViews = false` no hace nada. Y con `EnablePrunePreLayout = true`
            // (97ª, el orden que pidió el usuario) tampoco: para cuando llega aquí, la vista muda ni
            // se ha creado — la decisión se tomó dentro de la escalada, en cuanto hubo cotas, y la
            // rejilla se re-planificó sin ella. Este camino queda como REVERT de un interruptor.
            var podadas = DrawingLayoutHelpers.PruneMuteViews(sheet, nivelPoda, _log);
            if (podadas == 0) podadas = DrawingLayoutHelpers.PrunedPreLayoutCount;
            if (podadas > 0)
                qualityReport.Statistics["vistas_podadas"] = podadas.ToString();

            // ── 🧭 100.4: TRAZA DE COMPOSICIÓN DE LA RUTA ESTRUCTURA/CONJUNTO ────────────────────
            // El mismo instrumento que la 100.1 puso en la rejilla de pieza, sobre la rejilla
            // estándar: snapshots por etapa (planificada → política → poda persistida → secciones)
            // cruzados con el estado REAL de la hoja guardada, y cada mutación ATRIBUIDA a su
            // módulo. Una resta que ninguna etapa explica sale como «???» — un decisor que el mapa
            // no conocía es exactamente lo que la 100.4 busca. SOLO observación (log + Estadística).
            try
            {
                var s0  = DrawingLayoutHelpers.LastStdGridPlanned ?? new List<string>();
                var s1  = DrawingLayoutHelpers.LastStdGridAfterPolicy ?? s0;
                var s1b = DrawingLayoutHelpers.LastStdGridAfterSurvivors ?? s1;
                var s2  = DrawingLayoutHelpers.LastStdGridAfterSections ?? s1b;

                // La composición APLICADA se lee de la hoja, no se deduce: entre el último
                // buildViews y aquí han podido actuar la poda previa (misma vuelta) y la tardía.
                var canonicas = new[] { "Frontal", "Lateral", "Superior", "Trasera" };
                var applied = new List<string>();
                foreach (DrawingView v in sheet.DrawingViews)
                {
                    try
                    {
                        if (canonicas.Contains(v.Name, StringComparer.OrdinalIgnoreCase))
                            applied.Add(v.Name);
                    }
                    catch { }
                }

                var mutaciones = new List<string>();
                if (DrawingLayoutHelpers.LastStdGridAuthorityResolved is { } resueltas)
                {
                    // ── 🏛️ 100.5.5: VÍA DE AUTORIDAD ACTIVA — s0→resolved es RESOLUCIÓN del
                    // engine (el Perfil INFORMÓ, no mutó), y la PodaTardia aceptada por el engine
                    // se atribuye a la autoridad. La Seccion sigue siendo etapa declarada FUERA
                    // del contrato (trabajo futuro). Todo lo demás sería POST-resolución — el
                    // criterio 100.5.4: debe ser 0.
                    foreach (var v in s0.Except(resueltas, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Autoridad −{v}");
                    foreach (var v in resueltas.Except(s0, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Autoridad +{v}");
                    foreach (var v in s1b.Except(s2, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Seccion −{v}");
                    foreach (var v in s2.Except(applied, StringComparer.OrdinalIgnoreCase))
                        mutaciones.Add(
                            DrawingLayoutHelpers.LastAuthorityJudgedPrunes.Contains(v, StringComparer.OrdinalIgnoreCase)
                                ? $"Autoridad/Poda −{v}"
                                : $"??? −{v} (¡POST-resolución!)");
                    foreach (var v in applied.Except(s2, StringComparer.OrdinalIgnoreCase))
                        mutaciones.Add($"??? +{v} (¡POST-resolución!)");
                }
                else
                {
                // «Perfil/Politica» y no «Politica» a secas (medido 03-08): la etapa es
                // `EffectiveViews(profile.Views)` — el PERFIL documental decide y el conocimiento
                // solo lo sobrescribe con el consumo activo. En la corrida `_135118` el
                // `−Superior` de los 10 planos de estructura era del PERFIL (sin
                // `consumo_delineante` en el informe); etiquetarlo «Politica» afirmaba de más.
                foreach (var v in s0.Except(s1, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Perfil/Politica −{v}");
                foreach (var v in s1.Except(s1b, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Poda −{v}");
                foreach (var v in s1b.Except(s2, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Seccion −{v}");
                foreach (var v in s2.Except(applied, StringComparer.OrdinalIgnoreCase))
                    mutaciones.Add(
                        DrawingLayoutHelpers.LastPrunedPreLayoutNames.Contains(v, StringComparer.OrdinalIgnoreCase)
                            ? $"Poda −{v}"
                        : DrawingLayoutHelpers.LastPrunedLateNames.Contains(v, StringComparer.OrdinalIgnoreCase)
                            ? $"PodaTardia −{v}"
                            : $"??? −{v}");
                foreach (var v in applied.Except(s2, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"??? +{v}");
                }

                // Hallazgo 4 (29ª): el dueño es el token antes de `/` (`Autoridad/Poda` ≡ `Autoridad`).
                var modulos = mutaciones.Select(m => m.Split(' ')[0].Split('/')[0]).Distinct().Count();
                var secciones = DrawingLayoutHelpers.LastStdGridSectionLabels;
                var nota =
                    $"estructura({nivelPoda}): planned={string.Join("+", s0)} · applied={string.Join("+", applied)} · " +
                    $"mutations={mutaciones.Count}" +
                    (mutaciones.Count > 0 ? $" [{string.Join(" · ", mutaciones)}]" : "") +
                    (secciones.Count > 0 ? $" · secciones={string.Join("+", secciones)}" : "") +
                    $" · authority_conflict={(modulos > 1 ? "YES" : "no")}";
                _log($"[Composicion] {nota}");
                qualityReport.Statistics["composicion_efectiva"] = nota;
                qualityReport.Statistics["composition_decision_mutations"] = mutaciones.Count.ToString();
                qualityReport.Statistics["composition_authority_owners"] = modulos.ToString();
                if (modulos > 1)
                    qualityReport.Statistics["authority_conflict"] = "YES";
                // 100.5.5: la resolución del engine, junto a la traza (mismo par que en pieza).
                if (DrawingLayoutHelpers.LastStdGridAuthorityNote is { } notaAutoridad)
                    qualityReport.Statistics["viewauthority_estructura"] = notaAutoridad;
            }
            catch { /* la observación jamás tumba la generación */ }

            // La cobertura de unión la conoce el generador, no el analizador (que solo lee el
            // papel): se incorpora al informe y se re-puntúa — un plano de montaje con tramos sin
            // cota ya no puede puntuar 100 "vacuamente limpio" (caso E03).
            if (unionCoverage != null)
            {
                var scoreBefore = qualityReport.OverallScore;
                unionCoverage.ApplyTo(qualityReport);
                DrawingQualityAnalyzer.Rescore(qualityReport);
                if (qualityReport.OverallScore != scoreBefore)
                    _log($"[StructureDrawingBuilder] Score ajustado por cobertura de unión: {scoreBefore} → {qualityReport.OverallScore}.");
            }

            // DIAGNÓSTICO de calidad (pla_sematica.md v3 Fase 7, cableada 70ª): tras el Rescore de
            // cobertura de unión el QA de la estructura ya terminó. Aditivo puro (Estadísticas,
            // score intacto) — mismo contrato que en PartDrawingBuilder.
            QualityDiagnosisEngine.ApplyTo(qualityReport);

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(job.OutputIdwPath)!);
            drawingDocument.SaveAs(job.OutputIdwPath, true);
            job.OutputIdwPath2 = "";
            _log($"[StructureDrawingBuilder] Guardado: {job.OutputIdwPath}");

            // Vector de características del plano (plan de calibración, Fase 1) ANTES de
            // persistir el informe: además del .features.csv, vuelca sus estadísticas curadas
            // (cruces_aprox, solapes_texto, equilibrio…) en el quality.txt — más fiable de
            // observación, mismo score.
            // Propósito: un plano de estructura/conjunto SIEMPRE documenta un .iam → montaje
            // (aprendizaje a dos niveles: jamás se empareja con referencias de pieza).
            DrawingFeatureExporter.TryWrite(sheet, job.OutputIdwPath, qualityReport, _log,
                montaje: true);

            System.IO.File.WriteAllText(job.OutputIdwPath + ".quality.txt", qualityReport.ToText());
        }
        finally
        {
            CloseDrawingDocumentSafely(drawingDocument);
            CloseModelDocumentSafely(modelDocument);
            DrawingLayoutHelpers.ReleaseInventorComPressure(_inventorApp, _log);
        }
    }

    // Si el bloque try ya está propagando una excepción (p.ej. Inventor murió durante SaveAs) y
    // este Close también falla, .NET sustituye la excepción original por la de este finally —
    // se pierde la traza real del crash. Igual que CloseModelDocumentSafely: registrar y no
    // relanzar, para que la excepción que sí importa llegue intacta a InventorJobRunner.
    private void CloseDrawingDocumentSafely(DrawingDocument drawingDocument)
    {
        try
        {
            drawingDocument.Close(true);
        }
        catch (Exception ex)
        {
            _log($"[StructureDrawingBuilder] No se pudo cerrar el documento de plano: {ex.Message}");
        }
    }

    // Cerrar el documento de la estructura tras usarlo — si no, se acumula abierto en la sesión
    // de Inventor mientras se generan a continuación los planos de todas sus piezas internas
    // (mismo problema que en PartDrawingBuilder, ver CONTEXTO_PROYECTO.md §5).
    private void CloseModelDocumentSafely(Document modelDocument)
    {
        try
        {
            modelDocument.Close(true);
        }
        catch (Exception ex)
        {
            _log($"[StructureDrawingBuilder] No se pudo cerrar el documento de origen: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Cotas de posición — a partir de las piezas reales, repartidas sin duplicar
    // ─────────────────────────────────────────────────────────────────────────

    // Ancla para una cota de posición: un VÉRTICE de arista recta (inicio o fin — 41ª tanda,
    // pata 1: los bastidores de barras INCLINADAS no tienen aristas ortogonales en sus límites y
    // quedaban sin ancla; E01 30/60°, E03 45°) o un CÍRCULO/ARCO proyectado anclado por su
    // CENTRO — las piezas curvas (virolas, tubos) no tienen aristas rectas axiales pero su
    // centro proyectado ES la posición de su eje, la medida real de montaje entre piezas
    // redondas (pendiente resuelto de CONTEXTO 2026-07-06; E03 quedaba con 0 cotas por esto).
    // Pos = coordenada sobre el eje de la cadena; Perp = la otra coordenada del punto — permite
    // trazar la línea auxiliar real y comprobar cruces ANTES de crear la cota (pata 3).
    private readonly record struct AnchorCurve(DrawingCurve Curve, double Pos, double Perp, PointIntentEnum Intent);

    // Mapeo REAL modelo→papel de una vista, obtenido sondeando ModelToSheetSpace con puntos
    // unitarios — nada de suponer qué eje de modelo es "el alto": depende de la orientación del
    // modelo (Y-arriba vs Z-arriba) y costó una tubería entera con 1/0/0 cotas de posición
    // descubrirlo (E02 real: 'Frontal' proyecta X-Y, no X-Z; ver CONTEXTO_PROYECTO.md).
    private readonly record struct ViewAxisMapping(
        DrawingView View,
        double OriginPaperX, double OriginPaperY,
        double[] UnitPaperX, double[] UnitPaperY,   // por eje de modelo (0=X,1=Y,2=Z): cm de papel por cm de modelo
        List<AnchorCurve> AnchorsByX,               // anclas indexadas por su X de papel (cadenas horizontales)
        List<AnchorCurve> AnchorsByY);              // anclas indexadas por su Y de papel (cadenas verticales)

    // Estado de colocación acumulado de UNA vista: pares de aristas ya acotados y filas de
    // escalonado ocupadas. Vive fuera de AddTargetsToView desde que hay una pasada de reintento
    // (un tramo sin ancla en su vista asignada se prueba en la otra candidata): dos pasadas sobre
    // la misma vista deben compartir esta memoria o la segunda podría duplicar un par de anclas
    // o pisar una fila ya usada.
    private sealed class ViewPlacementState
    {
        public readonly HashSet<(long, long)> PlacedEdgePairs = new();
        public readonly List<List<(double Lo, double Hi)>> LevelSpans = new();
    }

    /// <summary>
    /// ⭐ **UNA COTA DE MONTAJE NO SE DESCARTA POR FALTA DE ANCLA** (97ª, orden del usuario). Si un
    /// extremo del tramo no tiene arista candidata dentro del radio del clúster, el radio se AMPLÍA
    /// por pasos — con el tope de `span/2`, porque un ancla más allá de la mitad del tramo estaría
    /// más cerca del otro extremo y la cota **mediría otra cosa**. Se agota la búsqueda; no se
    /// inventa el ancla. REVERT: false = radio único (comportamiento previo).
    /// </summary>
    internal static bool EnableAnchorSearchWidening = true;

    /// <summary>
    /// ⭐ **UN CRUCE SE RECOLOCA, NO SE BORRA** (97ª, orden del usuario). Antes, si ningún par de
    /// anclas daba geometría libre de cruces, el tramo se perdía («mejor un hueco honesto que un
    /// plano enmarañado» — criterio de la 41ª que el usuario **corrige**: una medida de montaje que
    /// falta no la ve nadie; un cruce sí lo ve el QA y lo puntúa). Ahora se sube de fila hasta
    /// <see cref="MaxCrossingRelocations"/> veces y, si aun así cruza, se coloca igualmente.
    /// REVERT: false = descartar por cruce (comportamiento previo).
    /// </summary>
    internal static bool EnableRelocateOnCrossing = true;

    /// <summary>Filas extra que se prueban para esquivar un cruce antes de aceptarlo. Cada una
    /// aleja la línea de cota un `DimensionOffsetStepCm` — que es lo que hace un delineante cuando
    /// dos cotas se pisan.</summary>
    private const int MaxCrossingRelocations = 4;

    private (List<GeneralDimension> Created, UnionCoverage Coverage) AddPositionDimensions(
        Sheet sheet, DrawingView[] orthoViews, AssemblyDocument structureDocument, InventorComponentInfo structureInfo)
    {
        var created = new List<GeneralDimension>();
        var coverage = new UnionCoverage();

        // El contrato de fila es por PLANO: se limpia al empezar sus cotas de posición (mismo
        // criterio de identidad de referencia que el resto del estado del pipeline).
        DrawingLayoutHelpers._rowContracted.Clear();

        var members = ReadDirectChildrenBoundingBoxes(structureDocument);
        if (members.Count < 2)
        {
            _log("[StructureDrawingBuilder] Menos de 2 piezas internas visibles: no hay posiciones que acotar.");
            return (created, coverage);
        }

        var centers = new[]
        {
            (structureInfo.MinXCm + structureInfo.MaxXCm) / 2.0,
            (structureInfo.MinYCm + structureInfo.MaxYCm) / 2.0,
            (structureInfo.MinZCm + structureInfo.MaxZCm) / 2.0,
        };

        // Tramos entre LÍMITES de pieza (caras min/max del bbox), no entre centros: la unión de
        // dos piezas se define por dónde EMPIEZAN y TERMINAN, y además esas posiciones sí
        // coinciden con aristas visibles del dibujo (en el centro de una pieza rara vez hay
        // arista que sirva de ancla — E01 real: 8 de 9 tramos por centros caían en sin_arista).
        // La regla (fusión + envolvente) vive en Core (StructurePositionPlanner, 37ª tanda).
        // F1a (86ª-ter): el ESQUEMA de acotación se EJECUTA (siguientes.txt motor 3). Una
        // estructura documenta MONTAJE → BASELINE: todas las posiciones salen del mismo límite
        // (datum del eje), el esquema que no acumula tolerancias al montar. La cobertura de
        // unión del QA sigue midiendo los tramos de ESTE plan (anti-divergencia).
        // REVERT: EnableBaselineScheme=false → tramos consecutivos (cadena, salida previa).
        var scheme = EnableBaselineScheme
            ? Core.Dimensioning.DimensionScheme.Baseline
            : Core.Dimensioning.DimensionScheme.Chain;
        if (EnableBaselineScheme)
            _log("[StructureDrawingBuilder] Esquema de posiciones: BASELINE (desde el datum de cada eje).");

        var targetsByAxis = new[]
        {
            StructurePositionPlanner.BuildChainTargets(members.SelectMany(m => new[] { m.MinX, m.MaxX }), structureInfo.MinXCm, structureInfo.MaxXCm, scheme),
            StructurePositionPlanner.BuildChainTargets(members.SelectMany(m => new[] { m.MinY, m.MaxY }), structureInfo.MinYCm, structureInfo.MaxYCm, scheme),
            StructurePositionPlanner.BuildChainTargets(members.SelectMany(m => new[] { m.MinZ, m.MaxZ }), structureInfo.MinZCm, structureInfo.MaxZCm, scheme),
        };

        _log($"[StructureDrawingBuilder] {members.Count} piezas internas → X:{targetsByAxis[0].Count} Y:{targetsByAxis[1].Count} Z:{targetsByAxis[2].Count} tramos.");

        var mappings = new List<ViewAxisMapping>();
        foreach (var view in orthoViews)
        {
            var mapping = ProbeViewMapping(view, centers);
            if (mapping == null)
            {
                _log($"[StructureDrawingBuilder] '{view.Name}': ModelToSheetSpace no disponible — vista descartada para posiciones.");
                continue;
            }
            mappings.Add(mapping.Value);
        }

        var dimensions = sheet.DrawingDimensions.GeneralDimensions;
        // Deduplicación GLOBAL en espacio de modelo (eje, pos1, pos2): el primer tramo que se
        // coloca en una vista "gana" — así ninguna cota se repite en dos vistas.
        var dimensionedModelKeys = new HashSet<(int Axis, long, long)>();

        // Índice de mappings por nombre de vista: el planner de candidatas devuelve nombres
        // (decisión de dominio, sin COM) y el ejecutor recupera aquí el mapping para colocar.
        var mappingByName = mappings.ToDictionary(m => m.View.Name);

        // Geometría dibujada (auxiliares + línea de cota) de TODAS las cotas de posición ya
        // colocadas, POR VISTA y compartida entre los tres ejes (41ª, pata 3): los cruces reales
        // de E01 eran entre la cadena horizontal y la vertical de la MISMA vista — el planner de
        // pares comprueba contra esto antes de crear cada cota.
        var placedSegmentsByView = new Dictionary<string, List<LayoutSegment>>();
        List<LayoutSegment> SegmentsOf(string viewName) =>
            placedSegmentsByView.TryGetValue(viewName, out var list)
                ? list
                : placedSegmentsByView[viewName] = new List<LayoutSegment>();

        for (var axis = 0; axis < 3; axis++)
        {
            coverage.Expected[axis] = targetsByAxis[axis].Count;
            if (targetsByAxis[axis].Count == 0) continue;

            // Vistas candidatas: la DECISIÓN (eje con tamaño real, alineado con un eje de hoja
            // para medir la distancia real y no una componente sesgada, con ≥2 anclas; ordenadas
            // por prioridad y nº de anclas, máximo 2) vive en Core — StructurePositionPlanner. El
            // ejecutor solo aporta los descriptores de proyección de cada vista (sondeados con
            // ModelToSheetSpace) y recupera el mapping por nombre.
            var projections = mappings
                .Select(m => new StructurePositionPlanner.AxisViewProjection(
                    m.View.Name,
                    Array.IndexOf(ViewPriorityNames, m.View.Name) is var idx && idx >= 0 ? idx : int.MaxValue,
                    m.UnitPaperX[axis], m.UnitPaperY[axis],
                    m.AnchorsByX.Count, m.AnchorsByY.Count,
                    m.View.Scale))
                .ToList();

            var candidates = StructurePositionPlanner.SelectAxisCandidates(projections, StructurePositionPlanner.AxisAlignmentMinCosine);

            if (candidates.Count == 0)
            {
                coverage.NoView[axis] += targetsByAxis[axis].Count;
                _log($"[StructureDrawingBuilder] Eje {"XYZ"[axis]}: ninguna vista con proyección y aristas ancla — {targetsByAxis[axis].Count} tramo(s) sin cota.");
                continue;
            }

            var byView = StructurePositionPlanner.Distribute(targetsByAxis[axis], candidates.Select(c => c.ViewName).ToArray());

            // Estado de colocación POR VISTA, compartido entre la pasada principal y la de
            // reintento (ver ViewPlacementState).
            var states = candidates.ToDictionary(c => c.ViewName, _ => new ViewPlacementState());

            // Pasada principal: cada tramo en su vista asignada. Si hay una segunda vista
            // candidata, los fallos de ancla no se dan por perdidos todavía — van a una cola.
            var failedByView = new Dictionary<string, List<StructurePositionPlanner.ChainSpan>>();
            foreach (var c in candidates)
            {
                if (!byView.TryGetValue(c.ViewName, out var slice)) continue;

                var retryQueue = candidates.Count > 1 ? new List<StructurePositionPlanner.ChainSpan>() : null;
                created.AddRange(AddTargetsToView(dimensions, sheet, mappingByName[c.ViewName], c.HorizontalChain,
                    slice, axis, centers[axis], dimensionedModelKeys, coverage, states[c.ViewName],
                    SegmentsOf(c.ViewName), retryQueue));
                if (retryQueue is { Count: > 0 })
                    failedByView[c.ViewName] = retryQueue;
            }

            // Pasada de reintento: un tramo cuya vista asignada no tenía ancla cerca de sus
            // extremos se prueba en la OTRA vista candidata antes de contarlo como sin_ancla —
            // antes se descartaba directamente aunque la otra vista sí pudiera anclarlo (el
            // reparto round-robin decide por punto medio, no por disponibilidad de anclas).
            foreach (var c in candidates)
            {
                var retry = failedByView
                    .Where(kv => kv.Key != c.ViewName)
                    .SelectMany(kv => kv.Value)
                    .ToList();
                if (retry.Count == 0) continue;

                created.AddRange(AddTargetsToView(dimensions, sheet, mappingByName[c.ViewName], c.HorizontalChain,
                    retry, axis, centers[axis], dimensionedModelKeys, coverage, states[c.ViewName],
                    SegmentsOf(c.ViewName), retryQueue: null));
            }
        }

        // Señal honesta de si el plano de montaje lleva las medidas necesarias (motivo de
        // UnionCoverage, ver su comentario). Además del log, la cobertura se devuelve al
        // llamador, que la incorpora al informe de calidad (Build → ApplyTo + Rescore).
        for (var axis = 0; axis < 3; axis++)
            _log($"[StructureDrawingBuilder] Cobertura eje {"XYZ"[axis]}: {coverage.DescribeAxis(axis)}.");

        return (created, coverage);
    }

    private static readonly string[] ViewPriorityNames = { "Frontal", "Lateral", "Superior", "Trasera" };

    /// <summary>
    /// Sondea <c>ModelToSheetSpace</c> con el centro del modelo y un punto unitario por eje:
    /// devuelve cuánto papel (X,Y en cm de hoja) recorre cada cm de modelo en cada eje. Para una
    /// vista ortogonal, cada eje de modelo o se proyecta a escala completa sobre un eje del papel
    /// o desaparece (va en la dirección de la cámara).
    /// </summary>
    private ViewAxisMapping? ProbeViewMapping(DrawingView view, double[] centers)
    {
        try
        {
            var tg = _inventorApp.TransientGeometry;
            var p0 = view.ModelToSheetSpace(tg.CreatePoint(centers[0], centers[1], centers[2]));

            var unitPaperX = new double[3];
            var unitPaperY = new double[3];
            for (var axis = 0; axis < 3; axis++)
            {
                var probe = new[] { centers[0], centers[1], centers[2] };
                probe[axis] += 1.0;
                var p = view.ModelToSheetSpace(tg.CreatePoint(probe[0], probe[1], probe[2]));
                unitPaperX[axis] = p.X - p0.X;
                unitPaperY[axis] = p.Y - p0.Y;
            }

            return new ViewAxisMapping(
                view, p0.X, p0.Y, unitPaperX, unitPaperY,
                ScanPositionAnchors(view, clusterByY: false),
                ScanPositionAnchors(view, clusterByY: true));
        }
        catch
        {
            return null;
        }
    }

    private static List<(double MinX, double MaxX, double MinY, double MaxY, double MinZ, double MaxZ)> ReadDirectChildrenBoundingBoxes(
        AssemblyDocument structureDocument)
    {
        var result = new List<(double, double, double, double, double, double)>();

        foreach (ComponentOccurrence occurrence in structureDocument.ComponentDefinition.Occurrences)
        {
            try
            {
                if (occurrence.Suppressed) continue;
                var box = occurrence.RangeBox;
                result.Add((box.MinPoint.X, box.MaxPoint.X, box.MinPoint.Y, box.MaxPoint.Y, box.MinPoint.Z, box.MaxPoint.Z));
            }
            catch { }
        }

        return result;
    }

    /// <summary>
    /// Para cada tramo modelo asignado a esta vista: convierte a posición de papel, reúne las
    /// anclas candidatas cercanas a cada extremo y deja que el planner elija el PAR más cercano
    /// cuya geometría dibujada NO cruce las cotas de posición ya colocadas en la vista
    /// (<see cref="StructurePositionPlanner.SelectNonCrossingAnchorPair"/>, pata 3 de la 41ª);
    /// si todos los pares cruzan, el tramo se SACRIFICA (contado como <c>cruce</c>) — mejor un
    /// hueco honesto que un plano enmarañado (lección del experimento de la 39ª).
    /// <paramref name="dimensionedModelKeys"/> es compartido entre TODAS las llamadas (todas las
    /// vistas, los tres ejes) — garantiza que un mismo tramo no se dibuje dos veces.
    /// <paramref name="placedSegments"/> es compartido POR VISTA entre los tres ejes (los cruces
    /// reales se daban entre la cadena H y la V de la misma vista). Con <paramref
    /// name="retryQueue"/> no nulo, un tramo sin ancla (o sacrificado por cruce) se encola ahí
    /// para reintentarlo en la otra vista candidata; con nulo se cuenta como definitivo. El punto
    /// de texto inicial (escalonado por <see cref="ViewPlacementState.LevelSpans"/>) es solo un
    /// punto de partida razonable para <c>AddLinear</c> — quién decide la disposición final es el
    /// optimizador compartido (<see cref="DrawingLayoutHelpers.ComputeDimensionArrangement"/>).
    /// </summary>
    private List<GeneralDimension> AddTargetsToView(
        GeneralDimensions dimensions, Sheet sheet, ViewAxisMapping mapping,
        bool horizontalChain, List<StructurePositionPlanner.ChainSpan> targets, int axis, double axisCenterModel,
        HashSet<(int Axis, long, long)> dimensionedModelKeys, UnionCoverage coverage,
        ViewPlacementState state, List<LayoutSegment> placedSegments,
        List<StructurePositionPlanner.ChainSpan>? retryQueue)
    {
        var created = new List<GeneralDimension>();
        if (targets.Count == 0) return created;

        var view = mapping.View;

        try
        {
            var edges = horizontalChain ? mapping.AnchorsByX : mapping.AnchorsByY;
            if (edges.Count < 1)
            {
                if (retryQueue != null) retryQueue.AddRange(targets);
                else coverage.NoAnchor[axis] += targets.Count;
                return created;
            }

            // Posición en papel según el mapeo REAL de la cámara: origen (centro del modelo en
            // papel) + cm-de-papel-por-cm-de-modelo del eje que se está acotando.
            var origin = horizontalChain ? mapping.OriginPaperX : mapping.OriginPaperY;
            var unit   = horizontalChain ? mapping.UnitPaperX[axis] : mapping.UnitPaperY[axis];
            var unitAbs = Math.Abs(unit);

            var searchR = Math.Max(0.3, _modelClusterRadiusCm * view.Scale);

            var sorted = targets.OrderBy(t => Math.Abs(t.Pos2 - t.Pos1)).ToList();
            int diagPlaced = 0, diagNoEdge = 0, diagDedup = 0, diagFailed = 0, diagCrossing = 0;
            int diagAnclaAmpliada = 0, diagRecolocada = 0, diagCruceAceptado = 0;

            foreach (var target in sorted)
            {
                var paper1 = origin + unit * (target.Pos1 - axisCenterModel);
                var paper2 = origin + unit * (target.Pos2 - axisCenterModel);

                var span = unitAbs < 1e-6 ? 0 : Math.Abs(paper2 - paper1) / unitAbs;
                if (span < _minEdgeLengthCm) { coverage.TooShort[axis]++; continue; }

                // Anclas candidatas cercanas a cada extremo (las K más próximas dentro del radio
                // de búsqueda — con vértices hay muchas casi equivalentes y el planner necesita
                // alternativas para esquivar cruces).
                // ── ⭐ EL ANCLA SE BUSCA, NO SE DA POR PERDIDA (97ª, orden del usuario) ───────────
                // «No puedes descartar una cota elegida como necesaria para montaje y fabricación
                // por falta de ancla». El radio de partida es el del clúster; si un extremo se
                // queda sin candidata se AMPLÍA por pasos antes de rendirse.
                //
                // ⚠️ Pero con un TOPE, y el tope no es negociable: una cota anclada lejos de su
                // extremo **mide otra cosa** y el plano mentiría. El límite es la mitad del tramo
                // (`span/2`): más allá, el ancla estaría más cerca del otro extremo que del suyo.
                // Es decir: se agota la búsqueda, no se inventa el ancla. Si ni así aparece, la
                // vista realmente no muestra ese tramo y la cota va a la cola de reintento —
                // que la probará en la OTRA vista candidata.
                List<AnchorCurve> near1 = new(), near2 = new();
                var radio = searchR;
                var radioMax = EnableAnchorSearchWidening ? Math.Max(searchR, span * unitAbs / 2.0) : searchR;
                while (true)
                {
                    near1 = edges
                        .Where(e => Math.Abs(e.Pos - paper1) <= radio)
                        .OrderBy(e => Math.Abs(e.Pos - paper1))
                        .Take(MaxAnchorCandidatesPerEnd)
                        .ToList();
                    near2 = edges
                        .Where(e => Math.Abs(e.Pos - paper2) <= radio)
                        .OrderBy(e => Math.Abs(e.Pos - paper2))
                        .Take(MaxAnchorCandidatesPerEnd)
                        .ToList();
                    if ((near1.Count > 0 && near2.Count > 0) || radio >= radioMax) break;
                    radio = Math.Min(radio * 2.0, radioMax);
                }
                if (radio > searchR && near1.Count > 0 && near2.Count > 0) diagAnclaAmpliada++;

                if (near1.Count == 0 || near2.Count == 0)
                {
                    diagNoEdge++;
                    if (retryQueue != null) retryQueue.Add(target);
                    else coverage.NoAnchor[axis]++;
                    continue;
                }

                var modelKey = (
                    axis,
                    Math.Min((long)Math.Round(target.Pos1 * 10), (long)Math.Round(target.Pos2 * 10)),
                    Math.Max((long)Math.Round(target.Pos1 * 10), (long)Math.Round(target.Pos2 * 10)));
                if (dimensionedModelKeys.Contains(modelKey)) { diagDedup++; coverage.Dedup[axis]++; continue; }

                var lo = Math.Min(paper1, paper2);
                var hi = Math.Max(paper1, paper2);
                var level = 0;
                while (level < 8)
                {
                    if (level >= state.LevelSpans.Count) state.LevelSpans.Add(new List<(double, double)>());
                    if (!state.LevelSpans[level].Any(s => s.Lo < hi - 0.01 && s.Hi > lo + 0.01)) break;
                    level++;
                }

                var startOffset = DrawingLayoutHelpers.BaseDimensionOffsetCm + level * DrawingLayoutHelpers.DimensionOffsetStepCm;

                double anchorX, anchorY, dirX, dirY;
                if (!horizontalChain)
                {
                    anchorX = view.Left;
                    anchorY = (paper1 + paper2) / 2.0;
                    dirX = -1; dirY = 0;
                }
                else
                {
                    anchorX = (paper1 + paper2) / 2.0;
                    anchorY = view.Top - view.Height;
                    dirX = 0; dirY = -1;
                }

                // Coordenada de la línea de cota (perpendicular a la cadena): donde el planner
                // trazará los segmentos para el chequeo de cruces — la misma altura a la que
                // Inventor dibujará la línea, porque el textPoint nace ahí.
                var lineCoord = horizontalChain ? anchorY + dirY * startOffset : anchorX + dirX * startOffset;

                // Par de anclas SIN cruces (decisión en Core, testeada): el más cercano a los
                // extremos teóricos cuya geometría dibujada no cruce lo ya colocado en la vista.
                // ── ⭐ UN CRUCE SE RESUELVE MOVIENDO, NUNCA BORRANDO (97ª, orden del usuario) ─────
                // «Por cruces no se puede descartar ninguna, solo recolocarla». Antes, si ningún par
                // de anclas daba una geometría libre de cruces a la altura calculada, el tramo se
                // perdía. Ahora se SUBE DE FILA: la línea de cota se aleja un paso más (que es lo
                // que hace un delineante cuando dos cotas se pisan) y se vuelve a probar. La cota
                // solo cambia de sitio; la medida sigue en el plano.
                var startOffsetFinal = startOffset;
                var lineCoordFinal = lineCoord;
                StructurePositionPlanner.AnchorPairPlan? plan = null;
                var filasProbadas = 0;
                for (var extra = 0; extra <= (EnableRelocateOnCrossing ? MaxCrossingRelocations : 0); extra++)
                {
                    startOffsetFinal = startOffset + extra * DrawingLayoutHelpers.DimensionOffsetStepCm;
                    lineCoordFinal = horizontalChain
                        ? anchorY + dirY * startOffsetFinal
                        : anchorX + dirX * startOffsetFinal;
                    plan = StructurePositionPlanner.SelectNonCrossingAnchorPair(
                        near1.Select(e => new StructurePositionPlanner.AnchorPoint(e.Pos, e.Perp)).ToList(),
                        near2.Select(e => new StructurePositionPlanner.AnchorPoint(e.Pos, e.Perp)).ToList(),
                        paper1, paper2, horizontalChain, lineCoordFinal, placedSegments);
                    filasProbadas = extra;
                    if (plan != null) break;
                }

                if (plan == null && EnableRelocateOnCrossing)
                {
                    // Agotadas las filas: se coloca IGUAL con el par más cercano a los extremos
                    // teóricos. Un cruce es un defecto VISIBLE que el QA puntúa y el optimizador
                    // puede seguir aliviando; una medida de montaje que falta no la ve nadie.
                    // Se declara en el log para que la decisión no sea silenciosa.
                    plan = StructurePositionPlanner.NearestAnchorPair(
                        near1.Select(e => new StructurePositionPlanner.AnchorPoint(e.Pos, e.Perp)).ToList(),
                        near2.Select(e => new StructurePositionPlanner.AnchorPoint(e.Pos, e.Perp)).ToList(),
                        paper1, paper2, horizontalChain, lineCoordFinal);
                    if (plan != null)
                    {
                        diagCruceAceptado++;
                        _log($"[StructureDrawingBuilder] '{view.Name}' eje {"XYZ"[axis]}: tramo " +
                             $"{target.Pos1:F1}–{target.Pos2:F1} cm se coloca ACEPTANDO cruce tras " +
                             $"{MaxCrossingRelocations} recolocación(es) — una medida de montaje no se descarta.");
                    }
                }

                if (plan is not StructurePositionPlanner.AnchorPairPlan planFinal)
                {
                    diagCrossing++;
                    if (retryQueue != null) retryQueue.Add(target);
                    else coverage.CrossingSkipped[axis]++;
                    continue;
                }
                if (filasProbadas > 0) diagRecolocada++;
                startOffset = startOffsetFinal;

                var ec1 = near1[planFinal.IndexA];
                var ec2 = near2[planFinal.IndexB];

                var edgeKey = (
                    Math.Min((long)Math.Round(ec1.Pos * 10000), (long)Math.Round(ec2.Pos * 10000)),
                    Math.Max((long)Math.Round(ec1.Pos * 10000), (long)Math.Round(ec2.Pos * 10000)));
                if (state.PlacedEdgePairs.Contains(edgeKey)) { diagDedup++; coverage.Dedup[axis]++; continue; }

                var textPoint = _inventorApp.TransientGeometry.CreatePoint2d(
                    anchorX + dirX * startOffset, anchorY + dirY * startOffset);

                var dimType = horizontalChain ? DimensionTypeEnum.kHorizontalDimensionType : DimensionTypeEnum.kVerticalDimensionType;

                // Una cota rota no debe abortar el resto del lote (misma lección que "cota rota =
                // pieza perdida" en piezas, CONTEXTO 2026-07-07): el fallo se acota a ESTE tramo.
                // Las claves de dedup, la fila de escalonado y los segmentos colocados se marcan
                // solo TRAS crear la cota — un tramo fallido queda libre para el reintento.
                try
                {
                    // Cada ancla lleva su intent propio: vértice (inicio/fin) para aristas
                    // rectas, CENTRO para círculos/arcos (eje de una pieza redonda).
                    var intent1 = sheet.CreateGeometryIntent(ec1.Curve, ec1.Intent);
                    var intent2 = sheet.CreateGeometryIntent(ec2.Curve, ec2.Intent);
                    var nueva = (GeneralDimension)dimensions.AddLinear(textPoint, intent1, intent2, dimType);
                    created.Add(nueva);
                    // ⭐ Esta cota nace en una FILA elegida por el planificador: se marca para que el
                    // optimizador la respete (contrato de fila, 97ª). Sin la marca, su eje de
                    // movimiento preferente es justo el que cruza filas y deshacía la escalera.
                    DrawingLayoutHelpers._rowContracted.Add(nueva);
                }
                catch (Exception ex)
                {
                    diagFailed++;
                    _log($"[StructureDrawingBuilder] Cota de posición fallida en '{view.Name}' (eje {"XYZ"[axis]}, tramo {target.Pos1:F1}–{target.Pos2:F1} cm): {ex.Message}");
                    if (retryQueue != null) retryQueue.Add(target);
                    else coverage.Failed[axis]++;
                    continue;
                }

                state.PlacedEdgePairs.Add(edgeKey);
                dimensionedModelKeys.Add(modelKey);
                if (level >= state.LevelSpans.Count) state.LevelSpans.Add(new List<(double, double)>());
                state.LevelSpans[level].Add((lo, hi));
                placedSegments.AddRange(planFinal.Segments);

                diagPlaced++;
                coverage.Placed[axis]++;
            }

            var dir = horizontalChain ? "H" : "V";
            var rescates = diagAnclaAmpliada + diagRecolocada + diagCruceAceptado > 0
                ? $" | +{diagAnclaAmpliada} ancla_ampliada +{diagRecolocada} recolocada +{diagCruceAceptado} cruce_aceptado"
                : "";
            _log($"[StructureDrawingBuilder] '{view.Name}'/{dir} eje{axis}: {sorted.Count} tramos | -{diagNoEdge} sin_arista | -{diagCrossing} cruce | -{diagDedup} dedup | -{diagFailed} error | ={diagPlaced} colocados{rescates}");
        }
        catch (Exception ex)
        {
            _log($"[StructureDrawingBuilder] No se pudieron añadir cotas de posición en '{view.Name}': {ex.Message}");
        }

        return created;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Cotas angulares — ángulos de MONTAJE entre piezas. Un plano de conjunto necesita, además
    //  de las posiciones relativas, los ángulos con los que las piezas se unen. La fuente es la
    //  rotación real de cada ocurrencia (occurrence.Transformation) respecto a los ejes del
    //  ensamblaje — verdad de modelo, igual que las posiciones salen de los bbox reales; las
    //  curvas del papel son solo el ancla, como en AddTargetsToView. Qué plano principal muestra
    //  cada vista se sondea con ModelToSheetSpace (no se supone). Una cota por ángulo distinto
    //  por plano: piezas con la misma inclinación comparten cota, igual que los radios
    //  repetidos en pieza.
    // ─────────────────────────────────────────────────────────────────────────

    // El umbral de ortogonalidad y el radio de texto viven en Core (StructureAnglePlanner, 37ª).
    private const double AngleMatchToleranceDeg      = 0.75; // emparejar ángulo de modelo con curva del papel
    private const int    MaxAngularDimensionsPerView = 4;

    private List<GeneralDimension> AddAngularDimensions(
        Sheet sheet, DrawingView[] orthoViews, AssemblyDocument structureDocument, InventorComponentInfo structureInfo)
    {
        var created = new List<GeneralDimension>();

        // Ángulos no ortogonales por plano principal (par de ejes de modelo, 0=X 1=Y 2=Z). Qué
        // plano muestra cada vista NO se supone: se sondea con ModelToSheetSpace, igual que en
        // las posiciones (la orientación del modelo — Y-arriba vs Z-arriba — cambia el mapeo).
        var anglesByPlane = new Dictionary<(int A, int B), List<double>>
        {
            [(0, 1)] = new(), [(0, 2)] = new(), [(1, 2)] = new(),
        };

        // El fold a [0°,90°] + descarte de ortogonales vive en Core (StructureAnglePlanner); la
        // deduplicación a 0,1° sobre la lista del plano se aplica aquí.
        void Collect((int, int) plane, double a, double b)
        {
            if (StructureAnglePlanner.TryPlaneAngle(a, b, StructureAnglePlanner.OrthogonalToleranceDeg) is double deg
                && !anglesByPlane[plane].Any(x => Math.Abs(x - deg) < StructureAnglePlanner.DedupToleranceDeg))
                anglesByPlane[plane].Add(deg);
        }

        foreach (ComponentOccurrence occurrence in structureDocument.ComponentDefinition.Occurrences)
        {
            try
            {
                if (occurrence.Suppressed) continue;
                var m = occurrence.Transformation;

                // Ejes locales de la pieza en coordenadas del ensamblaje (columnas de la rotación).
                for (var col = 1; col <= 3; col++)
                {
                    double ax = m.Cell[1, col], ay = m.Cell[2, col], az = m.Cell[3, col];
                    Collect((0, 1), ax, ay);
                    Collect((0, 2), ax, az);
                    Collect((1, 2), ay, az);
                }
            }
            catch { }
        }

        if (anglesByPlane.Sum(kv => kv.Value.Count) == 0)
        {
            _log("[StructureDrawingBuilder] Todas las piezas están en ejes ortogonales: no hay ángulos de montaje que acotar.");
            return created;
        }

        var centers = new[]
        {
            (structureInfo.MinXCm + structureInfo.MaxXCm) / 2.0,
            (structureInfo.MinYCm + structureInfo.MaxYCm) / 2.0,
            (structureInfo.MinZCm + structureInfo.MaxZCm) / 2.0,
        };

        // Cada ángulo se coloca UNA vez, en la primera vista (por prioridad) cuyo plano real lo
        // muestra — Trasera comparte plano con Frontal y solo entra si a Frontal le faltó ancla.
        var placedAngles = new HashSet<(int A, int B, int TenthsDeg)>();
        var orderedViews = orthoViews
            .OrderBy(v =>
            {
                var idx = Array.IndexOf(ViewPriorityNames, v.Name);
                return idx < 0 ? int.MaxValue : idx;
            });

        foreach (var view in orderedViews)
        {
            var plane = ProbeViewPlane(view, centers);
            if (plane == null) continue;

            var key = (Math.Min(plane.Value.AxisH, plane.Value.AxisV), Math.Max(plane.Value.AxisH, plane.Value.AxisV));
            if (!anglesByPlane.TryGetValue(key, out var angles)) continue;

            var pending = angles
                .Where(a => !placedAngles.Contains((key.Item1, key.Item2, (int)Math.Round(a * 10))))
                .ToList();
            if (pending.Count == 0) continue;

            created.AddRange(AddAnglesToView(sheet, view, pending, key, placedAngles));
        }

        return created;
    }

    /// <summary>
    /// Qué par de ejes de modelo proyecta esta vista: se sondea <c>ModelToSheetSpace</c> con un
    /// punto unitario por eje y se toma el eje dominante en papel-X y en papel-Y.
    /// </summary>
    private (int AxisH, int AxisV)? ProbeViewPlane(DrawingView view, double[] centers)
    {
        try
        {
            var tg = _inventorApp.TransientGeometry;
            var p0 = view.ModelToSheetSpace(tg.CreatePoint(centers[0], centers[1], centers[2]));

            double bestH = 0, bestV = 0;
            int axH = -1, axV = -1;
            for (var axis = 0; axis < 3; axis++)
            {
                var probe = new[] { centers[0], centers[1], centers[2] };
                probe[axis] += 1.0;
                var p = view.ModelToSheetSpace(tg.CreatePoint(probe[0], probe[1], probe[2]));
                var dx = Math.Abs(p.X - p0.X);
                var dy = Math.Abs(p.Y - p0.Y);
                if (dx > bestH) { bestH = dx; axH = axis; }
                if (dy > bestV) { bestV = dy; axV = axis; }
            }

            if (axH < 0 || axV < 0 || axH == axV) return null;
            return (axH, axV);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Para cada ángulo real de modelo asignado a esta vista: busca la arista inclinada más
    /// larga con esa pendiente y la arista ortogonal (horizontal o vertical) más cercana, y
    /// coloca la cota angular entre ambas. El punto de texto es provisional — el optimizador
    /// compartido recoloca después, y ya conoce el arco de las angulares vía LayoutBox.Inflate.
    /// </summary>
    private List<GeneralDimension> AddAnglesToView(
        Sheet sheet, DrawingView view, List<double> angles,
        (int A, int B) planeKey, HashSet<(int A, int B, int TenthsDeg)> placedAngles)
    {
        var created = new List<GeneralDimension>();

        try
        {
            var lines   = new List<SheetLine>();
            var scanned = 0;
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScannedPerView) break;
                try
                {
                    if (curve.ProjectedCurveType != Curve2dTypeEnum.kLineSegmentCurve2d) continue;
                    var s = curve.StartPoint;
                    var e = curve.EndPoint;
                    var dx = e.X - s.X;
                    var dy = e.Y - s.Y;
                    var len = Math.Sqrt(dx * dx + dy * dy);
                    if (len < MinimumEdgeLengthCm) continue;

                    var deg = Math.Atan2(Math.Abs(dy), Math.Abs(dx)) * 180.0 / Math.PI;
                    lines.Add(new SheetLine(curve, deg, len, (s.X + e.X) / 2.0, (s.Y + e.Y) / 2.0, s.X, s.Y, e.X, e.Y));
                }
                catch { }
            }

            var horizontals = lines.Where(l => l.AngleDeg < 0.2).ToList();
            var verticals   = lines.Where(l => l.AngleDeg > 89.8).ToList();

            var dimensions = sheet.DrawingDimensions.GeneralDimensions;

            foreach (var angle in angles.OrderBy(a => a))
            {
                if (created.Count >= MaxAngularDimensionsPerView) break;

                var slanted = lines
                    .Where(l => Math.Abs(l.AngleDeg - angle) <= AngleMatchToleranceDeg)
                    .OrderByDescending(l => l.Len)
                    .FirstOrDefault();
                if (slanted.Curve == null)
                {
                    _log($"[StructureDrawingBuilder] Ángulo real de {angle:F1}° sin arista visible en '{view.Name}' — sin cota.");
                    continue;
                }

                // Referencia: la ortogonal más cercana a la arista inclinada. El ángulo que se
                // dibuja es contra la horizontal (o la vertical, que muestra el complementario:
                // también un ángulo real de montaje).
                var reference = horizontals
                    .Concat(verticals)
                    .Where(l => !ReferenceEquals(l.Curve, slanted.Curve))
                    .OrderBy(l => Math.Pow(l.MidX - slanted.MidX, 2) + Math.Pow(l.MidY - slanted.MidY, 2))
                    .FirstOrDefault();
                if (reference.Curve == null)
                {
                    _log($"[StructureDrawingBuilder] Ángulo de {angle:F1}° en '{view.Name}': sin arista ortogonal de referencia — sin cota.");
                    continue;
                }

                // El texto se coloca sobre la BISECTRIZ del ángulo desde su vértice real
                // (intersección de las dos aristas): la cota marca visualmente desde dónde se
                // aplica el ángulo, y el optimizador compartido (que mueve las angulares solo a
                // lo largo del rayo vértice→texto) la mantiene sobre esa línea si tiene que
                // recolocarla para deshacer un solape.
                var (textX, textY, vertexInfo) = StructureAnglePlanner.ComputeAngularTextPoint(
                    new StructureAnglePlanner.Segment(slanted.Sx, slanted.Sy, slanted.Ex, slanted.Ey, slanted.MidX, slanted.MidY),
                    new StructureAnglePlanner.Segment(reference.Sx, reference.Sy, reference.Ex, reference.Ey, reference.MidX, reference.MidY));
                var textPoint = _inventorApp.TransientGeometry.CreatePoint2d(textX, textY);

                // Un AddAngular roto no debe abortar los ángulos restantes de la vista (misma
                // regla que en AddTargetsToView): el ángulo queda sin marcar en placedAngles,
                // así una vista posterior con el mismo plano puede reintentarlo.
                try
                {
                    var intent1 = sheet.CreateGeometryIntent(slanted.Curve);
                    var intent2 = sheet.CreateGeometryIntent(reference.Curve);
                    created.Add((GeneralDimension)dimensions.AddAngular(textPoint, intent1, intent2));
                }
                catch (Exception ex)
                {
                    _log($"[StructureDrawingBuilder] Cota angular de {angle:F1}° fallida en '{view.Name}': {ex.Message}");
                    continue;
                }

                placedAngles.Add((planeKey.A, planeKey.B, (int)Math.Round(angle * 10)));
                _log($"[StructureDrawingBuilder] Cota angular ~{angle:F1}° añadida en '{view.Name}' ({vertexInfo}).");
            }
        }
        catch (Exception ex)
        {
            _log($"[StructureDrawingBuilder] No se pudieron añadir cotas angulares en '{view.Name}': {ex.Message}");
        }

        return created;
    }

    /// <summary>Segmento recto visible en la hoja, con extremos y punto medio ya en papel.</summary>
    private readonly record struct SheetLine(
        DrawingCurve Curve, double AngleDeg, double Len, double MidX, double MidY,
        double Sx, double Sy, double Ex, double Ey);

    /// <summary>
    /// Anclas de posición visibles en una vista, indexadas por la coordenada de la cadena
    /// (<paramref name="clusterByY"/>=false → por X de papel, cadenas horizontales; true → por
    /// Y, verticales). Dos fuentes (41ª tanda, pata 1):
    ///  · CENTRO de círculos/arcos — el eje de una pieza redonda (virolas/tubos), la medida de
    ///    montaje real entre piezas redondas (sin esto, E03 no tenía NINGÚN ancla).
    ///  · VÉRTICES (ambos extremos) de toda arista recta visible — imprescindible en bastidores
    ///    de barras INCLINADAS (E01 30/60°, E03 45°): sin aristas ortogonales en sus límites,
    ///    antes quedaban sin_ancla o sin las 2 anclas que exige calificar la vista (sin_vista).
    ///    Subsume las aristas ortogonales de siempre (sus extremos comparten Pos con el punto
    ///    medio que se usaba antes). El precio del experimento de la 39ª (cotas nuevas que
    ///    cruzaban) lo paga ahora la pata 3: el par de anclas se elige SIN cruces o el tramo se
    ///    sacrifica (SelectNonCrossingAnchorPair).
    /// Se filtran aristas/arcos diminutos (redondeos) por <see cref="MinimumEdgeLengthCm"/>.
    /// </summary>
    private List<AnchorCurve> ScanPositionAnchors(DrawingView view, bool clusterByY)
    {
        var edges   = new List<AnchorCurve>();
        var scanned = 0;

        // El umbral de «arista despreciable», en papel pero DERIVADO del modelo: ver
        // EnableScaleAwareAnchorFilter. Con el flag OFF, el 0,3 cm de papel de siempre.
        var minLen = EnableScaleAwareAnchorFilter
            ? Math.Max(MinimumDrawnEdgeCm, MinimumEdgeModelCm * SafeViewScale(view))
            : MinimumEdgeLengthCm;
        var descartadas = 0;

        foreach (DrawingCurve curve in view.DrawingCurves)
        {
            if (scanned++ >= MaxCurvesScannedPerView) break;

            try
            {
                // Círculos/arcos proyectados: ancla por su CENTRO (posición del eje de la pieza
                // redonda — la medida de montaje real entre virolas/tubos).
                if (curve.ProjectedCurveType is Curve2dTypeEnum.kCircleCurve2d or Curve2dTypeEnum.kCircularArcCurve2d)
                {
                    var center = curve.CenterPoint;
                    if (center == null) continue;

                    // Filtro anti-ruido: arcos diminutos (redondeos) no son anclas de montaje.
                    // Si el radio no se puede medir, se acepta (mejor un ancla de más).
                    Point2d? onCurve = null;
                    try { onCurve = curve.MidPoint; } catch { }
                    if (onCurve == null)
                        try { onCurve = curve.StartPoint; } catch { }
                    if (onCurve != null)
                    {
                        var rx = onCurve.X - center.X;
                        var ry = onCurve.Y - center.Y;
                        if (Math.Sqrt(rx * rx + ry * ry) < minLen) { descartadas++; continue; }
                    }

                    edges.Add(new AnchorCurve(curve,
                        clusterByY ? center.Y : center.X,
                        clusterByY ? center.X : center.Y,
                        PointIntentEnum.kCenterPointIntent));
                    continue;
                }

                if (curve.ProjectedCurveType != Curve2dTypeEnum.kLineSegmentCurve2d) continue;

                var start = curve.StartPoint;
                var end   = curve.EndPoint;
                if (start == null || end == null) continue;

                var dx = end.X - start.X;
                var dy = end.Y - start.Y;
                if (Math.Sqrt(dx * dx + dy * dy) < minLen) { descartadas++; continue; }

                // Los DOS vértices como anclas, cada uno con su intent (inicio/fin) para crear
                // la cota sobre ese punto real.
                edges.Add(new AnchorCurve(curve,
                    clusterByY ? start.Y : start.X,
                    clusterByY ? start.X : start.Y,
                    PointIntentEnum.kStartPointIntent));
                edges.Add(new AnchorCurve(curve,
                    clusterByY ? end.Y : end.X,
                    clusterByY ? end.X : end.Y,
                    PointIntentEnum.kEndPointIntent));
            }
            catch { }
        }

        // Observabilidad: cuántas anclas admite el umbral y cuántas descarta, con la escala a la
        // vista. Es el dato con el que se juzga si el filtro por modelo hace su trabajo — sin él,
        // «más cotas de unión» sería una casualidad y no una consecuencia.
        if (EnableScaleAwareAnchorFilter && edges.Count + descartadas > 0)
            _log($"[StructureDrawingBuilder] '{SafeViewName(view)}' anclas/{(clusterByY ? "Y" : "X")}: " +
                 $"{edges.Count} admitidas, {descartadas} descartadas (umbral {minLen:F2} cm de papel = " +
                 $"{MinimumEdgeModelCm:F1} cm de modelo a escala {SafeViewScale(view):0.####}).");

        return edges;
    }

    /// <summary>Escala de la vista, blindada: si COM no la da, 0,1 (1:10) — el valor con el que el
    /// umbral nuevo reproduce EXACTAMENTE el de papel de siempre.</summary>
    private static double SafeViewScale(DrawingView view)
    {
        try { var s = view.Scale; return s > 1e-9 ? s : 0.1; }
        catch { return 0.1; }
    }

    private static string SafeViewName(DrawingView view)
    {
        try { return view.Name; } catch { return "?"; }
    }
}
