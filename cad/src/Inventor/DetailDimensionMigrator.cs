using Inventor;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Migra las cotas de un clúster denso a su vista de DETALLE ya creada: recrea radios/⌀, ángulos
/// y lineales sobre la geometría del detalle, abanica los radios y borra cada original solo si su
/// recreada se verificó. Responsabilidad ÚNICA, extraída de PartDrawingBuilder en la 32ª tanda
/// (refactor pedido por el usuario tras los bugs recurrentes de migración): PartDrawingBuilder
/// DETECTA clústeres y CREA la vista de detalle; esta clase hace la migración.
///
/// Emparejado de geometría por IDENTIDAD DE ARISTA (<c>Edge.TransientKey</c>): tanto los radios
/// como los anclajes lineales (vía <see cref="DetailAnchorResolver"/>) reencuentran la MISMA
/// arista del modelo en el detalle, en vez de emparejar por proximidad de coordenadas (que el
/// zoom rompía) o por valor de radio (que confunde dos agujeros del mismo tamaño). El mapeo
/// calibrado (<see cref="DetailMigrationPlanner"/>) queda de reserva para siluetas sin
/// <c>ModelGeometry</c>.
/// </summary>
internal sealed class DetailDimensionMigrator
{
    private const int    MaxCurvesScanned            = 4000;
    private const double CoveredRadiusToleranceCm    = 0.001; // 0,01 mm
    private const double DetailAngleMatchToleranceDeg = 0.75;
    private const int    DetailMaxLinesForAngles      = 80;

    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public DetailDimensionMigrator(Application inventorApp, Action<string> log)
    {
        _inventorApp = inventorApp;
        _log = log;
    }

    public readonly record struct MigrationCounts(int Radials, int Angulars, int Linears);

    /// <summary>
    /// Migra el clúster al detalle. Actualiza <paramref name="dims"/> (quita originales, añade
    /// recreadas) y <paramref name="alreadyMigrated"/> (para que ningún original migre a dos
    /// detalles). Devuelve el recuento por tipo para el log del llamador.
    /// </summary>
    public MigrationCounts Migrate(
        Sheet sheet, DrawingView parentView, DrawingView detail, DenseCluster cluster,
        (double X, double Y) fenceCenter, double zoom,
        List<GeneralDimension> dims, HashSet<GeneralDimension> alreadyMigrated, Box2d? sheetBorder)
    {
        var tg = _inventorApp.TransientGeometry;
        var dimensions = sheet.DrawingDimensions.GeneralDimensions;

        var detailCircles = CollectCirclesOfView(detail);
        var migratedInfos = new List<(GeneralDimension Dim, (double X, double Y) Anchor)>();

        // Pares de calibración del mapeo valla→detalle: cada radio migrado da la correspondencia
        // EXACTA entre un punto del padre (su centro) y su imagen en el detalle.
        var calibrationPairs = new List<((double X, double Y) Parent, (double X, double Y) Detail)>();

        var migratedRadials = MigrateRadials(
            sheet, dimensions, detail, cluster, detailCircles, dims, alreadyMigrated,
            sheetBorder, tg, migratedInfos, calibrationPairs);

        FanMigratedRadials(migratedInfos, detail, sheetBorder, tg);

        var migratedAngles = 0;
        foreach (var angEntry in cluster.Angulars)
        {
            if (alreadyMigrated.Contains(angEntry.Dim)) continue; // ya vive en otro detalle
            if (TryMigrateAngular(sheet, detail, angEntry, dimensions, dims))
            {
                alreadyMigrated.Add(angEntry.Dim);
                migratedAngles++;
            }
        }

        // Resolutor de anclajes padre→detalle: IDENTIDAD de arista primero (inmune al hueco de
        // las líneas auxiliares que el mapeo por proximidad no absorbía), mapeo CALIBRADO como
        // reserva. El origen calibrado corrige que el centro de caja del detalle incluye su
        // etiqueta (corrida _101116: con el centro de caja, los anclajes mapeados fallaban SIEMPRE).
        var mappingOrigin = DetailMigrationPlanner.CalibrateOrigin(fenceCenter, zoom, calibrationPairs)
                            ?? InventorViews.TryCenter(detail);
        var anchorResolver = new DetailAnchorResolver(parentView, detail, zoom, fenceCenter, mappingOrigin);

        var migratedLinears = 0;
        foreach (var linEntry in cluster.Linears)
        {
            if (alreadyMigrated.Contains(linEntry.Dim)) continue; // ya vive en otro detalle
            if (TryMigrateLinear(sheet, detail, linEntry, dimensions, dims, sheetBorder, anchorResolver))
            {
                alreadyMigrated.Add(linEntry.Dim);
                migratedLinears++;
            }
        }

        return new MigrationCounts(migratedRadials, migratedAngles, migratedLinears);
    }

