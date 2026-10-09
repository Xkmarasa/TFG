using Inventor;

namespace SyntheticGen;

/// <summary>
/// Asociación de las cotas y notas de un plano con los cilindros del modelo que miden (E-074): por cada cota o nota, los
/// cilindros a los que llega a través de sus intenciones (curva del dibujo → arista o cara del modelo). Sirve al revisor
/// para saber qué cilindros define cada cota, aunque haya otro con el mismo Ø, y qué cotas miden lo mismo.
/// </summary>
public sealed class Asociacion
{
    /// <summary>Eje (punto más cercano al origen y dirección con signo fijo) y radio de una cara cilíndrica, redondeados.</summary>
    public readonly record struct Clave(double Ox, double Oy, double Oz, double Dx, double Dy, double Dz, double R);

    /// <summary>Cilindro del modelo: su clave y su tramo a lo largo del eje. Dos tramos de un eje con el mismo Ø son dos
    /// cilindros; las caras de un cilindro partido (p. ej., por un chavetero) se solapan en el eje y son uno.</summary>
    public sealed class Cilindro
    {
        public required Clave K { get; init; }
        public double T0 { get; set; }
        public double T1 { get; set; }
        public bool Completo { get; set; }
        public double D => Math.Round(2 * K.R * 10, 2);
    }

    readonly List<Cilindro> _cilindros = new();
    const double TolEje = 1e-3;   // cm

    /// <summary>Cilindros completos (alguna arista es una circunferencia entera: un taladro, un tramo de eje).</summary>
    public IEnumerable<Cilindro> Completos => _cilindros.Where(c => c.Completo);

    static double Red(double v) => Math.Round(v, 3);

    static (Clave K, double T0, double T1)? Datos(Face f)
    {
        try
        {
            if (f.SurfaceType != SurfaceTypeEnum.kCylinderSurface) return null;
            var c = (Cylinder)f.Geometry;
            double dx = c.AxisVector.X, dy = c.AxisVector.Y, dz = c.AxisVector.Z;
            var n = Math.Sqrt(dx * dx + dy * dy + dz * dz); dx /= n; dy /= n; dz /= n;
            if (dx < -1e-9 || (Math.Abs(dx) < 1e-9 && (dy < -1e-9 || (Math.Abs(dy) < 1e-9 && dz < 0)))) { dx = -dx; dy = -dy; dz = -dz; }
            double px = c.BasePoint.X, py = c.BasePoint.Y, pz = c.BasePoint.Z;
            var t = px * dx + py * dy + pz * dz;
            var k = new Clave(Red(px - t * dx), Red(py - t * dy), Red(pz - t * dz), Red(dx), Red(dy), Red(dz), Math.Round(c.Radius, 4));
            // Tramo axial: proyección de los vértices de la cara sobre el eje.
            var ts = new List<double>();
            foreach (Vertex v in f.Vertices) { var q = v.Point; ts.Add(q.X * dx + q.Y * dy + q.Z * dz); }
            if (ts.Count == 0) return (k, double.NegativeInfinity, double.PositiveInfinity);
            return (k, ts.Min(), ts.Max());
        }
        catch { return null; }
    }

    /// <summary>Lee los cilindros de las piezas de la hoja (fuerza antes la carga de sus modelos).</summary>
    public static Asociacion De(Sheet hoja)
    {
        var a = new Asociacion();
        // Inventor no carga el modelo de un dibujo abierto en invisible hasta que se leen las curvas de sus vistas.
        foreach (DrawingView v in hoja.DrawingViews)
            try { foreach (DrawingCurve c in v.DrawingCurves) break; } catch { }
        var piezas = new HashSet<string>();
        foreach (DrawingView v in hoja.DrawingViews)
        {
            PartDocument? p = null;
            try { p = v.ReferencedDocumentDescriptor.ReferencedDocument as PartDocument; } catch { }
            if (p == null || !piezas.Add(p.FullFileName)) continue;
            try
            {
                foreach (SurfaceBody b in p.ComponentDefinition.SurfaceBodies)
                    foreach (Face f in b.Faces)
                        try
                        {
                            if (Datos(f) is not var (k, t0, t1)) continue;
                            var completo = f.Edges.Cast<Edge>().Any(e => { try { return e.GeometryType == CurveTypeEnum.kCircleCurve; } catch { return false; } });
                            var c = a.Buscar(k, t0, t1);
                            if (c == null) a._cilindros.Add(new Cilindro { K = k, T0 = t0, T1 = t1, Completo = completo });
                            else { c.T0 = Math.Min(c.T0, t0); c.T1 = Math.Max(c.T1, t1); c.Completo |= completo; }
                        }
                        catch { }
            }
            catch { }
        }
        a.FundirRanuras();
        return a;
    }

