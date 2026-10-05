using Inventor;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Emite el VECTOR DE CARACTERÍSTICAS de una hoja recién generada (plan de calibración, Fase 1):
/// fotografía la hoja (<see cref="SnapshotReader"/>, una pasada COM con curvas), la convierte en
/// métricas (<see cref="FeatureExtractor"/>, Core puro), ENRIQUECE el informe de calidad con el
/// subconjunto curado (<see cref="CalibrationReportBridge"/> — por eso los builders llaman aquí
/// ANTES de persistir el <c>.quality.txt</c>) y persiste <c>&lt;plano&gt;.idw.features.csv</c> al
/// lado. Es lo que permite comparar cada plano de una corrida contra su referencia sin volver a
/// abrir Inventor.
///
/// BLINDADO a propósito: la exportación de features jamás debe tumbar una generación que ya
/// llegó a guardarse — cualquier fallo se registra y se sigue (el informe queda sin las
/// estadísticas nuevas, nunca corrupto). Interruptor <see cref="EnableFeatureExport"/>
/// (REVERT: false → ni se lee la hoja, ni se escribe nada, ni se toca el informe; la corrida
/// queda byte a byte como antes del plan).
/// </summary>
internal static class DrawingFeatureExporter
{
    /// <summary>MUTABLE solo desde su inicializador (y tests futuros): ON por defecto porque
    /// todo el plan de calibración depende de que las corridas emitan vectores.</summary>
    public static bool EnableFeatureExport = true;

    /// <param name="montaje">Propósito del plano (aprendizaje a dos niveles): true = MONTAJE
    /// (.iam, cotas de posición), false = COMERCIAL (pieza .ipt, cotas de fabricación), null =
    /// sin declarar. Lo sabe el BUILDER que llama (tipo de componente) — se estampa como métrica
    /// <c>proposito_montaje</c> para que el emparejamiento de calibración nunca cruce niveles.</param>
    /// <param name="plan">F1d (86ª-ter): plan documental del plano (con su estrategia si la
    /// lleva) — dispara el AUDITOR post-dibujo (plan vs hoja real, Estadísticas de
    /// cumplimiento). Null = sin auditoría.</param>
    /// <param name="prunedCount">Cotas redundantes podadas por el pipeline (para el resumen del
    /// auditor).</param>
    public static void TryWrite(Sheet sheet, string idwPath, QualityReport? qualityReport, Action<string> log,
        bool? montaje = null,
        InventorDrawingAutomation.Core.Layout.DocumentPlan? plan = null,
        int prunedCount = 0)
    {
        if (!EnableFeatureExport) return;

        try
        {
            var snapshot = SnapshotReader.Read(sheet, includeCurves: true);
            var vector = FeatureExtractor.Extract(snapshot);
            if (montaje.HasValue)
                vector = vector.With(new[]
                {
                    new KeyValuePair<string, double>(ReferenceLibrary.PurposeMetric, montaje.Value ? 1.0 : 0.0),
                });

            // Estadísticas del plan al informe (cruces_aprox, solapes_texto, equilibrio…):
            // observaciones, nunca incidencias — el score no cambia.
            if (qualityReport != null)
            {
                CalibrationReportBridge.ApplyTo(qualityReport, vector);
                // ADN de acotación + avisos de redundancia (siguientes.txt): mismo contrato —
                // observaciones sobre la hoja TERMINADA, score intacto.
                InventorDrawingAutomation.Core.Dimensioning.DimensioningReportBridge
                    .ApplyTo(qualityReport, snapshot);

                // ALIGN A1 (93ª-septies) — COBERTURA COTA↔ARISTA generalizada a RECTAS, con el nivel
                // de certeza de cada enlace (N1 construcción · N2 intent · N3 proximidad). El §5 del
                // QA ya lo hacía para CIRCULARES desde la 84ª; esto es la otra mitad, y no toca el
                // score: `alineacion_cotas` es informativa, y el % de rectas sin cota TAMBIÉN — el
                // delineante acota 5-9 de cientos de aristas, así que un % alto es lo normal.
                AlignmentReport(sheet, qualityReport, snapshot, log);

                // E9 — VISTAS MÍNIMAS, la MEDIDA que faltaba (93ª-septies). El motor
                // `MinimalViewPlanner` llevaba desde la 90ª sin un solo consumidor, y su cableado
                // «arrancar reducido y crecer» exige generación en DOS PASADAS (decidir vistas antes
                // de dibujar necesita el reparto de cotas, que solo existe después). Lo que SÍ se
                // puede hoy —y es lo que faltaba para decidir si ese trabajo merece la pena— es
                // medirlo sobre la hoja TERMINADA: ¿cuántas ortogonales acabaron SIN una sola cota?
                // Aditivo (Estadística `vistas_minimas`), score intacto.
                MinimalViewReport(qualityReport, snapshot, log);

                // AUDITOR post-dibujo (F1d, 86ª-ter): el plano REALMENTE dibujado contra lo
                // planificado (detalles/esquema/redundancia). Observaciones, score intacto.
                if (plan != null)
                {
                    var audit = InventorDrawingAutomation.Core.Dimensioning.DrawnPlanAuditor
                        .Audit(plan, snapshot, prunedCount);
                    InventorDrawingAutomation.Core.Dimensioning.DrawnPlanAuditor
                        .ApplyTo(qualityReport, audit);
                    log($"[Auditor] {audit.Summary}");
                }
            }

            var path = idwPath + ".features.csv";
            System.IO.File.WriteAllText(path, vector.ToCsv());
            log($"[Features] {vector.Count} métricas → {System.IO.Path.GetFileName(path)}");

            // SISTEMA INTEGRAL DE MÉTRICAS (86ª-quater, Fases 1-2): resultado multinivel por
            // plano — JSON completo versionado + CSV plano. FICHEROS NUEVOS (los antiguos no
            // cambian de forma); escritura atómica (temporal + replace); todo Informational con
            // peso 0 — el score oficial, el banco y el umbral 320 quedan intactos.
            var result = QualityMetricCollector.Collect(
                System.IO.Path.GetFileName(idwPath), snapshot, vector, qualityReport,
                montaje, prunedCount);
            WriteAtomic(idwPath + ".quality.json", QualityResultSerialization.ToJson(result));
            WriteAtomic(idwPath + ".metrics.csv", QualityResultSerialization.ToMetricsCsv(result));
        }
        catch (Exception ex)
        {
            log($"[Features] No se pudo exportar el vector de '{System.IO.Path.GetFileName(idwPath)}': {ex.Message} — se continúa.");
        }
    }

