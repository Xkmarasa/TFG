using Inventor;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Resuelve la correspondencia de puntos anclables entre una vista PADRE y su vista de DETALLE
/// (responsabilidad única, 32ª tanda — refactor pedido por el usuario tras el diagnóstico de la
/// corrida _102438: incluso con el mapeo calibrado, los anclajes de LinearShape — raíces de las
/// líneas auxiliares, que Inventor dibuja con un hueco respecto a la feature — quedaban a más de
/// la tolerancia al multiplicar ese hueco por el zoom).
///
/// Estrategia en dos niveles:
///  1. IDENTIDAD DE ARISTA — el anclaje del padre se resuelve al punto anclable más cercano de
///     SU PROPIA vista (tolerancia en papel del padre, sin multiplicar por el zoom: absorbe el
///     hueco de la línea auxiliar) y se salta al detalle por <c>Edge.TransientKey</c>: la MISMA
///     arista del modelo dibujada en ambas vistas. Exacto por construcción — no depende de
///     ningún mapeo de coordenadas. Es el mismo mecanismo de identidad que usa el QA de
///     cobertura. El intent (inicio/fin/centro) se elige por cercanía a la imagen mapeada
///     (el orden start/end de una curva no se conserva entre vistas).
///  2. MAPEO CALIBRADO (reserva, para curvas sin ModelGeometry — siluetas): imagen del anclaje
///     vía <see cref="DetailMigrationPlanner"/> (origen calibrado con los círculos emparejados)
///     y punto anclable del detalle más cercano con tolerancia escalada por el zoom.
///
/// Los escaneos COM de curvas se hacen UNA vez por vista y se cachean — el resolver se crea por
/// detalle y sirve a todas sus migraciones.
/// </summary>
internal sealed class DetailAnchorResolver
{
    private const int MaxCurvesScanned = 4000;

    // Emparejado anclaje→punto anclable EN LA VISTA PADRE (cm de papel del padre): absorbe el
    // hueco entre la feature y la raíz de la línea auxiliar sin confundir features vecinas.
    private const double ParentMatchToleranceCm = 0.35;

    private readonly DrawingView _parent;
    private readonly DrawingView _detail;
    private readonly double _zoom;
    private readonly (double X, double Y) _fenceCenter;
    private readonly (double X, double Y)? _mappingOrigin;

    private List<(DrawingCurve Curve, PointIntentEnum Intent, double X, double Y, int? EdgeKey)>? _parentPoints;
    private List<(DrawingCurve Curve, PointIntentEnum Intent, double X, double Y, int? EdgeKey)>? _detailPoints;
    private Dictionary<int, DrawingCurve>? _detailCurveByEdgeKey;

    public DetailAnchorResolver(
        DrawingView parent, DrawingView detail, double zoom,
        (double X, double Y) fenceCenter, (double X, double Y)? mappingOrigin)
    {
        _parent        = parent;
        _detail        = detail;
        _zoom          = zoom;
        _fenceCenter   = fenceCenter;
        _mappingOrigin = mappingOrigin;
    }

    /// <summary>
    /// Resuelve un anclaje del padre a (curva, intent, punto) del DETALLE; null si no hay
    /// correspondencia fiable por ninguna de las dos vías. <paramref name="via"/> describe el
    /// camino usado (o el motivo del fallo) para el log del llamador.
    /// </summary>
    /// <summary>Un punto anclable resuelto en el DETALLE: curva, intent y coordenadas.</summary>
    public readonly record struct AnchorMatch(DrawingCurve Curve, PointIntentEnum Intent, double X, double Y);