    /// <summary>
    /// Un tramo cortado por una ranura (p. ej., un Ø20 con una garganta de Ø19 de 1,3 mm) son dos caras de Ø20 separadas,
    /// pero una sola medida: se funden los cilindros iguales separados por un hueco de 5 mm como mucho si en ese hueco hay un
    /// cilindro coaxial más estrecho.
    /// </summary>
    void FundirRanuras()
    {
        const double HuecoMax = 0.5;   // cm
        bool fundido;
        do
        {
            fundido = false;
            foreach (var a in _cilindros.ToList())
                foreach (var b in _cilindros.Where(x => x != a && x.K == a.K && x.T0 > a.T1 && x.T0 - a.T1 <= HuecoMax).ToList())
                {
                    var ranura = _cilindros.Any(g => g.K.R < a.K.R && g.K.Dx == a.K.Dx && g.K.Dy == a.K.Dy && g.K.Dz == a.K.Dz
                                                     && g.K.Ox == a.K.Ox && g.K.Oy == a.K.Oy && g.K.Oz == a.K.Oz
                                                     && g.T0 <= a.T1 + TolEje && g.T1 >= b.T0 - TolEje);
                    if (!ranura) continue;
                    a.T1 = Math.Max(a.T1, b.T1); a.Completo |= b.Completo;
                    _cilindros.Remove(b);
                    fundido = true;
                    break;
                }
        } while (fundido);
    }

    /// <summary>
    /// Clave de lo que mide una cota cuando no es geometría del modelo: una línea de centros circular (la circunferencia
    /// de los taladros de una brida), por su centro y su radio en la hoja. Null si la cota mide otra cosa.
    /// </summary>
    public static (double, double, double)? LineaDeCentros(GeneralDimension d)
    {
        try
        {
            object? g = d switch
            {
                DiameterGeneralDimension dia => dia.Intent.Geometry,
                RadiusGeneralDimension rad => rad.Intent.Geometry,
                _ => null,
            };
            if (g is not Centerline cl) return null;
            dynamic geo = cl.Geometry;
            return (Math.Round((double)geo.Center.X, 3), Math.Round((double)geo.Center.Y, 3), Math.Round((double)geo.Radius, 3));
        }
        catch { return null; }
    }

    Cilindro? Buscar(Clave k, double t0, double t1) =>
        _cilindros.FirstOrDefault(c => c.K == k && t0 <= c.T1 + TolEje && t1 >= c.T0 - TolEje);

    /// <summary>Cilindro al que pertenece una cara, o null.</summary>
    Cilindro? DeCara(Face f) => Datos(f) is var (k, t0, t1) ? Buscar(k, t0, t1) : null;

    /// <summary>Cilindros a los que llega una entidad del modelo: una cara, o las caras de una arista.</summary>
    IEnumerable<Cilindro> DeEntidad(object? e)
    {
        switch (e)
        {
            case Face f:
                if (DeCara(f) is Cilindro c) yield return c;
                break;
            case Edge a:
                foreach (Face f in a.Faces) if (DeCara(f) is Cilindro c2) yield return c2;
                break;
        }
    }

    static object? Modelo(object? geometria)
    {
        try { return geometria is DrawingCurve dc ? dc.ModelGeometry : null; } catch { return null; }
    }

    static object? GeometriaIntencion(Func<GeometryIntent> leer)
    {
        try { return leer().Geometry; } catch { return null; }
    }

    /// <summary>Cilindros que mide una cota (por sus intenciones).</summary>
    public HashSet<Cilindro> DeCota(GeneralDimension d)
    {
        var l = new HashSet<Cilindro>();
        void Añadir(Func<GeometryIntent> leer) { foreach (var c in DeEntidad(Modelo(GeometriaIntencion(leer)))) l.Add(c); }
        switch (d)
        {
            case LinearGeneralDimension lin: Añadir(() => lin.IntentOne); Añadir(() => lin.IntentTwo); break;
            case DiameterGeneralDimension dia: Añadir(() => dia.Intent); break;
            case RadiusGeneralDimension rad: Añadir(() => rad.Intent); break;
        }
        return l;
    }

    /// <summary>Cilindros a los que apunta una nota con directriz (por la intención de sus nodos) o una nota de taladro.</summary>
    public HashSet<Cilindro> DeNota(dynamic nota)
    {
        var l = new HashSet<Cilindro>();
        try
        {
            foreach (dynamic nodo in nota.Leader.AllNodes)
                try { foreach (var c in DeEntidad(Modelo((object)nodo.AttachedEntity.Geometry))) l.Add(c); } catch { }
        }
        catch { }
        try { foreach (var c in DeEntidad(Modelo((object)nota.Intent.Geometry))) l.Add(c); } catch { }
        return l;
    }

    /// <summary>Sonda (--asociar &lt;plano.idw&gt;): qué cilindros mide cada cota y nota, y qué cilindros completos quedan sin ninguna.</summary>
    public static void Sonda(Application app, string idw, Action<string> log)
    {
        var doc = (DrawingDocument)app.Documents.Open(idw, false);
        try
        {
            var hoja = doc.Sheets[1];
            var a = De(hoja);
            var medidos = new HashSet<Cilindro>();
            string Txt(Cilindro c) => $"Ø{c.D} [{c.T0 * 10:0.#}–{c.T1 * 10:0.#}]";
            foreach (GeneralDimension d in hoja.DrawingDimensions.GeneralDimensions)
            {
                var cs = a.DeCota(d); medidos.UnionWith(cs);
                string t; try { t = d.Text.Text; } catch { t = "?"; }
                log($"  cota '{t}': {string.Join(", ", cs.Select(Txt))}");
            }
            foreach (LeaderNote n in hoja.DrawingNotes.LeaderNotes)
            {
                var cs = a.DeNota(n); medidos.UnionWith(cs);
                log($"  nota '{n.Text}': {string.Join(", ", cs.Select(Txt))}");
            }
            log($"  cilindros completos: {a.Completos.Count()}; sin cota ni nota: {string.Join(", ", a.Completos.Except(medidos).Select(Txt))}");
        }
        finally { doc.Close(true); }
    }
}
