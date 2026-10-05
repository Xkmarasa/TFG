using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// [v0.9, conservado para comparación A/B con --v09] Plano de PLACA (criterios en docs/criterios_acotacion_sinteticos.md):
///  R-P1 Vista principal: la cara con los taladros; corte A-A por el centro si hay cajera o agujero central (si no, vista proyectada).
///  R-P2 Situación de taladros, agujero central y cajera en PARALELO desde la esquina de referencia
///       (canto izquierdo y canto inferior); las cotas totales L y W son la última cota de cada serie.
///  R-P3 Taladros iguales: una nota "n× Øa pasante".
///  R-P4 Agujero central con Ø y ajuste H7.
///  R-P5 Cajera: largo, ancho y radios interiores en planta; profundidad en el corte A-A.
///  R-P6 Radios de esquina iguales: una sola cota "4× R".
///  R-P7 Espesor en la vista proyectada.
/// </summary>
public static class PlacaDrawingV09
{
    const string N129 = "UNE-EN ISO 129-1";

    public static DrawingKit Build(Application app, PartDocument part, PlacaParams p, string id, Action<string> log)
    {
        var k = new DrawingKit(app, log);
        var sheet = k.Sheet; var tg = app.TransientGeometry;

        // Objetivos de las dos series de cotas en paralelo.
        var xs = p.Xs.Select(x => (v: x, what: "columna de taladros")).ToList();
        var ys = p.Ys.Select(y => (v: y, what: "fila de taladros")).ToList();
        if (p.DCentral != null) { xs.Add((p.L / 2, "centro agujero central")); ys.Add((p.W / 2, "centro agujero central")); }
        if (p.CajeraL is double cl0 && p.CajeraW is double cw0) { xs.Add((p.L / 2 - cl0 / 2, "cajera (canto izquierdo)")); ys.Add((p.W / 2 - cw0 / 2, "cajera (canto inferior)")); }
        xs.Add((p.L, "longitud total")); ys.Add((p.W, "anchura total"));
        // Si el agujero central coincide en X con una columna de taladros, la cota común se refiere al agujero central
        // (elemento funcional H7) y la columna queda ligada a él por una línea de centros común (ver más abajo).
        var alineadasX = xs.GroupBy(t => Math.Round(t.v, 3)).Where(g => g.Any(t => t.what.StartsWith("centro")) && g.Any(t => t.what.StartsWith("columna")))
                           .Select(g => g.First().v).ToList();
        xs = xs.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.OrderBy(t => t.what.StartsWith("centro") ? 0 : 1).First()).OrderBy(t => t.v).ToList();
        ys = ys.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.First()).OrderBy(t => t.v).ToList();

        double s = 1;
        foreach (var cand in new[] { 2.0, 1.0, 0.5, 0.2 })
        {
            var w = Cm(p.L) * cand + 1.5 + 0.8 * ys.Count;
            var h = Cm(p.W) * cand + 1.5 + 0.8 * xs.Count + 3.5 + Cm(p.T) * cand;
            s = cand;
            if (w <= 30 && h <= 21.5) break;
        }
        var cx = 4 + Cm(p.L) * s / 2 + 1;
        var topRows = 1.2 + 0.8 * xs.Count;
        var cy = 27.8 - topRows - Cm(p.W) * s / 2;
        var front = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(cx, cy), s,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        // R-P1: con cajera o agujero central, corte A-A horizontal por el centro; si no, vista proyectada.
        var posInf = tg.CreatePoint2d(cx, cy - Cm(p.W) * s / 2 - 3.0 - Cm(p.T) * s / 2);
        // El corte solo aporta información si hay cajera (profundidad); un agujero pasante ya queda definido en planta (§32).
        var conCorte = p.CajeraL != null;
        var wS = Cm(p.L) * s;
        DrawingView side = (conCorte ? k.Section(front, tg.CreatePoint2d(cx - wS / 2 - 0.6, cy), tg.CreatePoint2d(cx + wS / 2 + 0.6, cy), posInf, "A") : null)
                           ?? sheet.DrawingViews.AddProjectedView(front, posInf, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        var enCorte = side.ViewType == DrawingViewTypeEnum.kSectionDrawingViewType;
        var vistaInf = enCorte ? "corte A-A" : "alzado";

        var cs = k.Curves(front);
        var verts = cs.Where(c => c.IsVertical()).ToList(); var hors = cs.Where(c => c.IsHorizontal()).ToList();
        var x0 = verts.Min(c => c.X1); var y0 = hors.Min(c => c.Y1);
        double SX(double x) => x0 + Cm(x) * s; double SY(double y) => y0 + Cm(y) * s;
        Seg VLine(double x) => verts.Where(c => Math.Abs(c.X1 - SX(x)) < 2e-3).OrderByDescending(c => c.Length).First();
        Seg HLine(double y) => hors.Where(c => Math.Abs(c.Y1 - SY(y)) < 2e-3).OrderByDescending(c => c.Length).First();
        // Circunferencia de un taladro por su centro; con Ø exacto si existe (en roscados nativos el Ø modelado lo fija
        // la tabla de roscas de Inventor, así que se toma la menor circunferencia completa con ese centro).
        Seg? CircleAt(double x, double y, double d)
        {
            var enCentro = cs.Where(c => c.Kind == "circle" && Math.Abs(c.Cx - SX(x)) < 2e-3 && Math.Abs(c.Cy - SY(y)) < 2e-3).ToList();
            return enCentro.FirstOrDefault(c => Math.Abs(c.R - Cm(d / 2) * s) < 2e-3) ?? (p.Rosca != null && Math.Abs(d - p.DTaladro) < 1e-9 ? enCentro.OrderBy(c => c.R).FirstOrDefault() : null);
        }

        GeometryIntent TargetX(double x, string what)
        {
            if (what.StartsWith("columna")) return k.Intent(CircleAt(x, p.My, p.DTaladro)!, PointIntentEnum.kCenterPointIntent);
            if (what.StartsWith("centro")) return k.Intent(CircleAt(x, p.W / 2, p.DCentral!.Value)!, PointIntentEnum.kCenterPointIntent);
            return k.Intent(VLine(x));
        }
        GeometryIntent TargetY(double y, string what)
        {
            if (what.StartsWith("fila")) return k.Intent(CircleAt(p.Xs.Last(), y, p.DTaladro)!, PointIntentEnum.kCenterPointIntent);
            if (what.StartsWith("centro")) return k.Intent(CircleAt(p.L / 2, y, p.DCentral!.Value)!, PointIntentEnum.kCenterPointIntent);
            return k.Intent(HLine(y));
        }

        // R-P2: series en paralelo desde el canto izquierdo (arriba) y desde el canto inferior (derecha).
        var left = k.Intent(VLine(0)); var bottom = k.Intent(HLine(0));
        for (var i = 0; i < xs.Count; i++)
        {
            GeometryIntent tgt;
            try { tgt = TargetX(xs[i].v, xs[i].what); } catch { log($"    ✗ X{i + 1}: geometría no encontrada ({xs[i].what})"); continue; }
            k.Linear($"X{i + 1}", "planta", k.P((SX(0) + SX(xs[i].v)) / 2, SY(p.W) + 1.2 + 0.8 * i), left, tgt,
                DimensionTypeEnum.kHorizontalDimensionType, xs[i].v, xs[i].what, "R-P2 cotas en paralelo desde el canto izquierdo", N129);
        }
        for (var j = 0; j < ys.Count; j++)
        {
            GeometryIntent tgt;
            try { tgt = TargetY(ys[j].v, ys[j].what); } catch { log($"    ✗ Y{j + 1}: geometría no encontrada ({ys[j].what})"); continue; }
            k.Linear($"Y{j + 1}", "planta", k.P(SX(p.L) + 1.2 + 0.8 * j, (SY(0) + SY(ys[j].v)) / 2), bottom, tgt,
                DimensionTypeEnum.kVerticalDimensionType, ys[j].v, ys[j].what, "R-P2 cotas en paralelo desde el canto inferior", N129);
        }

        // R-P2b: columna alineada con el agujero central → línea de centros común (alineación explícita, no implícita).
        foreach (var xa in alineadasX)
        {
            try
            {
                var ents = app.TransientObjects.CreateObjectCollection();
                foreach (var y in new[] { p.My, p.W / 2, p.W - p.My })
                {
                    var c = CircleAt(xa, y, Math.Abs(y - p.W / 2) < 1e-9 ? p.DCentral!.Value : p.DTaladro);
                    if (c != null) ents.Add(k.Intent(c, PointIntentEnum.kCenterPointIntent));
                }
                sheet.Centerlines.Add(ents, Type.Missing, Type.Missing, false);
                k.Records.Add(new DimRecord($"A{alineadasX.IndexOf(xa) + 1}", "linea_centros", "planta", xa, xa, "",
                    $"columna de taladros x={xa} alineada con el agujero central", "R-P2b alineación por línea de centros común con el agujero central", N129, true,
                    SX(xa), SY(p.W) + 0.2));
            }
            catch (Exception ex) { log($"    ✗ línea de centros x={xa}: {ex.Message}"); }
        }

        // R-P3: nota de taladros.
        var h0 = CircleAt(p.Xs.Last(), p.W - p.My, p.DTaladro);
        if (h0 != null)
            k.Leader("T1", "planta", h0, SX(p.L) + 1.2 + 0.8 * ys.Count + 0.6, SY(p.W) + 0.8, p.Rosca != null ? $"{2 * p.Nx}× {p.Rosca}-6H pasante" : $"{2 * p.Nx}× Ø{p.DTaladro:0.#} pasante", p.DTaladro,
                p.Rosca != null ? $"taladros roscados {2 * p.Nx}×{p.Rosca}" : $"taladros pasantes {2 * p.Nx}×Ø{p.DTaladro}",
                p.Rosca != null ? "R-P3 nota de roscas iguales N× M (UNE-EN ISO 6410)" : "R-P3 nota de taladros iguales N× Ø", p.Rosca != null ? "UNE-EN ISO 6410-1" : N129);

        // R-P4: agujero central con H7.
        if (p.DCentral is double dc && CircleAt(p.L / 2, p.W / 2, dc) is { } cc)
        {
            // Texto en la dirección más despejada respecto a los taladros vecinos.
            // Centros de los taladros de la rejilla (por parámetros: válido también con roscas nativas).
            var holesC = p.Xs.SelectMany(x => p.Ys.Select(y => new Seg { Curve = cc.Curve, Kind = "circle", Cx = SX(x), Cy = SY(y) })).ToList();
            var best = new[] { 45.0, 135, 225, 315, 90, 270, 0, 180 }.OrderByDescending(a =>
                holesC.Count == 0 ? 180 : holesC.Min(h => { var ah = Math.Atan2(h.Cy - cc.Cy, h.Cx - cc.Cx) * 180 / Math.PI; var d = Math.Abs(((a - ah) % 360 + 540) % 360 - 180); return d; })).First();
            var rt = cc.R + 1.3; var ar = best * Math.PI / 180;
            var dim = k.Diameter("D1", "planta", k.P(cc.Cx + rt * Math.Cos(ar), cc.Cy + rt * Math.Sin(ar)), cc, dc, "agujero central (ajuste)", "R-P4 Ø con ajuste H7", "UNE-EN ISO 286-1");
            if (dim != null) { try { dim.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, "H7", ""); dim.TolerancePrecision = 3; } catch (Exception ex) { log($"    ✗ H7: {ex.Message}"); } }
            // Símbolo en la diagonal más despejada distinta de la cota (nunca en horizontal: ahí va la línea de corte).
            var best2 = new[] { (best + 180) % 360, 45.0, 135, 225, 315 }.Where(a => Math.Abs(a - best) > 1 && a % 90 != 0).OrderByDescending(a => (Math.Abs(a - (best + 180) % 360) < 1 ? 1000 : 0) +
                (holesC.Count == 0 ? 180 : holesC.Min(h => { var ah = Math.Atan2(h.Cy - cc.Cy, h.Cx - cc.Cx) * 180 / Math.PI; return Math.Abs(((a - ah) % 360 + 540) % 360 - 180); }))).First();
            var ar2 = best2 * Math.PI / 180;
            k.Rugosidad("S1", "planta", cc, cc.Cx + (cc.R + 1.6) * Math.Cos(ar2), cc.Cy + (cc.R + 1.6) * Math.Sin(ar2) - (Math.Sin(ar2) < 0 ? 0.4 : 0), 1.6, "agujero central H7", "R-G2 Ra 1,6 en agujeros con ajuste");
        }

        // R-P5: cajera (largo, ancho; profundidad por nota).
        if (p.CajeraL is double cl && p.CajeraW is double cw && p.CajeraProf is double cp)
        {
            try
            {
                var xl = p.L / 2 - cl / 2; var xr = p.L / 2 + cl / 2; var yb = p.W / 2 - cw / 2; var yt = p.W / 2 + cw / 2;
                k.Linear("K1", "planta", k.P(SX(p.L / 2), SY(yt) - 0.6), k.Intent(VLine(xl)), k.Intent(VLine(xr)), DimensionTypeEnum.kHorizontalDimensionType,
                    cl, "cajera (largo)", "R-P5 cajera: largo", N129);
                k.Linear("K2", "planta", k.P(SX(xr) - 0.6, SY(p.W / 2)), k.Intent(HLine(yb)), k.Intent(HLine(yt)), DimensionTypeEnum.kVerticalDimensionType,
                    cw, "cajera (ancho)", "R-P5 cajera: ancho", N129);
                if (!enCorte)
                    k.Leader("K3", "planta", HLine(yb), SX(xl) + 0.5, SY(0) - 0.9, $"Prof. cajera = {cp:0.#}", cp, "cajera (profundidad)", "R-P5 profundidad por nota", N129);
            }
            catch (Exception ex) { log($"    ✗ cajera: {ex.Message}"); }
        }

        // R-P5b: radios interiores de la cajera (una cota con 4×).
        if (p.CajeraRadio is double crr && p.CajeraL is double clr && p.CajeraW is double cwr)
        {
            var arcC = cs.Where(c => c.Kind == "arc" && Math.Abs(c.R - Cm(crr) * s) < 2e-3
                                     && Math.Abs(c.Cx - SX(p.L / 2)) < Cm(clr / 2) * s && Math.Abs(c.Cy - SY(p.W / 2)) < Cm(cwr / 2) * s)
                         .OrderBy(c => c.Cx + c.Cy).FirstOrDefault();   // esquina inferior izquierda: texto hacia fuera
            if (arcC != null)
            {
                var dimR = k.Radius("R2", "planta", k.P(arcC.Cx - 1.6, arcC.Cy - 1.1), arcC, crr, "radios interiores de la cajera (4)", "R-P5 radios de cajera iguales en una sola cota 4× R", N129);
                if (dimR != null) { try { dimR.Text.FormattedText = "4× <DimensionValue/>"; } catch { } }
            }
            else log("    ✗ R2: radio de cajera no encontrado");
        }

        // R-P6: radios de esquina (una cota con 4×).
        if (p.RadioEsquina is double r)
        {
            var arc = cs.Where(c => c.Kind == "arc" && Math.Abs(c.R - Cm(r) * s) < 2e-3).OrderByDescending(c => c.Cx + c.Cy).FirstOrDefault();
            if (arc != null)
            {
                var dim = k.Radius("R1", "planta", k.P(arc.Cx + 1.0, arc.Cy + 0.3), arc, r, "radios de esquina (4)", "R-P6 radios iguales en una sola cota 4× R", N129);
                if (dim != null) { try { dim.Text.FormattedText = "4× <DimensionValue/>"; } catch { } }
            }
            else log("    ✗ R1: arco de esquina no encontrado");
        }

        // R-P7: espesor en la vista proyectada.
        var sc = k.Curves(side);
        var sh = sc.Where(c => c.IsHorizontal()).ToList();
        if (sh.Count >= 2)
        {
            var hi = sh.OrderByDescending(c => c.Y1).First(); var lo = sh.OrderBy(c => c.Y1).First();
            k.Linear("E1", vistaInf, k.P(Math.Min(hi.MinX, lo.MinX) - 1.0, (hi.Y1 + lo.Y1) / 2), k.Intent(hi), k.Intent(lo), DimensionTypeEnum.kVerticalDimensionType,
                p.T, "espesor", "R-P7 espesor en la vista inferior", N129);
            if (enCorte && p.CajeraProf is double cpd && p.CajeraL is double cls)
            {
                // Fondo de la cajera: horizontal de longitud L_cajera a (espesor − profundidad) de la cara inferior.
                var fondo = sh.Where(c => Math.Abs(c.Length - Cm(cls) * s) < 3e-3 && Math.Abs(c.Y1 - (hi.Y1 - Cm(cpd) * s)) < 3e-3).FirstOrDefault()
                         ?? sh.Where(c => Math.Abs(c.Y1 - (lo.Y1 + Cm(cpd) * s)) < 3e-3 && c.Length < Cm(p.L) * s - 1e-3).FirstOrDefault();
                var cara = fondo != null && Math.Abs(fondo.Y1 - (hi.Y1 - Cm(cpd) * s)) < 3e-3 ? hi : lo;
                if (fondo != null)
                    k.Linear("K3", "corte A-A", k.P(fondo.MaxX + 1.0, (fondo.Y1 + cara.Y1) / 2), k.Intent(cara), k.Intent(fondo), DimensionTypeEnum.kVerticalDimensionType,
                        cpd, "cajera (profundidad)", "R-P5 profundidad de la cajera en el corte", N129);
                else log("    ✗ K3: fondo de la cajera no encontrado en el corte");
            }
        }
        else log("    ✗ E1: aristas de la vista proyectada no encontradas");

        k.Note(2.5, 4.2, $"Cotas en mm. Escala {DrawingKit.EscalaTexto(s)}. Tolerancias generales UNE-EN 22768-1 (ISO 2768-m).\n" +
                         $"Plano SINTÉTICO generado automáticamente ({id}) — pendiente de verificación.");
        k.RugosidadGeneral(21.5, 5.6, 3.2);
        return k;
    }
}

