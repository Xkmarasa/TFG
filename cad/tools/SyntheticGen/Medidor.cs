using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Inventor;

namespace SyntheticGen;

/// <summary>
/// Mide, con las cajas y líneas REALES que dibuja Inventor, las restricciones duras de legibilidad de cada cota:
///  · texto dentro del borde útil de la hoja;
///  · texto sin tocar geometría de vistas, notas, símbolos ni cajetín;
///  · texto sin solapar el texto de otra cota;
///  · REGLA DEL AUTOR (2026-10-01): «cualquier número se coloca en un sitio sin líneas ni otros elementos» — el texto de
///    una cota no puede quedar sobre la línea de cota, las auxiliares o la directriz de OTRA cota ni sobre una línea de
///    centros, y las líneas de una cota no pueden pasar sobre el texto de otra.
/// El analizador reutilizado de 3DDescomposer no comprueba la última (solo texto-texto, texto-geometría y línea-línea).
/// La usan la guardia del optimizador, la reparación y el QA, de modo que lo que se optimiza es lo que se mide.
/// </summary>
public sealed class Medidor
{
    readonly List<GeneralDimension> _dims;
    readonly IReadOnlyList<ViewObstacles> _obs;
    readonly LayoutBox _util;
    readonly Dictionary<GeneralDimension, LayoutBox?> _caja = new();
    readonly Dictionary<GeneralDimension, LayoutSegment[]> _lineas = new();
    public readonly List<LayoutSegment> LineasFijas = new();
    const double Holgura = 0.03;   // 0,3 mm: evita contar como «encima» un simple contacto de borde

    readonly IReadOnlyList<LayoutBox> _anotaciones;