    // ── Radios/⌀ ────────────────────────────────────────────────────────────
    private int MigrateRadials(
        Sheet sheet, GeneralDimensions dimensions, DrawingView detail, DenseCluster cluster,
        List<DetailCircle> detailCircles, List<GeneralDimension> dims, HashSet<GeneralDimension> alreadyMigrated,
        Box2d? sheetBorder, TransientGeometry tg,
        List<(GeneralDimension Dim, (double X, double Y) Anchor)> migratedInfos,
        List<((double X, double Y) Parent, (double X, double Y) Detail)> calibrationPairs)
    {
        var migrated = 0;
        foreach (var entry in cluster.Radials)
        {
            if (alreadyMigrated.Contains(entry.Dim)) continue; // ya vive en otro detalle
            try
            {
                var match = MatchDetailCircle(entry, detailCircles);
                if (match == null)
                {
                    _log($"[DetailMigrator] La cota radial de {entry.RadiusCm * 10:F1} mm del clúster no encontró " +
                         "curva equivalente en el detalle — se queda en la vista principal.");
                    continue;
                }

                var anchor = match.Value.OnCurve
                             ?? (InventorViews.TryCenter(detail) is var vc && vc.HasValue ? vc.Value : (0, 0));
                const double diagX = 0.7071, diagY = 0.7071;
                var reach = InventorViews.RadialExitDistance(anchor.X, anchor.Y, diagX, diagY, detail, sheetBorder, 1.5);
                var textPoint = tg.CreatePoint2d(anchor.X + diagX * reach, anchor.Y + diagY * reach);

                var newDim = entry.Dim is DiameterGeneralDimension
                    ? (GeneralDimension)dimensions.AddDiameter(textPoint, sheet.CreateGeometryIntent(match.Value.Curve))
                    : (GeneralDimension)dimensions.AddRadius(textPoint, sheet.CreateGeometryIntent(match.Value.Curve));

                dims.Add(newDim);
                migratedInfos.Add((newDim, anchor));
                if (match.Value.Center is (double matchCx, double matchCy))
                    calibrationPairs.Add((entry.Center, (matchCx, matchCy)));
                alreadyMigrated.Add(entry.Dim);
                migrated++;
                try { entry.Dim.Delete(); dims.Remove(entry.Dim); } catch { }
            }
            catch (Exception ex)
            {
                _log($"[DetailMigrator] No se pudo migrar una cota radial al detalle: {ex.Message}");
            }
        }

        return migrated;
    }

    /// <summary>
    /// Empareja el radio del padre con su curva en el detalle. Preferencia por IDENTIDAD de
    /// arista (mismo <c>TransientKey</c> — distingue dos agujeros del mismo radio, 32ª tanda);
    /// si el padre no tenía arista o esa arista no se dibuja en el detalle, reserva por VALOR de
    /// radio (tolerancia relativa, como antes).
    /// </summary>
    private static DetailCircle? MatchDetailCircle(RadialFanEntry entry, List<DetailCircle> detailCircles)
    {
        if (entry.SourceEdgeKey is int key)
        {
            foreach (var c in detailCircles)
                if (c.EdgeKey == key)
                    return c;
        }

        var tolerance = Math.Max(CoveredRadiusToleranceCm * 5, entry.RadiusCm * 0.01);
        DetailCircle? best = null;
        var bestError = double.MaxValue;
        foreach (var c in detailCircles)
        {
            var error = Math.Abs(c.RadiusCm - entry.RadiusCm);
            if (error <= tolerance && error < bestError) { bestError = error; best = c; }
        }

        return best;
    }

    // Abanico POR CONSTRUCCIÓN de las migradas: cada una sale por su rayo radial desde el CENTRO
    // del detalle, con la variante MONÓTONA (25ª tanda) que asigna los slots en el mismo orden
    // angular que las anclas — los leaders no pueden cruzarse por construcción.
    private void FanMigratedRadials(
        List<(GeneralDimension Dim, (double X, double Y) Anchor)> migratedInfos,
        DrawingView detail, Box2d? sheetBorder, TransientGeometry tg)
    {
        if (migratedInfos.Count < 2 || InventorViews.TryCenter(detail) is not (double fanCx, double fanCy))
            return;

        var angles = migratedInfos
            .Select(m => Math.Atan2(m.Anchor.Y - fanCy, m.Anchor.X - fanCx))
            .ToArray();
        var directions = RadialFanPlanner.PlanDirectionsMonotone(angles);

        for (var i = 0; i < migratedInfos.Count; i++)
        {
            var (dx, dy) = directions[i];
            var reach = InventorViews.RadialExitDistance(
                migratedInfos[i].Anchor.X, migratedInfos[i].Anchor.Y, dx, dy, detail, sheetBorder, 1.5);
            try
            {
                migratedInfos[i].Dim.Text.Origin = tg.CreatePoint2d(
                    migratedInfos[i].Anchor.X + dx * reach, migratedInfos[i].Anchor.Y + dy * reach);
            }
            catch { }
        }
    }