    /// <summary>
    /// ALIGN A1: la cobertura cota↔arista RECTA de cada vista con su nivel de certeza. La decisión es
    /// de Core (<c>AlignmentMatcher</c>, puro y testeado); aquí solo se le pasan el snapshot y el
    /// registro N1 de la hoja, y se publica el resumen. **Informativo, score intacto.**
    /// </summary>
    private static void AlignmentReport(
        Sheet sheet, QualityReport qualityReport,
        InventorDrawingAutomation.Core.Snapshot.SheetSnapshot snapshot, Action<string> log)
    {
        var ortos = snapshot.Views
            .Where(v => v.Kind is InventorDrawingAutomation.Core.Snapshot.ViewKind.Ortho
                              or InventorDrawingAutomation.Core.Snapshot.ViewKind.Flat)
            .ToList();
        if (ortos.Count == 0) return;

        // El registro N1 es por HOJA. Se indexa contra las cotas COM leídas en el MISMO orden que el
        // snapshot; y si los recuentos no cuadran (una cota corrupta que el lector se saltó), se
        // DESCARTA el mapa entero: un N1 desplazado sería un enlace «exacto» FALSO, y es mejor no
        // tener N1 que tener uno equivocado. Sin registro, el matcher cae a N2/N3 como antes de A1.
        Dictionary<int, int>? n1 = null;
        if (AlignmentRegistry.Count > 0)
        {
            var comDims = new List<GeneralDimension>();
            try { foreach (GeneralDimension d in sheet.DrawingDimensions.GeneralDimensions) comDims.Add(d); }
            catch { }

            if (comDims.Count == snapshot.Dimensions.Count)
                n1 = AlignmentRegistry.ByIndex(comDims);
            else
                log($"[ALIGN-A1] {comDims.Count} cota(s) COM vs {snapshot.Dimensions.Count} del snapshot: " +
                    "se descarta el registro N1 de esta hoja (nunca se arriesga un enlace exacto falso).");
        }

        // N2 — por INTENT: se lee la geometría declarada de cada cota y, si resuelve a una arista del
        // modelo, ESA es su identidad. Es la misma cadena que midió A0-bis (100 % en conjuntos
        // generados, 32 % en piezas) y la que el §5 del QA usa para las radiales; aquí se aplica a las
        // LINEALES, que es lo que A1 añade. Blindado por cota: una corrupta no tumba la medida.
        var n2 = new Dictionary<int, int>();
        {
            var comDims = new List<GeneralDimension>();
            try { foreach (GeneralDimension d in sheet.DrawingDimensions.GeneralDimensions) comDims.Add(d); }
            catch { }

            if (comDims.Count == snapshot.Dimensions.Count)
                for (var i = 0; i < comDims.Count; i++)
                {
                    if (comDims[i] is not LinearGeneralDimension linear) continue;
                    foreach (var intent in new[] { TryIntent(() => linear.IntentOne), TryIntent(() => linear.IntentTwo) })
                    {
                        if (intent == null) continue;
                        try
                        {
                            // La cota puede declarar la ARISTA directamente o la CURVA de vista, que a
                            // su vez resuelve al modelo — las dos vías cuentan como N2 (exacto).
                            var edge = intent.Geometry as Edge
                                       ?? (intent.Geometry as DrawingCurve)?.ModelGeometry as Edge;
                            if (edge != null) { n2[i] = edge.TransientKey; break; }
                        }
                        catch { }
                    }
                }
        }

        var coberturas = ortos
            .Select(v => InventorDrawingAutomation.Core.Alignment.AlignmentMatcher.Match(
                v, snapshot.Dimensions, n1, n2.Count > 0 ? n2 : null))
            .Where(c => c.RectasVisibles > 0 || c.Links.Count > 0)
            .ToList();
        if (coberturas.Count == 0) return;

        var resumen = InventorDrawingAutomation.Core.Alignment.AlignmentMatcher.Resumen(coberturas);
        qualityReport.Statistics["alineacion_cotas"] = resumen;
        log($"[ALIGN-A1] {qualityReport.DrawingName}: {resumen}");
    }