    /// <param name="anotaciones">Cajas de texto de notas y símbolos (rugosidad): ninguna línea de cota debe pasar sobre ellas.</param>
    public Medidor(Sheet sheet, List<GeneralDimension> dims, IReadOnlyList<ViewObstacles> obs, LayoutBox util, IReadOnlyList<LayoutBox>? anotaciones = null)
    {
        _dims = dims; _obs = obs; _util = util; _anotaciones = anotaciones ?? Array.Empty<LayoutBox>();
        foreach (var d in dims) Refrescar(d);
        // Líneas de centros y marcas de centro: también son líneas sobre las que no debe caer un número.
        // Líneas sobre las que no puede caer un número aunque no sean de cotas (R-G3):
        //  · líneas de centros rectas y CIRCULARES (circunferencia de taladros de una brida), esta discretizada;
        //  · directrices de las notas y de los símbolos de rugosidad (polilínea por sus nodos).
        foreach (Centerline c in sheet.Centerlines)
        {
            try
            {
                dynamic g = c.Geometry;
                double r = g.Radius, cx = g.Center.X, cy = g.Center.Y;
                for (var i = 0; i < 48; i++)
                {
                    double a0 = 2 * Math.PI * i / 48, a1 = 2 * Math.PI * (i + 1) / 48;
                    LineasFijas.Add(new LayoutSegment(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0), cx + r * Math.Cos(a1), cy + r * Math.Sin(a1)));
                }
                continue;
            }
            catch { }
            try { dynamic g = c; LineasFijas.Add(new LayoutSegment((double)g.StartPoint.X, (double)g.StartPoint.Y, (double)g.EndPoint.X, (double)g.EndPoint.Y)); } catch { }
        }
        void Directriz(dynamic leader)
        {
            try
            {
                var pts = new List<(double X, double Y)>();
                foreach (dynamic nd in leader.AllNodes) pts.Add(((double)nd.Position.X, (double)nd.Position.Y));
                for (var i = 0; i + 1 < pts.Count; i++) LineasFijas.Add(new LayoutSegment(pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y));
            }
            catch { }
        }
        // Líneas de corte (bocetos de las vistas): tampoco puede caer un número sobre ellas.
        foreach (DrawingView v in sheet.DrawingViews)
            try
            {
                foreach (DrawingSketch sk in v.Sketches)
                    foreach (SketchLine ln in sk.SketchLines)
                    {
                        var a = sk.SketchToSheetSpace(ln.StartSketchPoint.Geometry); var b = sk.SketchToSheetSpace(ln.EndSketchPoint.Geometry);
                        LineasFijas.Add(new LayoutSegment(a.X, a.Y, b.X, b.Y));
                    }
            }
            catch { }
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) Directriz(n.Leader);
        foreach (SurfaceTextureSymbol t in sheet.SurfaceTextureSymbols) { try { Directriz(t.Leader); } catch { } }
    }

    /// <summary>Caja del texto ORIENTADA. Inventor solo da la caja alineada con los ejes (RangeBox); para un texto en
    /// diagonal (Ø y radios, que se alinean con su directriz) esa caja es mucho mayor que el texto y «toca» líneas que
    /// el texto no toca. Se reconstruyen ancho, alto y ángulo a partir de la dirección de la directriz.</summary>
    readonly record struct CajaOrientada(double Cx, double Cy, double W, double H, double Ang);
    readonly Dictionary<GeneralDimension, CajaOrientada> _orientada = new();

    public void Refrescar(GeneralDimension d)
    {
        try { _caja[d] = InventorSheet.Box(d.Text.RangeBox); } catch { _caja[d] = null; }
        try { _lineas[d] = DrawingLayoutHelpers.TryGetDimensionShape(d)?.SegmentsAt(0, 0) ?? Array.Empty<LayoutSegment>(); } catch { _lineas[d] = Array.Empty<LayoutSegment>(); }
        if (_caja[d] is not LayoutBox b) { _orientada.Remove(d); return; }
        double ang = 0, w = b.Width, h = b.Height;
        if (d is DiameterGeneralDimension or RadiusGeneralDimension && _lineas[d].Length > 0)
        {
            // Altura real del texto: una línea (≈0,4 cm) o con tolerancia apilada (≈0,85 cm).
            var h0 = 0.4;
            try { if (d.Tolerance.ToleranceType != ToleranceTypeEnum.kDefaultTolerance) h0 = 0.85; } catch { }
            if (Math.Min(b.Width, b.Height) > h0 + 0.1)
            {
                // La caja alineada con los ejes de un rectángulo w×h0 girado θ mide W = w·c + h0·s, H = w·s + h0·c.
                // Se busca θ ∈ (0°, 90°) que lo cumple (primer cambio de signo de f).
                double F(double t) { double c = Math.Cos(t), sn = Math.Sin(t); return b.Width * sn - b.Height * c - h0 * (sn * sn - c * c); }
                double? theta = null;
                for (var g = 1; g <= 89; g++)
                    if (F((g - 1) * Math.PI / 180) * F(g * Math.PI / 180) <= 0) { theta = (g - 0.5) * Math.PI / 180; break; }
                if (theta is double t0 && Math.Cos(t0) > 0.02)
                {
                    var ww = (b.Width - h0 * Math.Sin(t0)) / Math.Cos(t0);
                    if (ww > h0)
                    {
                        // Sentido de la inclinación: el de la directriz (el segmento cuya recta pasa más cerca del centro del texto).
                        double cx = (b.MinX + b.MaxX) / 2, cy = (b.MinY + b.MaxY) / 2;
                        double Dist(LayoutSegment g2) { double dx = g2.Bx - g2.Ax, dy = g2.By - g2.Ay, n = Math.Sqrt(dx * dx + dy * dy); return n < 1e-6 ? 1e9 : Math.Abs((cx - g2.Ax) * dy - (cy - g2.Ay) * dx) / n; }
                        var dir = _lineas[d].Where(g2 => Math.Abs(g2.Bx - g2.Ax) > 0.05 && Math.Abs(g2.By - g2.Ay) > 0.05).OrderBy(Dist).Cast<LayoutSegment?>().FirstOrDefault();
                        var sube = dir is LayoutSegment q ? (q.Bx - q.Ax) * (q.By - q.Ay) > 0 : true;
                        ang = sube ? t0 : -t0; w = ww; h = h0;
                    }
                }
            }
        }
        _orientada[d] = new CajaOrientada((b.MinX + b.MaxX) / 2, (b.MinY + b.MaxY) / 2, w, h, ang);
    }

    /// <summary>¿Algún segmento toca la caja orientada del texto de la cota?</summary>
    bool TocaTexto(GeneralDimension d, IEnumerable<LayoutSegment> segs)
    {
        if (!_orientada.TryGetValue(d, out var o)) return false;
        var local = new LayoutBox(-o.W / 2 + Holgura, o.W / 2 - Holgura, -o.H / 2 + Holgura, o.H / 2 - Holgura);
        if (local.Width <= 0 || local.Height <= 0) return false;
        double c = Math.Cos(-o.Ang), s = Math.Sin(-o.Ang);
        foreach (var g in segs)
        {
            double ax = g.Ax - o.Cx, ay = g.Ay - o.Cy, bx = g.Bx - o.Cx, by = g.By - o.Cy;
            var r = new LayoutSegment(ax * c - ay * s, ax * s + ay * c, bx * c - by * s, bx * s + by * c);
            if (SheetGeometry.SegmentIntersectsBox(r, local)) return true;
        }
        return false;
    }

    /// <summary>¿El texto de la cota pisa de verdad la geometría de una vista u otro obstáculo? (caja orientada)</summary>
    public bool InvadeObstaculo(GeneralDimension d)
    {
        if (_caja.GetValueOrDefault(d) is not LayoutBox b) return false;
        foreach (var o in _obs)
        {
            if (!b.IntersectsInflated(o.Bounds, 0)) continue;
            if (o.Segments.Count == 0) { if (o.Invades(b, 0)) return true; }
            else if (TocaTexto(d, o.Segments)) return true;
        }
        return false;
    }

    public LayoutBox? Caja(GeneralDimension d) => _caja.GetValueOrDefault(d);

    static bool Toca(LayoutSegment[] segs, in LayoutBox caja)
    {
        var c = caja.Inflate(-Holgura);
        if (c.Width <= 0 || c.Height <= 0) return false;
        foreach (var s in segs) if (SheetGeometry.SegmentIntersectsBox(s, c)) return true;
        return false;
    }

    /// <summary>Violaciones de la cota con su caja real (o con una caja hipotética, para predecir un candidato).</summary>
    public int Violaciones(GeneralDimension d, LayoutBox? hipotetica = null, bool conLineasPropias = true)
    {
        if ((hipotetica ?? _caja.GetValueOrDefault(d)) is not LayoutBox b) return 0;
        var real = hipotetica == null;   // posición real → caja orientada; candidata prevista → caja trasladada
        var v = b.ContainedIn(_util) ? 0 : 3;
        v += real ? (InvadeObstaculo(d) ? 2 : 0) : 2 * _obs.Count(o => o.Invades(b, 0));
        if (LineasFijas.Count > 0 && (real ? TocaTexto(d, LineasFijas) : Toca(LineasFijas.ToArray(), b))) v += 2;
        if (conLineasPropias)
            foreach (var a in _anotaciones) if (Toca(_lineas[d], a)) v += 2;                 // mis líneas sobre el texto de una nota o símbolo
        foreach (var otra in _dims)
        {
            if (ReferenceEquals(otra, d)) continue;
            if (_caja.GetValueOrDefault(otra) is LayoutBox bo)
            {
                if (b.IntersectsInflated(bo, 0)) v += 2;                                    // texto sobre texto
                if (conLineasPropias && Toca(_lineas[d], bo)) v += 2;                       // mis líneas sobre su texto
            }
            if (real ? TocaTexto(d, _lineas[otra]) : Toca(_lineas[otra], b)) v += 2;        // mi texto sobre sus líneas
        }
        return v;
    }

    /// <summary>Parejas (cota cuyo texto queda encima, cota o «línea de centros» dueña de la línea).</summary>
    public List<(GeneralDimension Texto, GeneralDimension? Linea)> TextosSobreLineas()
    {
        var l = new List<(GeneralDimension, GeneralDimension?)>();
        foreach (var d in _dims)
        {
            if (_caja.GetValueOrDefault(d) is not LayoutBox b) continue;
            if (LineasFijas.Count > 0 && TocaTexto(d, LineasFijas)) l.Add((d, null));
            foreach (var otra in _dims)
                if (!ReferenceEquals(otra, d) && TocaTexto(d, _lineas[otra])) l.Add((d, otra));
        }
        return l;
    }

    /// <summary>¿Está libre esta caja? No toca geometría de vistas ni obstáculos, ni textos de cota, ni líneas de cota,
    /// ni líneas de centros, y cabe en la hoja. La usan las anotaciones que no son cotas (símbolos) para elegir sitio.</summary>
    public bool Libre(LayoutBox caja) =>
        caja.ContainedIn(_util)
        && !_obs.Any(o => o.Invades(caja, 0))
        && !(LineasFijas.Count > 0 && Toca(LineasFijas.ToArray(), caja))
        && !_dims.Any(d => (_caja.GetValueOrDefault(d) is LayoutBox b && caja.IntersectsInflated(b, 0)) || Toca(_lineas[d], caja));

    /// <summary>Cotas cuyas líneas (línea de cota, auxiliares o directriz) pasan sobre el texto de una nota o símbolo.</summary>
    public List<GeneralDimension> LineasSobreAnotaciones() =>
        _dims.Where(d => _anotaciones.Any(a => Toca(_lineas[d], a))).ToList();

    /// <summary>
    /// Reparación: para cada cota con violaciones se prueban posiciones candidatas del texto (deslizar a lo largo de su
    /// fila si pertenece a una serie; anillo de posiciones alrededor si es un Ø o un radio; ambos ejes en el resto). Se
    /// descartan primero las que la predicción ya da por malas y las demás se aplican y se MIDEN de verdad; se conserva
    /// la mejor. Orden de resolución de la especificación §46: mover el texto antes que cualquier otra medida.
    /// </summary>
    public int Reparar(Application app, Sheet sheet, ISet<GeneralDimension> enSerie, Action<string> log, Func<GeneralDimension, string> nombre)
    {
        var reparadas = 0;
        foreach (var d in _dims.Where(x => Violaciones(x) > 0).ToList())
        {
            var v0 = Violaciones(d);
            if (v0 == 0 || _caja.GetValueOrDefault(d) is not LayoutBox b0) continue;   // otra reparación ya la resolvió
            Point2d o0;
            try { o0 = d.Text.Origin; } catch { continue; }
            var cands = new List<(double Dx, double Dy)>();
            var radial = d is DiameterGeneralDimension or RadiusGeneralDimension;
            var horizontal = b0.Width >= b0.Height;
            if (radial)
            {
                // Anillos alrededor del CENTRO del círculo o arco acotado (no del texto actual): así se exploran todas las
                // direcciones y distancias desde el elemento, incluidas las de fuera de la pieza.
                (double X, double Y)? centro = null;
                try { dynamic g = ((dynamic)d).Intent.Geometry; centro = ((double)g.CenterPoint.X, (double)g.CenterPoint.Y); } catch { }
                if (centro is var (ccx, ccy))
                    foreach (var r in new[] { 1.5, 2.2, 3.0, 3.8, 4.6, 5.5, 6.5, 8.0 })
                        for (var a = 0; a < 360; a += 30) cands.Add((ccx + r * Math.Cos(a * Math.PI / 180) - o0.X, ccy + r * Math.Sin(a * Math.PI / 180) - o0.Y));
                else
                    foreach (var r in new[] { 0.8, 1.6, 2.4, 3.2, 4.0, 5.0, 6.5, 8.0 })
                        for (var a = 0; a < 360; a += 30) cands.Add((r * Math.Cos(a * Math.PI / 180), r * Math.Sin(a * Math.PI / 180)));
            }
            else
            {
                for (var i = 1; i <= 12; i++)
                    foreach (var sg in new[] { 1, -1 })
                        cands.Add(horizontal ? (sg * 0.4 * i, 0) : (0, sg * 0.4 * i));          // a lo largo de la línea de cota
                if (!enSerie.Contains(d))
                    for (var i = 1; i <= 6; i++)
                        foreach (var sg in new[] { 1, -1 })
                            cands.Add(horizontal ? (0, sg * 0.4 * i) : (sg * 0.4 * i, 0));      // cambiar de fila (solo fuera de series)
            }
            var mejor = (V: v0, Dx: 0.0, Dy: 0.0);
            var aplicado = (Dx: 0.0, Dy: 0.0);   // última posición puesta en Inventor
            var pruebas = 0;
            void Probar(IEnumerable<(double Dx, double Dy)> lista, int maximo)
            {
                var medidas = 0;
                foreach (var (dx, dy) in lista.OrderBy(c => c.Dx * c.Dx + c.Dy * c.Dy))
                {
                    // Predicción barata con la caja trasladada (sin mis líneas, que aún no se conocen). En Ø y radios no vale:
                    // Inventor reorienta el texto al moverlo y la caja real cambia, así que se mide cada candidata.
                    if (!radial && Violaciones(d, b0.Translate(dx, dy), conLineasPropias: false) > 0) continue;
                    if (++medidas > maximo) break;
                    pruebas++;
                    try
                    {
                        d.Text.Origin = app.TransientGeometry.CreatePoint2d(o0.X + dx, o0.Y + dy);
                        aplicado = (dx, dy);
                        sheet.Update();
                        if (radial) sheet.Update();   // el texto de un Ø/radio se reorienta en la segunda actualización
                        Refrescar(d);
                        var v = Violaciones(d);
                        if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1")
                            log($"      [debug] {nombre(d)} ({dx:0.0},{dy:0.0}) → {v} · caja {(_caja[d] is LayoutBox q ? $"({q.MinX:0.0},{q.MinY:0.0})–({q.MaxX:0.0},{q.MaxY:0.0})" : "?")} · {_orientada[d]}");
                        if (v < mejor.V) mejor = (v, dx, dy);
                        if (v == 0) break;
                    }
                    catch (Exception ex) { if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1") log($"      [debug] {nombre(d)}: {ex.Message}"); }
                }
            }
            Probar(cands, radial ? 60 : 14);
            // Segunda fase (E-049), solo si la primera no ha dejado la cota limpia: búsqueda más amplia para las cotas lineales
            // (hasta 9,6 cm a lo largo de su línea y, fuera de las series, hasta 4,8 cm de lado y en diagonal). Con filas más
            // juntas (un perfil de estilo, V3) el optimizador puede dejar una cota entre líneas a las que la primera fase no
            // llega. Los planos que ya se reparaban en la primera fase no cambian.
            if (mejor.V > 0 && !radial)
            {
                var primera = cands.ToHashSet();
                var amplia = new List<(double Dx, double Dy)>();
                for (var i = 1; i <= 24; i++)
                    foreach (var sg in new[] { 1, -1 })
                        amplia.Add(horizontal ? (sg * 0.4 * i, 0) : (0, sg * 0.4 * i));
                if (!enSerie.Contains(d))
                    for (var i = 0; i <= 12; i++)
                        for (var j = 1; j <= 12; j++)
                            foreach (var si in i == 0 ? new[] { 1 } : new[] { 1, -1 })   // sin −0,0 (no se distinguiría de 0)
                                foreach (var sj in new[] { 1, -1 })
                                {
                                    var a = si * 0.4 * i; var c = sj * 0.4 * j;   // a: a lo largo; c: de lado
                                    amplia.Add(horizontal ? (a, c) : (c, a));
                                }
                Probar(amplia.Where(x => !primera.Contains(x)).Distinct(), 24);
            }
            // Solo se vuelve a mover si la mejor no es la que ya está puesta: con el texto horizontal en línea, poner dos
            // veces la misma posición no da siempre el mismo resultado (Inventor elige el lado de la directriz según el
            // estado anterior), así que una posición medida como limpia se deja tal cual.
            if (aplicado != (mejor.Dx, mejor.Dy))
                try
                {
                    d.Text.Origin = app.TransientGeometry.CreatePoint2d(o0.X + mejor.Dx, o0.Y + mejor.Dy);
                    sheet.Update(); sheet.Update();
                }
                catch { }
            Refrescar(d);
            mejor.V = Violaciones(d);   // valor REAL final (lo que verá el QA)
            if (mejor.V < v0) { reparadas++; log($"    reparación: {nombre(d)} {v0} → {mejor.V} (texto movido {Math.Sqrt(mejor.Dx * mejor.Dx + mejor.Dy * mejor.Dy) * 10:0} mm)"); }
            else log($"    reparación: {nombre(d)} sin posición mejor ({v0}; {pruebas} candidatas medidas)");
        }
        return reparadas;
    }
}
