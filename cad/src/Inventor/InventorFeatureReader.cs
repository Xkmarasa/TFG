using Inventor;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// ADAPTADOR COM del subsistema de Feature Recognition (FeatureRecognition.md §2/§6, paso 1 del
/// roadmap): traduce los <c>SurfaceBody</c> de una pieza (o de una ocurrencia de ensamblaje) al
/// modelo geométrico NEUTRAL <see cref="Body3D"/> que consumen los motores puros de
/// <c>Core/Features</c>, <c>Core/GeometryRelations</c> y <c>Core/Rules/FeatureSemanticBridge</c>.
/// Es el ÚNICO punto donde la geometría 3D real de Inventor entra al reconocimiento: los motores
/// nunca ven COM. Antes de esto solo se probaban con cuerpos sintéticos (82ª); esta es la entrada
/// de geometría REAL (paso 1, 83ª).
///
/// Disciplina COM (INVENTOR_BUGS.md): una sola pasada por cuerpo; cada valor devuelto se lee una
/// vez a un local (nada de LINQ sobre colecciones COM); TODO va blindado — cualquier fallo de una
/// cara se salta y cualquier fallo del cuerpo devuelve <c>null</c> (el consumidor sigue exactamente
/// como sin lector). Lee CARAS PLANAS (normal + punto + área) y CILÍNDRICAS (eje + punto + radio +
/// área→extensión); esferas/toros/NURBS no las consume ningún motor y se omiten. Las CÓNICAS se
/// leen SOLO con <see cref="EnableBendFaceReading"/> (B3.1, 30ª — el eje de la rolada cónica);
/// con el flag OFF se omiten como siempre.
///
/// La clasificación INTERNO/EXTERNO de un cilindro (material fuera = agujero) se decide con la
/// NORMAL de la superficie (<c>SurfaceEvaluator.GetNormalAtPoint</c>, firma confirmada por
/// reflexión): si la normal apunta HACIA el eje, el material está fuera y es un agujero. Si el
/// evaluador falla, un respaldo por TAMAÑO (un bore es un cilindro pequeño frente al cuerpo). El
/// pasante/ciego se estima comparando la extensión axial de la cara con el grosor del cuerpo a lo
/// largo de ese eje — heurística documentada, que la primera corrida real afinará.
///
/// ROSCA (85ª-bis, cierra el pendiente de F.2b): una cara cilíndrica lleva la etiqueta "rosca"
/// (<see cref="HoleRecognitionEngine.ThreadTag"/>) cuando su feature de origen
/// (<c>Face.CreatedByFeature</c>, firma confirmada por reflexión) es un <c>ThreadFeature</c> o un
/// <c>HoleFeature</c> con <c>Tapped=true</c> — la rosca NO es geométrica en la cara, vive en el
/// árbol de features. Blindado: cualquier fallo → sin etiqueta (comportamiento previo). Pendiente
/// de VALIDAR en la próxima corrida real (buscar "roscado(s)" en `features_3d` de piezas con rosca).
/// </summary>
public static class InventorFeatureReader
{
    /// <summary>Interruptor maestro de bisección (memoria del proyecto: <c>static readonly</c> para
    /// apagar cualquier cambio de comportamiento). En <c>true</c> el reconocimiento 3D se cablea al
    /// flujo; en <c>false</c> los consumidores quedan EXACTAMENTE como antes (sin lector). REVERT =
    /// false. No cambia geometría ni score: solo añade Estadísticas y aristas de grafo (aditivo).</summary>
    public static readonly bool Enabled = true;

