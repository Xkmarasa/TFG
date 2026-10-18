using Inventor;
using Planos.Geometria;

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
    readonly IReadOnlyList<Obstaculo> _obs;
    readonly Caja _util;
    readonly Dictionary<GeneralDimension, Caja?> _caja = new();
    readonly Dictionary<GeneralDimension, Segmento[]> _lineas = new();
    /// <summary>Las líneas como las dibuja Inventor, con sus prolongaciones (E-094): solo contra las anotaciones.</summary>
    readonly Dictionary<GeneralDimension, Segmento[]> _lineasLargas = new();
    public readonly List<Segmento> LineasFijas = new();
    const double Holgura = 0.03;   // 0,3 mm: evita contar como «encima» un simple contacto de borde

    readonly IReadOnlyList<Caja> _anotaciones;
    readonly HashSet<Caja> _movibles;

    /// <param name="anotaciones">Cajas de texto de notas y símbolos (rugosidad): ninguna línea de cota debe pasar sobre ellas.</param>
    /// <param name="movibles">Las de <paramref name="anotaciones"/> que la colocación puede apartar después (los textos de los
    /// símbolos de rugosidad, <c>Pipeline.RecolocarSimbolos</c>): al reparar, la prolongación de una línea sobre ellas no
    /// cuenta (E-094).</param>
    public Medidor(Sheet sheet, List<GeneralDimension> dims, IReadOnlyList<Obstaculo> obs, Caja util, IReadOnlyList<Caja>? anotaciones = null,
        IEnumerable<Caja>? movibles = null)
    {
        _dims = dims; _obs = obs; _util = util; _anotaciones = anotaciones ?? Array.Empty<Caja>(); _movibles = new(movibles ?? Array.Empty<Caja>());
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
                    LineasFijas.Add(new Segmento(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0), cx + r * Math.Cos(a1), cy + r * Math.Sin(a1)));
                }
                continue;
            }
            catch { }
            try { dynamic g = c; LineasFijas.Add(new Segmento((double)g.StartPoint.X, (double)g.StartPoint.Y, (double)g.EndPoint.X, (double)g.EndPoint.Y)); } catch { }
        }
        void Directriz(dynamic leader)
        {
            try
            {
                var pts = new List<(double X, double Y)>();
                foreach (dynamic nd in leader.AllNodes) pts.Add(((double)nd.Position.X, (double)nd.Position.Y));
                for (var i = 0; i + 1 < pts.Count; i++) LineasFijas.Add(new Segmento(pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y));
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
                        LineasFijas.Add(new Segmento(a.X, a.Y, b.X, b.Y));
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
        _caja[d] = LectorHoja.Texto(d);
        (_lineas[d], _lineasLargas[d]) = LectorHoja.LineasDe(d);
        if (_caja[d] is not Caja b) { _orientada.Remove(d); return; }
        double ang = 0, w = b.Ancho, h = b.Alto;
        if (d is DiameterGeneralDimension or RadiusGeneralDimension && _lineas[d].Length > 0)
        {
            // Altura real del texto: una línea (≈0,4 cm) o con tolerancia apilada (≈0,85 cm).
            var h0 = 0.4;
            try { if (d.Tolerance.ToleranceType != ToleranceTypeEnum.kDefaultTolerance) h0 = 0.85; } catch { }
            if (Math.Min(b.Ancho, b.Alto) > h0 + 0.1)
            {
                // La caja alineada con los ejes de un rectángulo w×h0 girado θ mide W = w·c + h0·s, H = w·s + h0·c.
                // Se busca θ ∈ (0°, 90°) que lo cumple (primer cambio de signo de f).
                double F(double t) { double c = Math.Cos(t), sn = Math.Sin(t); return b.Ancho * sn - b.Alto * c - h0 * (sn * sn - c * c); }
                double? theta = null;
                for (var g = 1; g <= 89; g++)
                    if (F((g - 1) * Math.PI / 180) * F(g * Math.PI / 180) <= 0) { theta = (g - 0.5) * Math.PI / 180; break; }
                if (theta is double t0 && Math.Cos(t0) > 0.02)
                {
                    var ww = (b.Ancho - h0 * Math.Sin(t0)) / Math.Cos(t0);
                    if (ww > h0)
                    {
                        // Sentido de la inclinación: el de la directriz (el segmento cuya recta pasa más cerca del centro del texto).
                        double cx = (b.X0 + b.X1) / 2, cy = (b.Y0 + b.Y1) / 2;
                        double Dist(Segmento g2) { double dx = g2.X2 - g2.X1, dy = g2.Y2 - g2.Y1, n = Math.Sqrt(dx * dx + dy * dy); return n < 1e-6 ? 1e9 : Math.Abs((cx - g2.X1) * dy - (cy - g2.Y1) * dx) / n; }
                        var dir = _lineas[d].Where(g2 => Math.Abs(g2.X2 - g2.X1) > 0.05 && Math.Abs(g2.Y2 - g2.Y1) > 0.05).OrderBy(Dist).Cast<Segmento?>().FirstOrDefault();
                        var sube = dir is Segmento q ? (q.X2 - q.X1) * (q.Y2 - q.Y1) > 0 : true;
                        ang = sube ? t0 : -t0; w = ww; h = h0;
                    }
                }
            }
        }
        _orientada[d] = new CajaOrientada((b.X0 + b.X1) / 2, (b.Y0 + b.Y1) / 2, w, h, ang);
    }

    /// <summary>¿Algún segmento toca la caja orientada del texto de la cota?</summary>
    bool TocaTexto(GeneralDimension d, IEnumerable<Segmento> segs)
    {
        if (!_orientada.TryGetValue(d, out var o)) return false;
        var local = new Caja(-o.W / 2 + Holgura, o.W / 2 - Holgura, -o.H / 2 + Holgura, o.H / 2 - Holgura);
        if (local.Ancho <= 0 || local.Alto <= 0) return false;
        double c = Math.Cos(-o.Ang), s = Math.Sin(-o.Ang);
        foreach (var g in segs)
        {
            double ax = g.X1 - o.Cx, ay = g.Y1 - o.Cy, bx = g.X2 - o.Cx, by = g.Y2 - o.Cy;
            var r = new Segmento(ax * c - ay * s, ax * s + ay * c, bx * c - by * s, bx * s + by * c);
            if (Geometria.Toca(r, local)) return true;
        }
        return false;
    }

    /// <summary>¿El texto de la cota pisa de verdad la geometría de una vista u otro obstáculo? (caja orientada)</summary>
    public bool InvadeObstaculo(GeneralDimension d)
    {
        if (_caja.GetValueOrDefault(d) is not Caja b) return false;
        foreach (var o in _obs)
        {
            if (!b.Toca(o.Limites, 0)) continue;
            if (o.Tramos.Count == 0) { if (o.Pisa(b, 0)) return true; }
            else if (TocaTexto(d, o.Tramos)) return true;
        }
        return false;
    }

    public Caja? Caja(GeneralDimension d) => _caja.GetValueOrDefault(d);

    static bool Toca(Segmento[] segs, in Caja caja)
    {
        var c = caja.Ampliar(-Holgura);
        if (c.Ancho <= 0 || c.Alto <= 0) return false;
        foreach (var s in segs) if (Geometria.Toca(s, c)) return true;
        return false;
    }

    /// <summary>Violaciones de la cota con su caja real (o con una caja hipotética, para predecir un candidato).</summary>
    public int Violaciones(GeneralDimension d, Caja? hipotetica = null, bool conLineasPropias = true)
    {
        if ((hipotetica ?? _caja.GetValueOrDefault(d)) is not Caja b) return 0;
        var real = hipotetica == null;   // posición real → caja orientada; candidata prevista → caja trasladada
        var v = b.Dentro(_util) ? 0 : 3;
        v += real ? (InvadeObstaculo(d) ? 2 : 0) : 2 * _obs.Count(o => o.Pisa(b, 0));
        if (LineasFijas.Count > 0 && (real ? TocaTexto(d, LineasFijas) : Toca(LineasFijas.ToArray(), b))) v += 2;
        if (conLineasPropias)
            // Mis líneas sobre el texto de una nota o símbolo. La prolongación (E-094) sobre el texto de un símbolo que se puede
            // apartar no cuenta al reparar: el símbolo se aparta después por su arista (RecolocarSimbolos). Si contara, el Ø h6 de
            // un eje, que nace dentro de la pieza, empataba ahí (sobre la silueta) con su sitio de fuera (la línea hasta el texto
            // pasa por «Ra 0,8») y se quedaba dentro.
            foreach (var a in _anotaciones) if (Toca(_lineas[d], a) || !_movibles.Contains(a) && Toca(_lineasLargas[d], a)) v += 2;
        foreach (var otra in _dims)
        {
            if (ReferenceEquals(otra, d)) continue;
            if (_caja.GetValueOrDefault(otra) is Caja bo)
            {
                if (b.Toca(bo, 0)) v += 2;                                    // texto sobre texto
                if (conLineasPropias && Toca(_lineas[d], bo)) v += 2;                       // mis líneas sobre su texto
            }
            if (real ? TocaTexto(d, _lineas[otra]) : Toca(_lineas[otra], b)) v += 2;        // mi texto sobre sus líneas
        }
        return v;
    }

    /// <summary>¿Queda el texto de la cota fuera del borde útil de la hoja?</summary>
    public bool FueraDeHoja(GeneralDimension d) => _caja.GetValueOrDefault(d) is Caja b && !b.Dentro(_util);

    /// <summary>Parejas de cotas cuyos textos se solapan.</summary>
    public List<(GeneralDimension A, GeneralDimension B)> Solapes()
    {
        var l = new List<(GeneralDimension, GeneralDimension)>();
        for (var i = 0; i < _dims.Count; i++)
            for (var j = i + 1; j < _dims.Count; j++)
                if (_caja.GetValueOrDefault(_dims[i]) is Caja a && _caja.GetValueOrDefault(_dims[j]) is Caja b && a.Toca(b)) l.Add((_dims[i], _dims[j]));
        return l;
    }

    /// <summary>Parejas (cota cuyo texto queda encima, cota o «línea de centros» dueña de la línea).</summary>
    public List<(GeneralDimension Texto, GeneralDimension? Linea)> TextosSobreLineas()
    {
        var l = new List<(GeneralDimension, GeneralDimension?)>();
        foreach (var d in _dims)
        {
            if (_caja.GetValueOrDefault(d) is not Caja b) continue;
            if (LineasFijas.Count > 0 && TocaTexto(d, LineasFijas)) l.Add((d, null));
            foreach (var otra in _dims)
                if (!ReferenceEquals(otra, d) && TocaTexto(d, _lineas[otra])) l.Add((d, otra));
        }
        return l;
    }

    /// <summary>¿Está libre esta caja? No toca geometría de vistas ni obstáculos, ni textos de cota, ni líneas de cota,
    /// ni líneas de centros, y cabe en la hoja. La usan las anotaciones que no son cotas (símbolos) para elegir sitio.</summary>
    public bool Libre(Caja caja) =>
        caja.Dentro(_util)
        && !_obs.Any(o => o.Pisa(caja, 0))
        && !(LineasFijas.Count > 0 && Toca(LineasFijas.ToArray(), caja))
        && !_dims.Any(d => (_caja.GetValueOrDefault(d) is Caja b && caja.Toca(b, 0)) || Toca(_lineasLargas[d], caja));

    static bool Cruzan(Segmento[] a, Segmento[] b)
    {
        foreach (var sa in a)
            foreach (var sb in b)
                if (Geometria.Cruzan(sa, sb)) return true;
        return false;
    }

    /// <summary>Número de cotas cuyas líneas (línea de cota, auxiliares o directriz) cruzan las de <paramref name="d"/>.</summary>
    public int Cruces(GeneralDimension d) => _dims.Count(o => !ReferenceEquals(o, d) && Cruzan(_lineas[d], _lineas[o]));

    /// <summary>Parejas de cotas cuyas líneas se cruzan.</summary>
    public List<(GeneralDimension A, GeneralDimension B)> ParesQueSeCruzan()
    {
        var l = new List<(GeneralDimension, GeneralDimension)>();
        for (var i = 0; i < _dims.Count; i++)
            for (var j = i + 1; j < _dims.Count; j++)
                if (Cruzan(_lineas[_dims[i]], _lineas[_dims[j]])) l.Add((_dims[i], _dims[j]));
        return l;
    }

    /// <summary>
    /// Resolución de cruces propia (E-068). Para cada pareja de cotas cuyas líneas se cruzan se mueve una de las dos: primero
    /// la que tiene más libertad (un Ø o un radio, cuyo texto puede girar alrededor del elemento) y después una cota suelta,
    /// cuya línea se puede acercar o alejar de la pieza. Las cotas de una serie no se mueven: su fila es un contrato (§12) y
    /// sus cruces se evitan al construirlas (p. ej. la esquina teórica de las placas con radio). Cada candidata se aplica y se
    /// MIDE; se acepta la primera que deja menos cruces sin añadir ninguna violación dura.
    /// </summary>
    public int ResolverCruces(Application app, Sheet sheet, ISet<GeneralDimension> enSerie, Action<string> log, Func<GeneralDimension, string> nombre)
    {
        var resueltos = 0;
        foreach (var (a, b) in ParesQueSeCruzan())
        {
            if (!Cruzan(_lineas[a], _lineas[b])) continue;   // lo resolvió el movimiento de otra pareja
            var movibles = new[] { a, b }.Where(x => !enSerie.Contains(x))
                .OrderBy(x => x is DiameterGeneralDimension or RadiusGeneralDimension ? 0 : 1).ToList();
            var hecho = false;
            foreach (var d in movibles)
                if (Separar(app, sheet, d, log, nombre)) { hecho = true; break; }
            if (hecho) resueltos++;
            else log($"    cruce sin resolver: {nombre(a)} × {nombre(b)}");
        }
        return resueltos;
    }

    bool Separar(Application app, Sheet sheet, GeneralDimension d, Action<string> log, Func<GeneralDimension, string> nombre)
    {
        Point2d o0;
        try { o0 = d.Text.Origin; } catch { return false; }
        if (_caja.GetValueOrDefault(d) is not Caja b0) return false;
        var c0 = Cruces(d); var v0 = Violaciones(d);
        var cands = new List<(double Dx, double Dy)>();
        var radial = d is DiameterGeneralDimension or RadiusGeneralDimension;
        if (radial)
        {
            (double X, double Y)? centro = null;
            try { dynamic g = ((dynamic)d).Intent.Geometry; centro = ((double)g.CenterPoint.X, (double)g.CenterPoint.Y); } catch { }
            if (centro is not var (ccx, ccy)) return false;
            foreach (var r in new[] { 1.5, 2.2, 3.0, 3.8, 4.6, 5.5, 6.5 })
                for (var ang = 0; ang < 360; ang += 15)
                    cands.Add((ccx + r * Math.Cos(ang * Math.PI / 180) - o0.X, ccy + r * Math.Sin(ang * Math.PI / 180) - o0.Y));
        }
        else
        {
            // La línea de cota se desplaza en perpendicular (más cerca o más lejos de la pieza); el texto, a lo largo.
            var horizontal = b0.Ancho >= b0.Alto;
            for (var i = 1; i <= 16; i++)
                foreach (var sg in new[] { 1, -1 })
                    cands.Add(horizontal ? (0, sg * 0.4 * i) : (sg * 0.4 * i, 0));
        }
        var medidas = 0;
        var neutras = new List<(double Dx, double Dy)> { (0, 0) };   // medidas sin más cruces ni violaciones que al empezar
        foreach (var (dx, dy) in cands.OrderBy(c => c.Dx * c.Dx + c.Dy * c.Dy))
        {
            if (!radial && Violaciones(d, b0.Mover(dx, dy), conLineasPropias: false) > v0) continue;
            if (++medidas > (radial ? 60 : 24)) break;
            try
            {
                d.Text.Origin = app.TransientGeometry.CreatePoint2d(o0.X + dx, o0.Y + dy);
                sheet.Update();
                if (radial) sheet.Update();   // el texto de un Ø/radio se reorienta en la segunda actualización
                Refrescar(d);
                if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1")
                    log($"      [debug] cruces {nombre(d)} ({dx:0.0},{dy:0.0}) → {Cruces(d)} con {string.Join(", ", _dims.Where(o => !ReferenceEquals(o, d) && Cruzan(_lineas[d], _lineas[o])).Select(nombre))}; violaciones {Violaciones(d)}");
                if (Cruces(d) < c0 && Violaciones(d) <= v0)
                {
                    log($"    cruces: {nombre(d)} {c0} → {Cruces(d)} (texto movido {Math.Sqrt(dx * dx + dy * dy) * 10:0} mm)");
                    return true;
                }
                if (Cruces(d) <= c0 && Violaciones(d) <= v0) neutras.Add((dx, dy));
            }
            catch { }
        }
        // Ninguna candidata sirve: se deja donde estaba (o en una posición medida igual de buena, si Inventor no la reproduce).
        Fijar(app, sheet, d, o0, neutras, () => Cruces(d) <= c0 && Violaciones(d) <= v0);
        return false;
    }

    /// <summary>
    /// Pone el texto en la primera de <paramref name="posiciones"/> (desplazamientos desde <paramref name="o0"/>) y comprueba
    /// la medida real. Inventor no siempre reproduce una posición ya medida: al volver a poner el mismo origen puede elegir
    /// otro lado para las flechas o la directriz según el estado anterior (E-068). Si la medida sale peor de lo aceptable,
    /// se prueban en orden las demás posiciones, todas medidas antes igual de buenas, hasta que una lo reproduce.
    /// </summary>
    bool Fijar(Application app, Sheet sheet, GeneralDimension d, Point2d o0, IReadOnlyList<(double Dx, double Dy)> posiciones, Func<bool> aceptable)
    {
        foreach (var (dx, dy) in posiciones.Take(8))
        {
            try
            {
                d.Text.Origin = app.TransientGeometry.CreatePoint2d(o0.X + dx, o0.Y + dy);
                sheet.Update(); sheet.Update();
            }
            catch { }
            Refrescar(d);
            if (aceptable()) return true;
        }
        return false;
    }

    /// <summary>Cotas cuyas líneas (línea de cota, auxiliares o directriz) pasan sobre el texto de una nota o símbolo.</summary>
    public List<GeneralDimension> LineasSobreAnotaciones() =>
        _dims.Where(d => _anotaciones.Any(a => Toca(_lineasLargas[d], a))).ToList();

    /// <summary>Diagnóstico: qué cajas de anotación toca cada línea de la cota (SG_DEBUG).</summary>
    public IEnumerable<string> DetalleAnotaciones(GeneralDimension d) =>
        _anotaciones.Where(a => Toca(_lineasLargas[d], a))
            .Select(a => $"caja [{a.X0:0.00}, {a.X1:0.00}] × [{a.Y0:0.00}, {a.Y1:0.00}]; líneas: " +
                         string.Join(" ", _lineasLargas[d].Where(s => Geometria.Toca(s, a.Ampliar(-Holgura))).Select(s => $"({s.X1:0.00},{s.Y1:0.00})-({s.X2:0.00},{s.Y2:0.00})")));

    /// <summary>¿Pasa alguna línea de cota por la caja? Es el error que cuenta el control (E-091).</summary>
    public bool LineaSobre(in Caja c)
    {
        foreach (var d in _dims)
            if (_lineasLargas.TryGetValue(d, out var segs) && Toca(segs, c)) return true;
        return false;
    }

    /// <summary>¿Pasa alguna línea de cota por la caja, o la toca el texto de alguna cota? Para colocar un símbolo (E-090).</summary>
    public bool Ocupada(in Caja c)
    {
        foreach (var d in _dims)
        {
            if (_lineasLargas.TryGetValue(d, out var segs) && Toca(segs, c)) return true;
            if (_caja.GetValueOrDefault(d) is Caja t && t.Toca(c.Ampliar(-Holgura))) return true;
        }
        return false;
    }

    /// <summary>
    /// Reparación: para cada cota con violaciones se prueban posiciones candidatas del texto (deslizar a lo largo de su
    /// fila si pertenece a una serie; anillo de posiciones alrededor si es un Ø o un radio; ambos ejes en el resto). Se
    /// descartan primero las que la predicción ya da por malas y las demás se aplican y se MIDEN de verdad; se conserva
    /// la mejor. Orden de resolución de la especificación §46: mover el texto antes que cualquier otra medida.
    /// </summary>
    public int Reparar(Application app, Sheet sheet, ISet<GeneralDimension> enSerie, Action<string> log, Func<GeneralDimension, string> nombre)
    {
        var reparadas = 0;
        var intentadas = new HashSet<GeneralDimension>();
        // Segunda pasada (E-086): reparar una cota puede crear una violación en otra que al empezar estaba limpia (su texto
        // queda encima del de la otra); esas se reparan también, una sola vez cada una.
        for (var pasada = 0; pasada < 2; pasada++)
        foreach (var d in _dims.Where(x => Violaciones(x) > 0 && (pasada == 0 || !intentadas.Contains(x))).ToList())
        {
            intentadas.Add(d);
            var v0 = Violaciones(d);
            if (v0 == 0 || _caja.GetValueOrDefault(d) is not Caja b0) continue;   // otra reparación ya la resolvió
            Point2d o0;
            try { o0 = d.Text.Origin; } catch { continue; }
            var cands = new List<(double Dx, double Dy)>();
            var radial = d is DiameterGeneralDimension or RadiusGeneralDimension;
            (double X, double Y)? centro = null;
            var horizontal = b0.Ancho >= b0.Alto;
            if (radial)
            {
                // Anillos alrededor del CENTRO del círculo o arco acotado (no del texto actual): así se exploran todas las
                // direcciones y distancias desde el elemento, incluidas las de fuera de la pieza.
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
            var medidasV = new List<(double Dx, double Dy, int V)> { (0, 0, v0) };
            void Probar(IEnumerable<(double Dx, double Dy)> lista, int maximo)
            {
                var medidas = 0;
                foreach (var (dx, dy) in lista.OrderBy(c => c.Dx * c.Dx + c.Dy * c.Dy))
                {
                    // Predicción barata con la caja trasladada (sin mis líneas, que aún no se conocen). En Ø y radios no vale:
                    // Inventor reorienta el texto al moverlo y la caja real cambia, así que se mide cada candidata.
                    if (!radial && Violaciones(d, b0.Mover(dx, dy), conLineasPropias: false) > 0) continue;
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
                            log($"      [debug] {nombre(d)} ({dx:0.0},{dy:0.0}) → {v} · caja {(_caja[d] is Caja q ? $"({q.X0:0.0},{q.Y0:0.0})–({q.X1:0.0},{q.Y1:0.0})" : "?")} · {_orientada[d]}");
                        medidasV.Add((dx, dy, v));
                        if (v < mejor.V) mejor = (v, dx, dy);
                        if (v == 0) break;
                    }
                    catch (Exception ex) { if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1") log($"      [debug] {nombre(d)}: {ex.Message}"); }
                }
            }
            Probar(cands, radial ? 60 : 14);
            // Segunda fase de los Ø y radios (E-068), solo si la primera no ha dejado la cota limpia: direcciones cada 15° y
            // distancias de hasta 13 cm, para llegar a los huecos libres de la hoja (idea del plan de 3DDescomposer: llevar el
            // texto con directriz a una región libre cuando junto a la pieza no cabe). Se descartan las que caerían fuera del
            // borde útil o sobre una vista según la caja actual del texto trasladada.
            if (mejor.V > 0 && radial && centro is var (cx2, cy2))
            {
                var primera = cands.ToHashSet();
                var amplia = new List<(double Dx, double Dy)>();
                foreach (var r in new[] { 1.5, 2.2, 3.0, 3.8, 4.6, 5.5, 6.5, 8.0, 9.5, 11.0, 13.0 })
                    for (var a = 0; a < 360; a += 15)
                        amplia.Add((cx2 + r * Math.Cos(a * Math.PI / 180) - o0.X, cy2 + r * Math.Sin(a * Math.PI / 180) - o0.Y));
                Probar(amplia.Where(x => !primera.Contains(x) && b0.Mover(x.Dx, x.Dy).Dentro(_util)
                                         && !_obs.Any(o => o.Pisa(b0.Mover(x.Dx, x.Dy), 0))), 40);
            }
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
            // Si la mejor no reproduce su medida al volver a ponerla, se prueban las demás igual de buenas (Fijar).
            if (aplicado != (mejor.Dx, mejor.Dy))
            {
                var objetivo = mejor.V;
                var iguales = medidasV.Where(m => m.V == objetivo && (m.Dx, m.Dy) != (mejor.Dx, mejor.Dy)).Select(m => (m.Dx, m.Dy));
                Fijar(app, sheet, d, o0, new[] { (mejor.Dx, mejor.Dy) }.Concat(iguales).ToList(), () => Violaciones(d) <= objetivo);
            }
            Refrescar(d);
            mejor.V = Violaciones(d);   // valor REAL final (lo que verá el QA)
            if (mejor.V < v0) { reparadas++; log($"    reparación: {nombre(d)} {v0} → {mejor.V} (texto movido {Math.Sqrt(mejor.Dx * mejor.Dx + mejor.Dy * mejor.Dy) * 10:0} mm)"); }
            else log($"    reparación: {nombre(d)} sin posición mejor ({v0}; {pruebas} candidatas medidas)");
        }
        return reparadas;
    }
}
