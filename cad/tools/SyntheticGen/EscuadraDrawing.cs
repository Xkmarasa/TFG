using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Plano de ESCUADRA (soporte en L) (criterios en docs/criterios_acotacion_sinteticos.md):
///  R-L1 Vista principal: perfil en L; vista superior (ala horizontal) y lateral (ala vertical) con sus taladros.
///  R-L2 En el perfil: longitudes de las alas desde las caras exteriores, espesores y radio interior.
///  R-L3 Taladros de cada ala situados en paralelo desde la cara exterior de la otra ala (X o Y) y desde el canto (Z).
///  R-L4 Anchura B una sola vez (vista superior); una nota N× Ø por ala.
/// </summary>
public static class EscuadraDrawing
{
    const string N129 = "UNE-EN ISO 129-1";

    public static DrawingKit Build(Application app, PartDocument part, EscuadraParams p, string id, Action<string> log)
    {
        var k = new DrawingKit(app, log);
        // D1 (E-047): filas desde el perfil de estilo; el lado de cada serie lo fija la composición de las tres vistas
        // (planta debajo del perfil, lateral a su derecha: §10, «salvo vista vecina»). La única serie con los dos lados
        // libres es la de situaciones Z de la planta (a su izquierda o a su derecha): esa puede pedirla el perfil (V3,
        // E-098). Las demás tienen al otro lado una vista vecina o el borde de la hoja.
        var n = Opciones.Perfil.Norma;
        var ladoZ = Opciones.Perfil.LadoSerie(false, Lado.Izquierda);
        k.Preparar(IntencionesFamilias.Escuadra(p), "perfil");
        var sheet = k.Sheet; var tg = app.TransientGeometry;
        var zs = p.Zs.Distinct().OrderBy(z => z).ToList();

        double s = 1, left = n.PrimeraFilaCm + n.PasoFilaCm * (zs.Count + 1);
        foreach (var cand in new[] { 2.0, 1.0, 0.5, 0.2, 0.1, 0.05 })   // 1:10 y 1:20 para piezas leídas grandes (E-111)
        {
            s = cand;
            var w = left + Cm(p.Lh) * s + 2.8 + Cm(p.B) * s + n.PrimeraFilaCm + n.PasoFilaCm * p.YsVertical.Length;
            var h = 1.8 + Cm(p.Lv) * s + 3.0 + Cm(p.B) * s + n.PrimeraFilaCm + n.PasoFilaCm * p.XsHorizontal.Length;
            if (w <= 36 && h <= 22.5) break;
        }
        var fx = 3 + left + Cm(p.Lh) * s / 2; var fy = 27.5 - 1.8 - Cm(p.Lv) * s / 2;
        var front = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(fx, fy), s,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        var top = sheet.DrawingViews.AddProjectedView(front, tg.CreatePoint2d(fx, fy - Cm(p.Lv) * s / 2 - 3.0 - Cm(p.B) * s / 2), DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        var side = sheet.DrawingViews.AddProjectedView(front, tg.CreatePoint2d(fx + Cm(p.Lh) * s / 2 + 2.8 + Cm(p.B) * s / 2, fy), DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);

        Point2d M(DrawingView v, double x, double y, double z) => v.ModelToSheetSpace(tg.CreatePoint(Cm(x), Cm(y), Cm(z)));
        // Línea de la vista que contiene los puntos de modelo a y b (proyectados).
        Seg? Line(List<Seg> cs, Point2d a, Point2d b)
        {
            bool On(Seg c, Point2d q)
            {
                var dx = c.X2 - c.X1; var dy = c.Y2 - c.Y1; var len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-6) return false;
                var cross = Math.Abs((q.X - c.X1) * dy - (q.Y - c.Y1) * dx) / len;
                return cross < 2e-3;
            }
            return cs.Where(c => c.Kind == "line" && On(c, a) && On(c, b)).OrderByDescending(c => c.Length).FirstOrDefault();
        }
        Seg? CircleAt(List<Seg> cs, Point2d c0, double d) => cs.FirstOrDefault(c => c.Kind == "circle" && Math.Abs(c.Cx - c0.X) < 2e-3 && Math.Abs(c.Cy - c0.Y) < 2e-3 && Math.Abs(c.R - Cm(d / 2) * s) < 2e-3);

        // ── Perfil (vista principal) ───────────────────────────────────────
        var cf = k.Curves(front);
        var zf = p.B / 2; // profundidad irrelevante en esta vista
        var xOut = Line(cf, M(front, 0, 0, zf), M(front, 0, p.Lv, zf));
        var xEnd = Line(cf, M(front, p.Lh, 0, zf), M(front, p.Lh, p.T, zf));
        var yBot = Line(cf, M(front, 0, 0, zf), M(front, p.Lh, 0, zf));
        var yTop = Line(cf, M(front, 0, p.Lv, zf), M(front, p.T, p.Lv, zf));
        var yLegTop = Line(cf, M(front, p.Lh, p.T, zf), M(front, p.T + p.Ri + 1, p.T, zf));
        var xLegIn = Line(cf, M(front, p.T, p.Lv, zf), M(front, p.T, p.T + p.Ri + 1, zf));
        var o = M(front, 0, 0, zf); var fr = M(front, p.Lh, p.Lv, zf);
        if (xOut != null && xEnd != null)
            k.Linear("F1", "perfil", k.P((o.X + fr.X) / 2, o.Y - n.PrimeraFilaCortaCm), k.Intent(xOut), k.Intent(xEnd), DimensionTypeEnum.kHorizontalDimensionType,
                p.Lh, "longitud del ala horizontal", "R-L2 ala horizontal desde la cara exterior del ala vertical", N129);
        if (yBot != null && yTop != null)
            k.Linear("F2", "perfil", k.P(o.X - n.PrimeraFilaCortaCm, (o.Y + fr.Y) / 2), k.Intent(yBot), k.Intent(yTop), DimensionTypeEnum.kVerticalDimensionType,
                p.Lv, "altura del ala vertical", "R-L2 ala vertical desde la cara inferior", N129);
        if (yBot != null && yLegTop != null)
            k.Linear("F3", "perfil", k.P(fr.X + n.PrimeraFilaCortaCm, o.Y + Cm(p.T) * s / 2), k.Intent(yBot), k.Intent(yLegTop), DimensionTypeEnum.kVerticalDimensionType,
                p.T, "espesor del ala horizontal", "R-L2 espesor", N129);
        if (xOut != null && xLegIn != null)
            k.Linear("F4", "perfil", k.P(o.X + Cm(p.T) * s / 2, fr.Y + n.PrimeraFilaCortaCm), k.Intent(xOut), k.Intent(xLegIn), DimensionTypeEnum.kHorizontalDimensionType,
                p.T, "espesor del ala vertical", "R-L2 espesor", N129);
        if (p.Ri > 0)
        {
            var arc = cf.FirstOrDefault(c => c.Kind == "arc" && Math.Abs(c.R - Cm(p.Ri) * s) < 2e-3);
            if (arc != null) k.Radius("F5", "perfil", k.P(arc.Cx + 1.2, arc.Cy + 1.2), arc, p.Ri, "radio interior", "R-L2 radio interior con R", N129);
            else log("    ✗ F5: radio interior no encontrado");
        }
        foreach (var (idd, seg) in new[] { ("F1/F2 cara exterior", xOut), ("F1 extremo", xEnd), ("F2/F3 base", yBot), ("F2 superior", yTop), ("F3 cara ala", yLegTop), ("F4 cara ala", xLegIn) })
            if (seg == null) log($"    ✗ perfil: línea no encontrada ({idd})");

        // ── Vista superior: taladros del ala horizontal ────────────────────
        var ct = k.Curves(top);
        var tEdgeX0 = Line(ct, M(top, 0, p.T, 0), M(top, 0, p.T, p.B)) ?? Line(ct, M(top, 0, p.Lv, 0), M(top, 0, p.Lv, p.B));
        var tEdgeZ0 = Line(ct, M(top, 0, p.T, 0), M(top, p.Lh, p.T, 0)) ?? Line(ct, M(top, 0, p.Lv, 0), M(top, p.Lh, p.Lv, 0));
        var tEdgeZB = Line(ct, M(top, 0, p.T, p.B), M(top, p.Lh, p.T, p.B)) ?? Line(ct, M(top, 0, p.Lv, p.B), M(top, p.Lh, p.Lv, p.B));
        var tO = M(top, 0, p.T, 0); var tFar = M(top, p.Lh, p.T, p.B);
        // ¿Hacia dónde crece Z en la vista superior? (para colocar filas fuera de la vista)
        var zUp = M(top, 0, p.T, p.B).Y > tO.Y;
        double outY(double i) => Math.Min(tO.Y, tFar.Y) - n.PrimeraFilaCortaCm - n.PasoFilaCm * i;
        var xsH = p.XsHorizontal.Distinct().OrderBy(x => x).ToList();
        if (tEdgeX0 != null)
            for (var i = 0; i < xsH.Count; i++)
            {
                var c = CircleAt(ct, M(top, xsH[i], p.T, zs[0]), p.DTaladro);
                if (c == null) { log($"    ✗ H{i + 1}: taladro no encontrado"); continue; }
                k.Linear($"H{i + 1}", "planta", k.P((tO.X + c.Cx) / 2, outY(i)), k.Intent(tEdgeX0), k.Intent(c, PointIntentEnum.kCenterPointIntent),
                    DimensionTypeEnum.kHorizontalDimensionType, xsH[i], "taladro ala horizontal (situación X)", "R-L3 situación desde la cara exterior del ala vertical", N129);
            }
        else log("    ✗ planta: canto x=0 no encontrado");
        var zRef = zUp ? tEdgeZ0 : tEdgeZ0; // referencia: canto z=0
        if (zRef != null)
        {
            var xLeft = Math.Min(tO.X, tFar.X); var xRight = Math.Max(tO.X, tFar.X);
            double FilaZ(int j) => ladoZ == Lado.Derecha ? xRight + n.PrimeraFilaCm + n.PasoFilaCm * j : xLeft - n.PrimeraFilaCm - n.PasoFilaCm * j;
            for (var j = 0; j < zs.Count; j++)
            {
                // Del taladro de la columna más cercana a la serie, para que las auxiliares no crucen los demás.
                var c = CircleAt(ct, M(top, ladoZ == Lado.Derecha ? xsH[^1] : xsH[0], p.T, zs[j]), p.DTaladro);
                if (c == null) continue;
                k.Linear($"Z{j + 1}", "planta", k.P(FilaZ(j), (M(top, 0, p.T, 0).Y + c.Cy) / 2), k.Intent(zRef), k.Intent(c, PointIntentEnum.kCenterPointIntent),
                    DimensionTypeEnum.kVerticalDimensionType, zs[j], "taladros (situación Z)", "R-L3 situación desde el canto de referencia", N129);
            }
            if (tEdgeZB != null)
                k.Linear("B1", "planta", k.P(FilaZ(zs.Count), (tO.Y + tFar.Y) / 2), k.Intent(zRef), k.Intent(tEdgeZB),
                    DimensionTypeEnum.kVerticalDimensionType, p.B, "anchura de la escuadra", "R-L4 anchura una sola vez", N129);
        }
        else log("    ✗ planta: canto z=0 no encontrado");
        var h0 = CircleAt(ct, M(top, xsH[^1], p.T, zs[^1]), p.DTaladro);
        if (h0 != null)
            k.Leader("T1", "planta", h0, h0.Cx + 1.5, Math.Max(tO.Y, tFar.Y) + 0.3, $"{DrawingKit.Veces(p.XsHorizontal.Length * zs.Count)}Ø{p.DTaladro:0.#} pasante", p.DTaladro,
                "taladros del ala horizontal", "R-L4 nota de taladros iguales", N129);

        // ── Vista lateral: taladros del ala vertical ───────────────────────
        var cl = k.Curves(side);
        var sBot = Line(cl, M(side, 0, 0, 0), M(side, 0, 0, p.B));
        var sO = M(side, 0, 0, 0); var sFar = M(side, 0, p.Lv, p.B);
        var ysV = p.YsVertical.Distinct().OrderBy(y => y).ToList();
        if (sBot != null)
            for (var i = 0; i < ysV.Count; i++)
            {
                var c = CircleAt(cl, M(side, 0, ysV[i], zs[0]), p.DTaladro);
                if (c == null) { log($"    ✗ V{i + 1}: taladro no encontrado"); continue; }
                k.Linear($"V{i + 1}", "lateral", k.P(Math.Max(sO.X, sFar.X) + n.PrimeraFilaCm + n.PasoFilaCm * i, (sO.Y + c.Cy) / 2), k.Intent(sBot), k.Intent(c, PointIntentEnum.kCenterPointIntent),
                    DimensionTypeEnum.kVerticalDimensionType, ysV[i], "taladro ala vertical (situación Y)", "R-L3 situación desde la cara inferior", N129);
            }
        else log("    ✗ lateral: base no encontrada");
        var sZ0 = Line(cl, M(side, 0, 0, 0), M(side, 0, p.Lv, 0));
        if (sZ0 != null)
            for (var j = 0; j < zs.Count; j++)
            {
                var c = CircleAt(cl, M(side, 0, ysV[0], zs[j]), p.DTaladro);
                if (c == null) continue;
                k.Linear($"W{j + 1}", "lateral", k.P((sO.X + c.Cx) / 2, Math.Min(sO.Y, sFar.Y) - n.PrimeraFilaCortaCm - n.PasoFilaCm * j), k.Intent(sZ0), k.Intent(c, PointIntentEnum.kCenterPointIntent),
                    DimensionTypeEnum.kHorizontalDimensionType, zs[j], "taladros ala vertical (situación Z)", "R-L3 situación desde el canto de referencia", N129);
            }
        var v0 = CircleAt(cl, M(side, 0, ysV[^1], zs[^1]), p.DTaladro);
        if (v0 != null)
            k.Leader("T2", "lateral", v0, v0.Cx + 1.2, Math.Max(sO.Y, sFar.Y) + 0.6, $"{DrawingKit.Veces(p.YsVertical.Length * zs.Count)}Ø{p.DTaladro:0.#} pasante", p.DTaladro,
                "taladros del ala vertical", "R-L4 nota de taladros iguales", N129);

        k.NotaGeneral(s, id);
        k.RugosidadGeneral(21.5, 5.6, Opciones.Perfil.RugosidadGeneralRa);
        return k;
    }
}

public sealed class FamiliaEscuadra : IFamilia
{
    public string Codigo => "ESC"; public string Carpeta => "escuadras"; public string Nombre => "Escuadra en L";
    public object Sample(Random rnd) => Escuadra.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var ep = (EscuadraParams)p;
        var part = Escuadra.BuildPart(app, ep, ipt, log);
        return (part, EscuadraDrawing.Build(app, part, ep, id, log));
    }
}