    /// <summary>
    /// 🔬 **B3.1 (30ª, orden del usuario tras el CoverageMap de B2b)**: los DOS modos de fallo
    /// del lector que dejaban chapas Bent sin señal de eje para B3 — medidos en 4 de 13 Bent
    /// del canario+Tolva (P004 · P011 · Cono 1 · Escudo vibrante):
    /// 1. **Caras CÓNICAS**: se omitían (§ReadFace) ⇒ un cuerpo solo-cónicas (el CONO de una
    ///    tolva — la pieza de la familia por excelencia) devolvía `drafts=0` ⇒ Body3D null ⇒
    ///    «cuerpo no expone caras». Con ON se leen como `FaceKind.Conical` (eje + radio base +
    ///    área) — ADITIVO para el resto de motores: todos filtran por `Cylindrical`/`Planar` y
    ///    ninguno consume `Conical` salvo el `BendViewSelector` (el eje del cono ES el eje de
    ///    la rolada cónica).
    /// 2. **Extensión de caras PARCIALES**: `extensión = área/(2π·r)` asume vuelta COMPLETA —
    ///    una cara de pliegue de ángulo θ queda infravalorada por θ/2π (22° = ×16) y cae como
    ///    «punzonado» en el filtro de B3 (extensión ≤ 1,5×espesor). Con ON la extensión se mide
    ///    REAL: proyección de los vértices de las aristas de la cara sobre su eje (blindada;
    ///    sin vértices legibles = fórmula de siempre, que para el cilindro COMPLETO es exacta).
    /// ⚠️ Radio de impacto declarado: la extensión alimenta también `DepthCm`/`IsThrough` de los
    /// agujeros — para cilindros COMPLETOS ambas vías coinciden por construcción (área/(2πr)=h);
    /// solo cambian las caras PARCIALES (medios agujeros de borde), y un vuelco pasante↔ciego
    /// puede en teoría tocar la matriz de cobertura que juzga supresiones ⇒ **cambia la salida
    /// ⇒ OFF hasta su A/B** (sujetos: Tolva `20260806_110134` — tiene los DOS defectos: Cono 1 y
    /// Escudo — y canario `_101806` — P004/P011). Gates: los sin-señal ganan decisión · los ya
    /// decididos NO cambian · score/banco plano a plano · Document de los pares. REVERT: false.
    /// </summary>
    /// 📊 **A/B QUIRÚRGICA POSITIVA (30ª tarde, 06-08)** — con `--resume` sobre copias del brazo
    /// A (solo se regeneraron los 13 planos afectados, no 52): **los 4 sin-señal GANAN decisión**
    /// (Cono 1 ⇒ Top por CÓNICAS, cotas 3→8 y `sin_cubrir` 4→2 · Escudo ⇒ Front, score 100
    /// intacto · P004 ⇒ Front · P011 ⇒ Right, el pliegue de 22° rescatado) ⇒ **cobertura de B3
    /// 11/15 → 15/15 Bent** · canario **23/25 idénticos** con los 5 ya decididos INTACTOS ·
    /// **banco = los MISMOS 7 rojos declarados, 0 nuevos** (P011 98 = su listón exacto).
    /// ⚠️ Efecto declarado y ACEPTADO en la orden: la **Virola** re-funda su decisión sobre las
    /// 16 caras REALES de la rolada (Top→Right, score 92→96) y su cobertura de Ø grandes baja —
    /// si ese plano necesita las DOS vistas de perfil, es trabajo de S2/S3, no de B3.1.
    /// ⚡ **ADOPTADO (06-08, orden del usuario, 30ª)**: `=true` EN PRODUCCIÓN — el lector ve las
    /// cónicas y mide la extensión real; B3 decide en el 100 % de las chapas Bent medidas.
    /// REVERT: false.
    public static bool EnableBendFaceReading = true;

    /// <summary>Tope de caras leídas por cuerpo (patrón <c>MaxCurvesScannedPerView</c> de
    /// DrawingCreator): una malla patológica no debe congelar la lectura.</summary>
    private const int MaxFacesPerBody = 20000;

    /// <summary>Fracción del lado menor del cuerpo por debajo de la cual un cilindro se toma como
    /// agujero cuando la normal no se pudo evaluar (respaldo).</summary>
    private const double InternalSizeFraction = 0.5;

    /// <summary>Fracción del grosor del cuerpo (a lo largo del eje) que la extensión de un agujero
    /// debe alcanzar para tomarlo como PASANTE.</summary>
    private const double ThroughSpanFraction = 0.85;

    /// <summary>Lee el <see cref="Body3D"/> neutral de una PIEZA (coordenadas locales de la pieza).
    /// Solo para <c>PartDocument</c>; para un ensamblaje devuelve null (un .iam no tiene cuerpos
    /// propios — sus piezas se leen por ocurrencia). Null ante cualquier fallo.</summary>
    public static Body3D? TryReadPartBody(Document modelDocument, Action<string> log)
    {
        if (!Enabled) return null;
        try
        {
            if (modelDocument is not PartDocument part)
                return null;
            return ReadBodies(part.ComponentDefinition.SurfaceBodies, log);
        }
        catch (Exception ex)
        {
            log($"[InventorFeatureReader] No se pudo leer la geometría de la pieza: {ex.Message} — se sigue sin señal 3D.");
            return null;
        }
    }