    /// <summary>
    /// Candidatos de anclaje en el detalle para un anclaje del padre, ordenados de más a menos
    /// probable (por cercanía a la imagen mapeada). Devuelve VARIOS porque el orden inicio/fin de
    /// una arista NO se conserva entre vistas: elegir solo el "más cercano" fallaba cuando el
    /// mapeo era impreciso (corrida _11:3x: lineal 19,5→10,5 mm, extremos intercambiados). El
    /// llamador prueba los candidatos y se queda con la combinación cuyo VALOR verifica — así los
    /// intercambios de extremo se recuperan en vez de perderse. Incluye los intents de la arista
    /// identificada (por TransientKey) y, como reserva, los puntos del detalle cercanos a la
    /// imagen mapeada.
    /// </summary>
    public IReadOnlyList<AnchorMatch> ResolveCandidates((double X, double Y) parentAnchor, out string via)
    {
        var result = new List<AnchorMatch>();

        (double X, double Y)? target = _mappingOrigin is (double ox, double oy)
            ? DetailMigrationPlanner.MapPoint((ox, oy), _fenceCenter, _zoom, parentAnchor)
            : null;

        // 1) Identidad de arista: TODOS los intents de la curva identificada.
        var parentPoints = _parentPoints ??= CollectAnchorPoints(_parent);
        var i = DetailMigrationPlanner.NearestIndex(
            parentPoints.Select(p => (p.X, p.Y)).ToList(), parentAnchor, ParentMatchToleranceCm);
        var byIdentity = false;
        if (i >= 0 && parentPoints[i].EdgeKey is int edgeKey &&
            DetailCurveByEdgeKey().TryGetValue(edgeKey, out var detailCurve))
        {
            foreach (var (intent, x, y) in IntentOptions(detailCurve))
                result.Add(new AnchorMatch(detailCurve, intent, x, y));
            byIdentity = result.Count > 0;
        }

        // 2) Mapeo calibrado (reserva): los puntos del detalle cercanos a la imagen mapeada.
        if (target is (double tx, double ty))
        {
            var detailPoints = _detailPoints ??= CollectAnchorPoints(_detail);
            var tol = DetailMigrationPlanner.AnchorTolerance(_zoom);
            var extras = detailPoints
                .Select(p => (p, D2: (p.X - tx) * (p.X - tx) + (p.Y - ty) * (p.Y - ty)))
                .Where(e => e.D2 <= tol * tol)
                .OrderBy(e => e.D2)
                .Take(3);
            foreach (var (p, _) in extras)
                if (!result.Any(r => ReferenceEquals(r.Curve, p.Curve) && r.Intent == p.Intent))
                    result.Add(new AnchorMatch(p.Curve, p.Intent, p.X, p.Y));
        }

        // Mejor candidato primero: por cercanía a la imagen mapeada (si la hay).
        if (target is (double gx, double gy))
            result = result
                .OrderBy(r => (r.X - gx) * (r.X - gx) + (r.Y - gy) * (r.Y - gy))
                .ToList();

        via = result.Count > 0
            ? (byIdentity ? "identidad de arista" : "mapeo calibrado")
            : (i < 0 ? "sin punto anclable cerca del anclaje en el padre" : "la arista del anclaje no se dibuja en el detalle");
        return result;
    }

    // Intents anclables de una curva (extremos, centro y punto medio), blindados por propiedad.
    private static IEnumerable<(PointIntentEnum Intent, double X, double Y)> IntentOptions(DrawingCurve curve)
    {
        var options = new List<(PointIntentEnum, double, double)>();
        try { if (curve.StartPoint is Point2d s) options.Add((PointIntentEnum.kStartPointIntent, s.X, s.Y)); } catch { }
        try { if (curve.EndPoint is Point2d e) options.Add((PointIntentEnum.kEndPointIntent, e.X, e.Y)); } catch { }
        try { if (curve.CenterPoint is Point2d c) options.Add((PointIntentEnum.kCenterPointIntent, c.X, c.Y)); } catch { }
        try { if (curve.MidPoint is Point2d m) options.Add((PointIntentEnum.kMidPointIntent, m.X, m.Y)); } catch { }
        return options;
    }

    private Dictionary<int, DrawingCurve> DetailCurveByEdgeKey()
    {
        if (_detailCurveByEdgeKey != null) return _detailCurveByEdgeKey;

        _detailCurveByEdgeKey = new Dictionary<int, DrawingCurve>();
        var scanned = 0;
        try
        {
            foreach (DrawingCurve curve in _detail.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScanned) break;
                try
                {
                    if (curve.ModelGeometry is Edge edge)
                        _detailCurveByEdgeKey.TryAdd(edge.TransientKey, curve);
                }
                catch { }
            }
        }
        catch { }

        return _detailCurveByEdgeKey;
    }

    // Puntos anclables de una vista (extremos de curvas y centros de círculos/arcos) con el
    // intent con el que se referencian y — si la curva expone ModelGeometry — la identidad de
    // su arista. Try/catch por propiedad: un círculo completo no tiene StartPoint/EndPoint.
    private static List<(DrawingCurve Curve, PointIntentEnum Intent, double X, double Y, int? EdgeKey)> CollectAnchorPoints(DrawingView view)
    {
        var points = new List<(DrawingCurve, PointIntentEnum, double, double, int?)>();
        var scanned = 0;
        try
        {
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScanned) break;

                int? edgeKey = null;
                try { if (curve.ModelGeometry is Edge edge) edgeKey = edge.TransientKey; } catch { }

                try { if (curve.StartPoint is Point2d s) points.Add((curve, PointIntentEnum.kStartPointIntent, s.X, s.Y, edgeKey)); } catch { }
                try { if (curve.EndPoint is Point2d e) points.Add((curve, PointIntentEnum.kEndPointIntent, e.X, e.Y, edgeKey)); } catch { }
                try { if (curve.CenterPoint is Point2d c) points.Add((curve, PointIntentEnum.kCenterPointIntent, c.X, c.Y, edgeKey)); } catch { }
                // Punto MEDIO (32ª tanda, refinamiento): algunas lineales anclan al medio de una
                // arista (simetrías, ejes) y quedaban "sin punto anclable" cuando su ancla no caía
                // sobre un extremo — casos 35/60 mm de la corrida _11:3x.
                try { if (curve.MidPoint is Point2d m) points.Add((curve, PointIntentEnum.kMidPointIntent, m.X, m.Y, edgeKey)); } catch { }
            }
        }
        catch { }

        return points;
    }
}