    private static GeometryIntent? TryIntent(Func<GeometryIntent?> read)
    {
        try { return read(); } catch { return null; }
    }

    /// <summary>
    /// E9 medido sobre la hoja terminada: uso real de cada vista → decisión del
    /// <see cref="InventorDrawingAutomation.Core.Layout.MinimalViewPlanner"/>. Solo INFORMA (la
    /// estadística `vistas_minimas` + el log): con este número por plano se podrá decidir con
    /// evidencia si el arranque reducido en dos pasadas merece su corrida, en vez de a ojo.
    /// </summary>
    private static void MinimalViewReport(
        QualityReport qualityReport, InventorDrawingAutomation.Core.Snapshot.SheetSnapshot snapshot,
        Action<string> log)
    {
        if (snapshot.Views.Count == 0) return;

        // ⭐ ATRIBUCIÓN POR ANCLA (96ª). `DimensionInfo.OwnerViewIndex` se calcula por la posición del
        // TEXTO (`SnapshotQueries.OwnerViewIndex(views, origin)`) y el optimizador saca los textos
        // fuera de su vista de forma LEGÍTIMA ⇒ este diagnóstico daba cifras imposibles: el conjunto
        // del Depósito, con 32 cotas y 5 vistas, reportaba «4 ortogonales, 4 SIN cota; faltan por
        // expresar 32» — o sea el 100 % de las cotas sin atribuir. No eran vistas mudas: era la
        // atribución fallando entera.
        //
        // El ancla vive SOBRE la geometría dibujada, así que cae dentro del rectángulo de su vista
        // siempre. Y ya está en el snapshot (`DimensionInfo.Anchors`): no cuesta ni una llamada COM.
        // Es el mismo arreglo que la 94ª hizo en el peldaño `tryGrowViews`, en el sitio donde quedó
        // pendiente. Cambia SOLO la estadística — ningún plano se dibuja distinto.
        var indices = snapshot.Views.Select(v => v.Index).ToHashSet();

        int DueñaDe(InventorDrawingAutomation.Core.Snapshot.DimensionInfo d)
        {
            foreach (var ancla in d.Anchors)
            {
                var i = InventorDrawingAutomation.Core.Snapshot.SnapshotQueries
                    .OwnerViewIndex(snapshot.Views, ancla);
                if (i >= 0) return i;
            }
            // Sin anclaje legible se cae al criterio VIEJO (texto) en vez de declararla huérfana:
            // «no se pudo leer el anclaje» no es «ninguna vista la expresa», y confundirlos es
            // justo el error que este arreglo corrige.
            return d.Anchors.Count == 0 ? d.OwnerViewIndex : -1;
        }

        var dueñas = snapshot.Dimensions.Select(DueñaDe).ToList();
        var cotasPorVista = dueñas.Where(i => indices.Contains(i))
            .GroupBy(i => i)
            .ToDictionary(g => g.Key, g => g.Count());

        var usos = snapshot.Views
            .Select(v => new InventorDrawingAutomation.Core.Layout.ViewUsage(
                v.Name,
                v.Kind == InventorDrawingAutomation.Core.Snapshot.ViewKind.Iso,
                cotasPorVista.TryGetValue(v.Index, out var n) ? n : 0))
            .ToList();

        // Cotas que NINGUNA vista presente expresa — ahora por ancla, que es la señal real de
        // «falta una orientación». Sin señal de ejes de envolvente (null).
        var sinVista = dueñas.Count(i => !indices.Contains(i));

        var decision = InventorDrawingAutomation.Core.Layout.MinimalViewPlanner.Decide(usos, sinVista);
        var ortosSinCota = usos.Count(u => !u.IsIso && u.AssignedDimensionCount == 0);

        // ── GEOMETRÍA PROPIA por vista (96ª, petición del usuario) ───────────────────────────────
        // La regla pedida es: «una vista sin información relevante —cotas **O elementos que no
        // aparezcan en otras vistas**— no se debe ni dibujar». El primer criterio ya se mide; el
        // segundo NO se medía en absoluto, y es el que evita destruir información: una vista sin
        // cotas pero con geometría ÚNICA sí informa, y borrarla perdería una arista que no está en
        // ningún otro sitio.
        //
        // La señal ya existe en el snapshot: `CurveInfo.EdgeKey` es el `Edge.TransientKey` — la
        // identidad de la arista del modelo, la misma con la que se emparejan vista padre y detalle
        // sin confundir dos agujeros del mismo radio. Una arista es PROPIA de una vista si su clave
        // no aparece en ninguna otra.
        //
        // ⚠️ Las curvas SIN clave (`EdgeKey` null) no se pueden identificar entre vistas: se cuentan
        // aparte y NUNCA como propias. Dar por única una arista que no se sabe identificar sería
        // justo el error que este bloque existe para evitar.
        var clavesPorVista = snapshot.Views.ToDictionary(
            v => v.Index,
            v => v.Curves.Where(c => c.EdgeKey.HasValue).Select(c => c.EdgeKey!.Value).ToHashSet());

        var vecesQueApareceLaClave = new Dictionary<int, int>();
        foreach (var kv in clavesPorVista)
            foreach (var clave in kv.Value)
                vecesQueApareceLaClave[clave] = vecesQueApareceLaClave.TryGetValue(clave, out var n) ? n + 1 : 1;

        var propiasPorVista = snapshot.Views.ToDictionary(
            v => v.Index,
            v => clavesPorVista[v.Index].Count(c => vecesQueApareceLaClave[c] == 1));
        var sinClavePorVista = snapshot.Views.ToDictionary(
            v => v.Index,
            v => v.Curves.Count(c => !c.EdgeKey.HasValue));

        // El objetivo REAL de la regla: ortogonales sin cota Y sin geometría propia. Esas —y solo
        // esas— son las candidatas a no dibujarse.
        var mudas = snapshot.Views
            .Where(v => v.Kind != InventorDrawingAutomation.Core.Snapshot.ViewKind.Iso
                        && (cotasPorVista.TryGetValue(v.Index, out var c) ? c : 0) == 0
                        && propiasPorVista[v.Index] == 0)
            .ToList();

        var detalleGeom = string.Join(", ", snapshot.Views
            .Where(v => v.Kind != InventorDrawingAutomation.Core.Snapshot.ViewKind.Iso)
            .Select(v => $"{v.Name}:{(cotasPorVista.TryGetValue(v.Index, out var c) ? c : 0)}c/" +
                         $"{propiasPorVista[v.Index]}p/{sinClavePorVista[v.Index]}?"));

        qualityReport.Statistics["vistas_minimas"] =
            $"{usos.Count(u => !u.IsIso)} ortogonal(es), {ortosSinCota} SIN cota; " +
            (decision.SingleViewSufficient ? "bastaría UNA + iso; " : "") + decision.Reason;

        // `c` = cotas atribuidas por ancla · `p` = aristas PROPIAS (no están en ninguna otra vista)
        // · `?` = curvas sin clave, que no se pueden identificar y no cuentan como propias.
        qualityReport.Statistics["vistas_geometria"] =
            $"{mudas.Count} ortogonal(es) SIN cota NI geometría propia" +
            (mudas.Count > 0 ? $" ({string.Join(", ", mudas.Select(v => v.Name))})" : "") +
            $" — por vista: {detalleGeom}";

        if (ortosSinCota > 0)
            log($"[E9] {qualityReport.DrawingName}: {ortosSinCota} ortogonal(es) sin una sola cota — " +
                decision.Reason);
        if (mudas.Count > 0)
            log($"[E9-geom] {qualityReport.DrawingName}: {mudas.Count} ortogonal(es) MUDAS " +
                $"(sin cota ni arista propia): {string.Join(", ", mudas.Select(v => v.Name))}");
    }

    /// <summary>Escritura ATÓMICA (plan de métricas §10): temporal + reemplazo — nunca un
    /// artefacto a medias si la corrida muere escribiendo.</summary>
    private static void WriteAtomic(string path, string content)
    {
        var tmp = path + ".tmp";
        System.IO.File.WriteAllText(tmp, content);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        System.IO.File.Move(tmp, path);
    }
}