    /// <summary>Lee el <see cref="Body3D"/> neutral de una OCURRENCIA de ensamblaje (coordenadas de
    /// ENSAMBLAJE — <c>occurrence.SurfaceBodies</c> ya llega transformada), para la coaxialidad
    /// ENTRE componentes del grafo. Null ante cualquier fallo.</summary>
    public static Body3D? TryReadOccurrenceBody(ComponentOccurrence occurrence, Action<string> log)
    {
        if (!Enabled) return null;
        try
        {
            if (occurrence.Suppressed) return null;
            return ReadBodies(occurrence.SurfaceBodies, log);
        }
        catch (Exception ex)
        {
            log($"[InventorFeatureReader] No se pudo leer la geometría de '{SafeName(occurrence)}': {ex.Message} — se sigue sin señal 3D.");
            return null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────

    private static Body3D? ReadBodies(SurfaceBodies bodies, Action<string> log)
    {
        var drafts = new List<FaceDraft>();
        var bbox = new BoundingAccumulator();
        var scanned = 0;

        foreach (SurfaceBody body in bodies)
        {
            foreach (Face face in body.Faces)
            {
                if (++scanned > MaxFacesPerBody)
                {
                    log($"[InventorFeatureReader] Cuerpo con más de {MaxFacesPerBody} caras — se detiene la lectura (parcial).");
                    break;
                }

                try
                {
                    var draft = ReadFace(face, bbox);
                    if (draft != null) drafts.Add(draft);
                }
                catch
                {
                    // Cara ilegible (geometría nula, tipo raro): se salta, no rompe el cuerpo.
                }
            }
        }

        if (drafts.Count == 0) return null;

        var minDim = bbox.MinDimension;
        var faces = new List<Face3D>(drafts.Count);
        foreach (var d in drafts)
            faces.Add(d.Materialize(bbox, minDim));

        return new Body3D(faces, Array.Empty<Edge3D>());
    }

    private static FaceDraft? ReadFace(Face face, BoundingAccumulator bbox)
    {
        var surfaceType = face.SurfaceType;

        if (surfaceType == SurfaceTypeEnum.kPlaneSurface)
        {
            if (face.Geometry is not Plane plane) return null;
            var normal = ToVec(plane.Normal);
            var origin = ToVec(plane.RootPoint);
            var area = SafeArea(face);
            bbox.Add(origin);
            return new FaceDraft(FaceKind.Planar, origin, normal, area, radiusCm: 0, internalProbe: null, threaded: false);
        }

        if (surfaceType == SurfaceTypeEnum.kCylinderSurface)
        {
            if (face.Geometry is not Cylinder cyl) return null;
            var axis = ToVec(cyl.AxisVector).Normalized();
            var basePt = ToVec(cyl.BasePoint);
            var radius = cyl.Radius;
            var area = SafeArea(face);
            bbox.Add(basePt);

            // Punto sobre la superficie = base + perpendicular al eje · radio.
            var perp = AnyPerpendicular(axis);
            var surfacePoint = basePt + perp * radius;
            bbox.Add(surfacePoint);

            bool? internalProbe = ProbeInternal(face, surfacePoint, perp);
            var threaded = ProbeThread(face);
            // B3.1: extensión REAL de la cara a lo largo del eje (vértices proyectados) — para
            // caras PARCIALES la fórmula de área infravalora por θ/2π. Solo con el flag.
            var realExtent = EnableBendFaceReading ? TryAxialExtent(face, basePt, axis) : null;
            return new FaceDraft(FaceKind.Cylindrical, basePt, axis, area, radius, internalProbe, threaded, realExtent);
        }

        // B3.1 (30ª): caras CÓNICAS — el eje del cono ES el eje de la rolada cónica (el Cono de
        // la tolva devolvía cuerpo-null por esta omisión). Solo el BendViewSelector las consume;
        // jamás son candidatas a agujero (HoleRecognition filtra Cylindrical). Con el flag OFF
        // se omiten EXACTAMENTE como siempre.
        if (surfaceType == SurfaceTypeEnum.kConeSurface && EnableBendFaceReading)
        {
            if (face.Geometry is not Cone cone) return null;
            var axis = ToVec(cone.AxisVector).Normalized();
            var basePt = ToVec(cone.BasePoint);
            var radius = cone.Radius; // radio de la BASE — suficiente para el filtro de punzonado
            var area = SafeArea(face);
            bbox.Add(basePt);
            var realExtent = TryAxialExtent(face, basePt, axis);
            return new FaceDraft(FaceKind.Conical, basePt, axis, area, radius, internalProbe: null,
                threaded: false, realExtent);
        }

        return null; // esferas/toros/NURBS y demás: ningún motor las consume todavía
    }

    /// <summary>B3.1: extensión REAL de una cara a lo largo de su eje — proyección de los
    /// vértices de sus aristas sobre el eje (span máx−mín). Una cara de pliegue PARCIAL tiene
    /// vértices en sus 4 esquinas y el span es la LÍNEA de pliegue; un cilindro completo puede
    /// no tener vértices legibles (aristas circulares cerradas) ⇒ null, y el llamador cae a la
    /// fórmula de área — que para el cilindro completo es exacta. Blindado: cualquier fallo ⇒
    /// null (comportamiento previo).</summary>
    private static double? TryAxialExtent(Face face, Vec3 origin, Vec3 axis)
    {
        try
        {
            double min = double.MaxValue, max = double.MinValue;
            foreach (Edge edge in face.Edges)
            {
                foreach (var vertex in new[] { edge.StartVertex, edge.StopVertex })
                {
                    Point? p = null;
                    try { p = vertex?.Point; } catch { }
                    if (p == null) continue;
                    var t = (p.X - origin.X) * axis.X + (p.Y - origin.Y) * axis.Y + (p.Z - origin.Z) * axis.Z;
                    if (t < min) min = t;
                    if (t > max) max = t;
                }
            }
            return max > min ? max - min : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>¿La normal de la cara en <paramref name="surfacePoint"/> apunta hacia el eje?
    /// (material fuera → agujero). Null si el evaluador no da una normal fiable.</summary>
    private static bool? ProbeInternal(Face face, Vec3 surfacePoint, Vec3 radialOutward)
    {
        try
        {
            double[] pts = { surfacePoint.X, surfacePoint.Y, surfacePoint.Z };
            double[] normals = new double[3];
            face.Evaluator.GetNormalAtPoint(ref pts, ref normals);
            var normal = new Vec3(normals[0], normals[1], normals[2]);
            if (normal.Length < 1e-9) return null;
            // Normal opuesta al radial saliente ⇒ apunta al eje ⇒ material fuera ⇒ agujero.
            return Vec3.Dot(normal, radialOutward) < 0;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>¿La cara nace de una feature de ROSCA? (`ThreadFeature`, o `HoleFeature` con
    /// `Tapped=true`). La rosca no es geométrica en la cara — vive en el árbol de features
    /// (`Face.CreatedByFeature`, firma confirmada por reflexión). Fallo → false (sin etiqueta).</summary>
    private static bool ProbeThread(Face face)
    {
        try
        {
            var feature = face.CreatedByFeature;
            if (feature is ThreadFeature) return true;
            return feature is global::Inventor.HoleFeature hole && hole.Tapped;
        }
        catch
        {
            return false;
        }
    }

    private static double SafeArea(Face face)
    {
        try { return face.Evaluator.Area; }
        catch { return 0; }
    }

    private static Vec3 ToVec(Point p) => new(p.X, p.Y, p.Z);
    private static Vec3 ToVec(UnitVector v) => new(v.X, v.Y, v.Z);

    private static Vec3 AnyPerpendicular(Vec3 axis)
    {
        var a = axis.Normalized();
        var helper = Math.Abs(a.X) < 0.9 ? new Vec3(1, 0, 0) : new Vec3(0, 1, 0);
        var perp = Vec3.Cross(a, helper).Normalized();
        return perp == Vec3.Zero ? new Vec3(0, 0, 1) : perp;
    }

    private static string SafeName(ComponentOccurrence occurrence)
    {
        try { return occurrence.Name; } catch { return "(ocurrencia)"; }
    }

    /// <summary>Datos crudos de una cara antes de resolver interno/pasante (que necesitan el bbox
    /// completo del cuerpo). Se materializa a <see cref="Face3D"/> al final de la pasada.</summary>
    private sealed class FaceDraft
    {
        private readonly FaceKind _kind;
        private readonly Vec3 _origin;
        private readonly Vec3 _direction;
        private readonly double _areaCm2;
        private readonly double _radiusCm;
        private readonly bool? _internalProbe;
        private readonly bool _threaded;
        // B3.1: extensión axial MEDIDA (vértices sobre el eje); null = usar la fórmula de área.
        private readonly double? _axialExtentCm;

        public FaceDraft(FaceKind kind, Vec3 origin, Vec3 direction, double areaCm2, double radiusCm,
            bool? internalProbe, bool threaded, double? axialExtentCm = null)
        {
            _kind = kind;
            _origin = origin;
            _direction = direction;
            _areaCm2 = areaCm2;
            _radiusCm = radiusCm;
            _internalProbe = internalProbe;
            _threaded = threaded;
            _axialExtentCm = axialExtentCm;
        }

        public Face3D Materialize(BoundingAccumulator bbox, double minBodyDim)
        {
            // B3.1: la CÓNICA materializa con eje+radio+extensión (para el BendViewSelector) y
            // JAMÁS como interna/pasante — ningún motor de agujeros la mira. Solo existe con
            // `EnableBendFaceReading` (con OFF el lector no produce drafts cónicos).
            if (_kind == FaceKind.Conical)
                return new Face3D(FaceKind.Conical, _origin, _direction, _areaCm2,
                    RadiusCm: _radiusCm, ExtentCm: _axialExtentCm ?? 0);

            if (_kind != FaceKind.Cylindrical)
                return new Face3D(_kind, _origin, _direction, _areaCm2);

            // Extensión axial de la cara: MEDIDA si el flag la trajo (B3.1 — la fórmula de área
            // infravalora las caras PARCIALES por θ/2π); si no, área de un cilindro = 2π·r·h ⇒
            // h = área / (2π·r) — exacta para el cilindro completo, la de siempre.
            var extent = _axialExtentCm
                ?? (_radiusCm > 1e-9 ? _areaCm2 / (2 * Math.PI * _radiusCm) : 0);

            // Interno: normal (fiable) o, en su defecto, respaldo por tamaño (bore pequeño).
            var isInternal = _internalProbe
                ?? (minBodyDim > 1e-9 && 2 * _radiusCm < InternalSizeFraction * minBodyDim);

            // Pasante: la extensión alcanza casi todo el grosor del cuerpo a lo largo del eje.
            var span = bbox.SpanAlong(_direction);
            var isThrough = isInternal && span > 1e-9 && extent >= ThroughSpanFraction * span;

            return new Face3D(FaceKind.Cylindrical, _origin, _direction, _areaCm2,
                RadiusCm: _radiusCm, ExtentCm: extent, IsInternal: isInternal, IsThrough: isThrough,
                Tags: _threaded ? new[] { HoleRecognitionEngine.ThreadTag } : null);
        }
    }

    /// <summary>Caja envolvente aproximada del cuerpo, acumulada con los puntos que ya se leen
    /// (raíces de planos, bases y puntos de superficie de cilindros) — sin llamadas COM extra.</summary>
    private sealed class BoundingAccumulator
    {
        private bool _any;
        private double _minX, _minY, _minZ, _maxX, _maxY, _maxZ;

        public void Add(Vec3 p)
        {
            if (!_any)
            {
                _minX = _maxX = p.X; _minY = _maxY = p.Y; _minZ = _maxZ = p.Z;
                _any = true;
                return;
            }
            _minX = Math.Min(_minX, p.X); _maxX = Math.Max(_maxX, p.X);
            _minY = Math.Min(_minY, p.Y); _maxY = Math.Max(_maxY, p.Y);
            _minZ = Math.Min(_minZ, p.Z); _maxZ = Math.Max(_maxZ, p.Z);
        }

        public double MinDimension =>
            !_any ? 0 : Math.Min(_maxX - _minX, Math.Min(_maxY - _minY, _maxZ - _minZ));

        /// <summary>Amplitud de la caja proyectada sobre una dirección (grosor del cuerpo en ese eje).</summary>
        public double SpanAlong(Vec3 direction)
        {
            if (!_any) return 0;
            var d = direction.Normalized();
            if (d == Vec3.Zero) return 0;
            double min = double.MaxValue, max = double.MinValue;
            foreach (var corner in Corners())
            {
                var t = Vec3.Dot(corner, d);
                if (t < min) min = t;
                if (t > max) max = t;
            }
            return max - min;
        }

        private IEnumerable<Vec3> Corners()
        {
            yield return new Vec3(_minX, _minY, _minZ);
            yield return new Vec3(_maxX, _minY, _minZ);
            yield return new Vec3(_minX, _maxY, _minZ);
            yield return new Vec3(_minX, _minY, _maxZ);
            yield return new Vec3(_maxX, _maxY, _minZ);
            yield return new Vec3(_maxX, _minY, _maxZ);
            yield return new Vec3(_minX, _maxY, _maxZ);
            yield return new Vec3(_maxX, _maxY, _maxZ);
        }
    }
}