    // ── Ángulos ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Recrea una cota angular sobre el DETALLE: busca la pareja de rectas visibles cuya apertura
    /// (o su suplementario) coincide con el valor de la cota y cuyo vértice cae dentro del detalle,
    /// crea la angular con el texto sobre la bisectriz y VERIFICA el valor creado — si Inventor
    /// eligió otro sector, se borra la nueva y la original se queda donde estaba.
    /// </summary>
    private bool TryMigrateAngular(
        Sheet sheet, DrawingView detail, AngularDetailEntry entry,
        GeneralDimensions dimensions, List<GeneralDimension> dims)
    {
        try
        {
            double dLeft, dRight, dBottom, dTop;
            try
            {
                dLeft = detail.Left; dRight = detail.Left + detail.Width;
                dBottom = detail.Top - detail.Height; dTop = detail.Top;
            }
            catch { return false; }

            // Rectas visibles del detalle.
            var lines = new List<(DrawingCurve Curve, double Sx, double Sy, double Ex, double Ey, double MidX, double MidY)>();
            var scanned = 0;
            foreach (DrawingCurve curve in detail.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScanned || lines.Count >= DetailMaxLinesForAngles) break;
                try
                {
                    if (curve.ProjectedCurveType != Curve2dTypeEnum.kLineSegmentCurve2d) continue;
                    var s = curve.StartPoint;
                    var e = curve.EndPoint;
                    if (Math.Sqrt(Math.Pow(e.X - s.X, 2) + Math.Pow(e.Y - s.Y, 2)) < 0.3) continue;
                    lines.Add((curve, s.X, s.Y, e.X, e.Y, (s.X + e.X) / 2.0, (s.Y + e.Y) / 2.0));
                }
                catch { }
            }
            if (lines.Count < 2)
            {
                _log($"[DetailMigrator] El ángulo de {entry.ValueDeg:F1}° no migró: el detalle no muestra ni dos " +
                     "rectas emparejables — se queda en la vista principal.");
                return false;
            }

            // El ángulo entre RECTAS vive en [0°,90°]: la cota puede ser ese ángulo o su
            // suplementario (una cota de 120° se dibuja entre rectas que se cortan a 60°).
            var target = entry.ValueDeg % 180.0;

            (int I, int J, double Vx, double Vy)? best = null;
            var bestError = DetailAngleMatchToleranceDeg;
            var nearestError = double.MaxValue; // diagnóstico: la mejor desviación vista, aun fuera de tolerancia
            for (var i = 0; i < lines.Count; i++)
            for (var j = i + 1; j < lines.Count; j++)
            {
                var a1 = Math.Atan2(lines[i].Ey - lines[i].Sy, lines[i].Ex - lines[i].Sx);
                var a2 = Math.Atan2(lines[j].Ey - lines[j].Sy, lines[j].Ex - lines[j].Sx);
                var between = Math.Abs(a1 - a2) * 180.0 / Math.PI % 180.0;
                var acute = Math.Min(between, 180.0 - between);

                var error = Math.Min(Math.Abs(acute - target), Math.Abs((180.0 - acute) - target));
                nearestError = Math.Min(nearestError, error);
                if (error >= bestError) continue;

                // Vértice real (intersección de las rectas) dentro del detalle.
                var rx = lines[i].Ex - lines[i].Sx; var ry = lines[i].Ey - lines[i].Sy;
                var qx = lines[j].Ex - lines[j].Sx; var qy = lines[j].Ey - lines[j].Sy;
                var cross = rx * qy - ry * qx;
                if (Math.Abs(cross) < 1e-9) continue;
                var t = ((lines[j].Sx - lines[i].Sx) * qy - (lines[j].Sy - lines[i].Sy) * qx) / cross;
                var vx = lines[i].Sx + t * rx;
                var vy = lines[i].Sy + t * ry;
                if (vx < dLeft || vx > dRight || vy < dBottom || vy > dTop) continue;

                bestError = error;
                best = (i, j, vx, vy);
            }

            if (!best.HasValue)
            {
                var nearest = nearestError == double.MaxValue ? "n/d" : $"{nearestError:F2}°";
                _log($"[DetailMigrator] El ángulo de {entry.ValueDeg:F1}° no migró: ninguna pareja de rectas del " +
                     $"detalle coincide con su apertura y vértice (mejor desviación {nearest}) — se queda en la vista principal.");
                return false;
            }
            var (bi, bj, bvx, bvy) = best.Value;

            // Texto sobre la bisectriz del sector donde viven ambas rectas.
            var u1 = InventorViews.NormalizeDir(lines[bi].MidX - bvx, lines[bi].MidY - bvy);
            var u2 = InventorViews.NormalizeDir(lines[bj].MidX - bvx, lines[bj].MidY - bvy);
            var (bx, by) = InventorViews.NormalizeDir(u1.X + u2.X, u1.Y + u2.Y);
            if (Math.Abs(bx) < 1e-6 && Math.Abs(by) < 1e-6) { bx = 0.7071; by = 0.7071; }

            var textPoint = _inventorApp.TransientGeometry.CreatePoint2d(bvx + bx * 2.0, bvy + by * 2.0);

            var newDim = (GeneralDimension)dimensions.AddAngular(
                textPoint,
                sheet.CreateGeometryIntent(lines[bi].Curve),
                sheet.CreateGeometryIntent(lines[bj].Curve));

            // Verificación del sector: si la cota creada no mide lo que la original, fuera.
            var createdDeg = ToDegrees(DrawingLayoutHelpers.EffectiveModelValue(newDim));
            if (Math.Abs(createdDeg - entry.ValueDeg) > 1.0)
            {
                try { newDim.Delete(); } catch { }
                _log($"[DetailMigrator] El ángulo de {entry.ValueDeg:F1}° no migró: la angular recreada mide " +
                     $"{createdDeg:F1}° (otro sector) — se queda en la vista principal.");
                return false;
            }

            dims.Add(newDim);
            try { entry.Dim.Delete(); dims.Remove(entry.Dim); } catch { }
            return true;
        }
        catch (Exception ex)
        {
            _log($"[DetailMigrator] No se pudo migrar una cota angular al detalle: {ex.Message}");
            return false;
        }
    }

    // ── Lineales ────────────────────────────────────────────────────────────
    // Tope de combinaciones de anclaje a probar por lineal (candidato1 × candidato2). El primero
    // suele verificar; el resto solo se prueba cuando el mapeo intercambió extremos.
    private const int MaxLinearAnchorCombos = 9;

    /// <summary>
    /// Recrea una cota lineal corta sobre el DETALLE. Los anclajes se resuelven con
    /// <see cref="DetailAnchorResolver"/> (identidad de arista + mapeo calibrado), que devuelve
    /// VARIOS candidatos por anclaje; se prueban combinaciones (mejor primero) y se conserva la
    /// primera cuyo VALOR verifica — así los intercambios inicio/fin que antes se perdían
    /// (corrida _11:3x, lineal 19,5→10,5 mm) se recuperan. Toda cota recreada que no verifica se
    /// borra; si ninguna combinación cuadra, la original se queda donde estaba.
    /// </summary>
    private bool TryMigrateLinear(
        Sheet sheet, DrawingView detail, LinearDetailEntry entry,
        GeneralDimensions dimensions, List<GeneralDimension> dims, Box2d? sheetBorder,
        DetailAnchorResolver resolver)
    {
        try
        {
            var cand1 = resolver.ResolveCandidates(entry.Anchor1, out var via1);
            var cand2 = resolver.ResolveCandidates(entry.Anchor2, out var via2);
            if (cand1.Count == 0 || cand2.Count == 0)
            {
                _log($"[DetailMigrator] La lineal de {entry.ValueCm * 10:F1} mm no migró: " +
                     $"1º anclaje → {via1}; 2º anclaje → {via2} — se queda en la vista principal.");
                return false;
            }

            var tolerance = Math.Max(0.02, entry.ValueCm * 0.01);
            var attempts = 0;
            var closestErr = double.MaxValue;

            foreach (var m1 in cand1)
            foreach (var m2 in cand2)
            {
                // Los dos anclajes no pueden resolver al mismo punto.
                if (ReferenceEquals(m1.Curve, m2.Curve) && m1.Intent == m2.Intent) continue;
                if (++attempts > MaxLinearAnchorCombos) goto done;

                // Texto: punto medio del tramo, sacado en perpendicular hacia FUERA del detalle.
                var mx = (m1.X + m2.X) / 2.0;
                var my = (m1.Y + m2.Y) / 2.0;
                var (px, py) = InventorViews.NormalizeDir(-(m2.Y - m1.Y), m2.X - m1.X);
                if (Math.Abs(px) < 1e-9 && Math.Abs(py) < 1e-9) (px, py) = (0.7071, 0.7071);
                if (InventorViews.TryCenter(detail) is (double dcx, double dcy) &&
                    px * (mx - dcx) + py * (my - dcy) < 0)
                    (px, py) = (-px, -py);
                var reach = InventorViews.RadialExitDistance(mx, my, px, py, detail, sheetBorder, 1.2);
                var textPoint = _inventorApp.TransientGeometry.CreatePoint2d(mx + px * reach, my + py * reach);

                GeneralDimension newDim;
                try
                {
                    newDim = (GeneralDimension)dimensions.AddLinear(
                        textPoint,
                        sheet.CreateGeometryIntent(m1.Curve, m1.Intent),
                        sheet.CreateGeometryIntent(m2.Curve, m2.Intent),
                        entry.DimType);
                }
                catch { continue; }

                // Verificación del VALOR: si cuadra, se conserva; si no, se borra y se prueba la
                // siguiente combinación de extremos.
                var created = DrawingLayoutHelpers.EffectiveModelValue(newDim);
                var err = Math.Abs(created - entry.ValueCm);
                closestErr = Math.Min(closestErr, err);
                if (err <= tolerance)
                {
                    dims.Add(newDim);
                    try { entry.Dim.Delete(); dims.Remove(entry.Dim); } catch { }
                    return true;
                }

                try { newDim.Delete(); } catch { }
            }

        done:
            var closest = closestErr == double.MaxValue ? "n/d" : $"{closestErr * 10:F1} mm de error";
            _log($"[DetailMigrator] La lineal de {entry.ValueCm * 10:F1} mm no migró: ninguna de {attempts} " +
                 $"combinación(es) de anclaje verifica el valor (mejor: {closest}; vía 1º {via1}, 2º {via2}) — " +
                 "se queda en la vista principal.");
            return false;
        }
        catch (Exception ex)
        {
            _log($"[DetailMigrator] No se pudo migrar una cota lineal al detalle: {ex.Message}");
            return false;
        }
    }

    // ── Escaneo de círculos del detalle ──────────────────────────────────────
    private readonly record struct DetailCircle(
        DrawingCurve Curve, double RadiusCm, (double X, double Y)? OnCurve, (double X, double Y)? Center, int? EdgeKey);

    // Curvas circulares de una vista con su radio de MODELO, un punto sobre ellas, su centro (para
    // calibrar el mapeo) y la identidad de su arista (para emparejar por TransientKey).
    private static List<DetailCircle> CollectCirclesOfView(DrawingView view)
    {
        var result = new List<DetailCircle>();
        double viewScale = 0;
        try { viewScale = view.Scale; } catch { }

        var scanned = 0;
        try
        {
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScanned) break;
                try
                {
                    if (curve.ProjectedCurveType is not (Curve2dTypeEnum.kCircleCurve2d or Curve2dTypeEnum.kCircularArcCurve2d))
                        continue;

                    int? edgeKey = null;
                    double? radiusCm;
                    if (curve.ModelGeometry is Edge edge)
                    {
                        try { edgeKey = edge.TransientKey; } catch { }
                        radiusCm = DrawingQualityAnalyzer.TryGetEdgeRadiusCm(edge)
                                   ?? DrawingQualityAnalyzer.TryGetCurveRadiusCm(curve, viewScale);
                    }
                    else
                    {
                        radiusCm = DrawingQualityAnalyzer.TryGetCurveRadiusCm(curve, viewScale);
                    }
                    if (radiusCm is not double r) continue;

                    (double X, double Y)? onCurve = null;
                    try { if (curve.MidPoint is Point2d mp) onCurve = (mp.X, mp.Y); } catch { }
                    if (onCurve == null)
                        try { if (curve.StartPoint is Point2d sp) onCurve = (sp.X, sp.Y); } catch { }

                    (double X, double Y)? center = null;
                    try { if (curve.CenterPoint is Point2d cp) center = (cp.X, cp.Y); } catch { }

                    result.Add(new DetailCircle(curve, r, onCurve, center, edgeKey));
                }
                catch { }
            }
        }
        catch { }

        return result;
    }

    // Los valores angulares de Inventor vienen en radianes; se normaliza por rango (≤2π).
    private static double ToDegrees(double value) =>
        value <= Math.PI * 2 + 0.01 ? value * 180.0 / Math.PI : value;
}
