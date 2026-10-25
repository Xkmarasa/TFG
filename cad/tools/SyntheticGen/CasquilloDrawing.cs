using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Plano de CASQUILLO con valona (criterios en docs/criterios_acotacion_sinteticos.md):
///  R-C1 Vista frontal (circular) + corte longitudinal A-A, donde se acota toda la pieza.
///  R-C2 Diámetros exterior, interior (H7) y de valona con Ø en el corte.
///  R-C3 Longitud total y espesor de valona desde la cara de la valona (referencia).
///  R-C4 Chaflanes por nota.
///  R-C5 Taladro de engrase: Ø y situación de su eje desde la cara de referencia.
/// </summary>
public static class CasquilloDrawing
{
    const string N129 = "UNE-EN ISO 129-1";

    public static DrawingKit Build(Application app, PartDocument part, CasquilloParams p, string id, Action<string> log)
    {
        var k = new DrawingKit(app, log);
        // D1 (E-047): filas desde el perfil de estilo; el lado de cada cota lo fija la composición de la familia, salvo
        // el de la serie de longitudes del corte (arriba o debajo), que puede pedirlo el perfil (V3, E-098). Debajo, sus
        // auxiliares salen de la pared de abajo, el símbolo del agujero pasa arriba y la etiqueta «A-A» baja por debajo
        // de la serie. Con taladro de engrase se queda arriba: su situación se acota desde el eje del taladro, que está en
        // la pared de arriba, y encima del corte está la vista superior.
        var n = Opciones.Perfil.Norma;
        var ladoL = p.DEngrase != null ? Lado.Arriba : Opciones.Perfil.LadoSerie(true, Lado.Arriba);
        var lado = ladoL == Lado.Abajo ? -1 : 1;   // pared de la que salen las auxiliares de la serie (modelo: +r arriba)
        var intents = IntencionesFamilias.Casquillo(p);
        k.Preparar(intents, intents.Any(i => i.VistasPermitidas[0] == "superior") ? "superior" : "frontal");
        var sheet = k.Sheet; var tg = app.TransientGeometry;

        double s = 1;
        foreach (var cand in new[] { 5.0, 2.0, 1.0, 0.5, 0.2, 0.1, 0.05 })   // 1:5, 1:10 y 1:20 para tubos largos leídos (E-052, E-111)
        {
            s = cand;
            var w = p.DEngrase != null ? Cm(p.L) * cand + 9 : Cm(p.DMax) * cand + 5 + Cm(p.L) * cand + 5;
            var h = p.DEngrase != null ? 2 * Cm(p.DMax) * cand + 8 : Cm(p.DMax) * cand + 6;
            if (w <= 32 && h <= (p.DEngrase != null ? 21 : 20)) break;
        }
        var r = Cm(p.DMax / 2) * s;
        DrawingView baseV; DrawingView? sec;
        if (p.DEngrase == null)
        {
            // Sin engrase: vista frontal (circular) + corte longitudinal a su derecha.
            var ex = 5 + Cm(p.DMax) * s / 2; var cy = 16.5;
            baseV = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(ex, cy), s,
                ViewOrientationTypeEnum.kRightViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
            sec = k.Section(baseV, tg.CreatePoint2d(baseV.Center.X, cy + r + 0.6), tg.CreatePoint2d(baseV.Center.X, cy - r - 0.6),
                tg.CreatePoint2d(ex + r + 5 + Cm(p.L) * s / 2, cy), "A");
        }
        else
        {
            // Con engrase: vista SUPERIOR como base, porque en ella el taladro radial se ve como circunferencia
            // (especificación §7). El corte longitudinal A-A va debajo.
            var cx = 6 + Cm(p.L) * s / 2; var cyT = 26.0 - r - 1.5;
            baseV = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(cx, cyT), s,
                ViewOrientationTypeEnum.kTopViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
            var hw = baseV.Width / 2;
            sec = k.Section(baseV, tg.CreatePoint2d(baseV.Center.X - hw - 0.6, baseV.Center.Y), tg.CreatePoint2d(baseV.Center.X + hw + 0.6, baseV.Center.Y),
                tg.CreatePoint2d(baseV.Center.X, cyT - 2 * r - 4.2), "A");
        }
        if (sec == null) throw new InvalidOperationException("No se pudo crear el corte longitudinal");

        var cs = k.Curves(sec);
        // En el corte, el plano de corte contiene el eje X; se detecta si es el plano z=0 (Y vertical) o y=0 (Z vertical).
        Point2d M(double x, double rr) => sec.ModelToSheetSpace(tg.CreatePoint(Cm(x), Cm(rr), 0));
        Seg? LineThrough(Point2d a, Point2d b)
        {
            bool On(Seg c, Point2d q)
            {
                var dx = c.X2 - c.X1; var dy = c.Y2 - c.Y1; var len = Math.Sqrt(dx * dx + dy * dy);
                return len > 1e-6 && Math.Abs((q.X - c.X1) * dy - (q.Y - c.Y1) * dx) / len < 2e-3
                       && q.X >= Math.Min(c.X1, c.X2) - 2e-3 && q.X <= Math.Max(c.X1, c.X2) + 2e-3
                       && q.Y >= Math.Min(c.Y1, c.Y2) - 2e-3 && q.Y <= Math.Max(c.Y1, c.Y2) + 2e-3;
            }
            return cs.Where(c => c.Kind == "line" && On(c, a) && On(c, b)).OrderByDescending(c => c.Length).FirstOrDefault();
        }
        // Comprobación del plano: la línea exterior superior debe existir en z=0; si no, se usa y=0 (Z vertical).
        var ro = p.De / 2; var ri = p.Di / 2; var rv = (p.Dv ?? p.De) / 2; var tv = p.Tv ?? 0;
        var xMid = tv + (p.L - tv) * 0.2;   // lejos del taladro de engrase (que va hacia la mitad)
        if (LineThrough(M(xMid, ro), M(xMid + 0.5, ro)) == null)
            log("    · corte: plano z=0 no reconocido (se continúa con las curvas disponibles)");

        var lUp = LineThrough(M(xMid, ro), M(xMid + 0.5, ro)); var lDn = LineThrough(M(xMid, -ro), M(xMid + 0.5, -ro));
        var iUp = LineThrough(M(xMid, ri), M(xMid + 0.5, ri)); var iDn = LineThrough(M(xMid, -ri), M(xMid + 0.5, -ri));
        // Caras extremas: a media pared y, si ahí no hay línea (pared fina con chaflanes: la mitad cae en el chaflán, E-111),
        // en otros radios entre el agujero y el exterior, hasta dar con la parte plana de la cara.
        Seg? CaraExtrema(double x, double rExt)
        {
            var r0 = (ri + rExt) / 2;
            if (LineThrough(M(x, lado * r0), M(x, lado * (r0 + 0.3))) is Seg s0) return s0;
            for (var i = 1; i <= 9; i++)
            {
                var r = ri + (rExt - ri) * i / 10.0;
                if (LineThrough(M(x, lado * r), M(x, lado * (r + 0.05))) is Seg s) return s;
            }
            return null;
        }
        var f0 = CaraExtrema(0, rv);
        var fL = CaraExtrema(p.L, ro);
        var o = M(0, 0); var far = M(p.L, rv);
        var yTop = Math.Max(M(0, rv).Y, M(0, -rv).Y); var yBot = Math.Min(M(0, rv).Y, M(0, -rv).Y);
        var dirX = Math.Sign(M(p.L, 0).X - o.X);
        double Fila(double d) => ladoL == Lado.Abajo ? yBot - d : yTop + d;   // serie de longitudes

        if (f0 != null && fL != null)
            k.Linear("C1", "corte A-A", k.P((o.X + M(p.L, 0).X) / 2, Fila(n.PrimeraFilaCortaCm + n.PasoFilaCm + (p.DEngrase != null ? n.PasoFilaCm : 0))), k.Intent(f0), k.Intent(fL), DimensionTypeEnum.kHorizontalDimensionType,
                p.L, "longitud total", "R-C3 longitud desde la cara de la valona", N129);
        else log($"    ✗ C1: caras extremas no encontradas ({f0 != null}/{fL != null})");
        // Serie debajo (V3, E-098): la etiqueta «A-A» baja por debajo de su última fila y de la prolongación de las auxiliares.
        if (ladoL == Lado.Abajo)
            k.BajarEtiqueta(sec, Fila(n.PrimeraFilaCortaCm + n.PasoFilaCm + (p.DEngrase != null ? n.PasoFilaCm : 0)) - Planos.Geometria.FormaCota.ProlongacionAuxiliarCm);
        if (lUp != null && lDn != null)
            k.Linear("C2", "corte A-A", k.P(M(tv + (p.L - tv) * 0.2, 0).X, o.Y), k.Intent(lUp), k.Intent(lDn), DimensionTypeEnum.kVerticalDimensionType,
                p.De, "diámetro exterior", "R-C2 Ø exterior en el corte", N129, "Ø");
        else log("    ✗ C2: generatrices exteriores no encontradas");
        if (iUp != null && iDn != null)
        {
            var dimI = k.Linear("C3", "corte A-A", k.P(M(tv + (p.L - tv) * 0.8, 0).X, o.Y), k.Intent(iUp), k.Intent(iDn), DimensionTypeEnum.kVerticalDimensionType,
                p.Di, p.SinAjuste ? "agujero" : "agujero (ajuste)", p.SinAjuste ? "R-C2 Ø interior en el corte" : "R-C2 Ø interior con ajuste H7",
                p.SinAjuste ? N129 : "UNE-EN ISO 286-1", "Ø");
            // El ajuste y su rugosidad solo si se conocen (un casquillo leído de un modelo no los trae, E-052).
            if (dimI != null && !p.SinAjuste) { try { dimI.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, "H7", ""); dimI.TolerancePrecision = 3; } catch (Exception e) { log($"    ✗ H7: {e.Message}"); } }
            // Del lado contrario a la serie de longitudes (debajo en v1.0).
            if (!p.SinAjuste) k.Rugosidad("S1", "corte A-A", lado > 0 ? iDn : iUp, M(tv + (p.L - tv) * 0.55, 0).X,
                (M(0, -lado * ri).Y + M(0, -lado * ro).Y) / 2 - lado * 1.6 * Math.Sign(M(0, ri).Y - M(0, -ri).Y), 0.8,
                "agujero H7 (superficie de deslizamiento)", "R-G2 Ra 0,8 en el agujero de un casquillo");
        }
        else log("    ✗ C3: generatrices interiores no encontradas");
        if (p.Dv is double && p.Tv is double)
        {
            var vUp = LineThrough(M(tv / 2, rv), M(tv / 2 + 0.1, rv)); var vDn = LineThrough(M(tv / 2, -rv), M(tv / 2 + 0.1, -rv));
            var fv = LineThrough(M(tv, lado * (ro + rv) / 2), M(tv, lado * ((ro + rv) / 2 + 0.2)));
            if (vUp != null && vDn != null)
                k.Linear("C4", "corte A-A", k.P(o.X - dirX * n.PrimeraFilaCm, o.Y), k.Intent(vUp), k.Intent(vDn), DimensionTypeEnum.kVerticalDimensionType,
                    rv * 2, "diámetro de la valona", "R-C2 Ø de valona en el corte", N129, "Ø");
            if (f0 != null && fv != null)
                k.Linear("C5", "corte A-A", k.P((o.X + M(tv, 0).X) / 2, Fila(n.PrimeraFilaCortaCm)), k.Intent(f0), k.Intent(fv), DimensionTypeEnum.kHorizontalDimensionType,
                    tv, "espesor de la valona", "R-C3 espesor de valona desde la cara de referencia", N129);
            else log("    ✗ C5: caras de la valona no encontradas");
        }
        // Chaflán exterior (extremo x = L, arriba).
        var chaf = cs.Where(c => c.Kind == "line" && !c.IsHorizontal() && !c.IsVertical()
                                 && Math.Abs((c.X1 + c.X2) / 2 - M(p.L - p.Chaflan / 2, 0).X) < Cm(p.Chaflan) * s + 2e-3).OrderByDescending(c => c.MaxY).FirstOrDefault();
        if (chaf != null)
            k.Leader("C6", "corte A-A", chaf, chaf.MaxX + dirX * 0.8, yTop + 3.4, $"{p.Chaflan:0.#}×45° (ext. e int.)", p.Chaflan,
                "chaflanes", "R-C4 chaflanes por nota", N129);

        // Taladro de engrase: paredes (líneas perpendiculares al eje en la pared superior) y su eje.
        if (p.DEngrase is double dE && p.XEngrase is double xE)
        {
            var yW = (ri + ro) / 2;
            var w1 = LineThrough(M(xE - dE / 2, yW), M(xE - dE / 2, yW + 0.1)); var w2 = LineThrough(M(xE + dE / 2, yW), M(xE + dE / 2, yW + 0.1));
            if (w1 != null && w2 != null)
            {
                // En la vista superior el borde del taladro radial se ve como circunferencia (curva de intersección con el
                // cilindro, que Inventor entrega como B-spline): se indica con una llamada «Ø… engrase» sobre esa curva.
                DrawingCurve? borde = null;
                foreach (Face fc in part.ComponentDefinition.SurfaceBodies[1].Faces)
                    if (fc.Geometry is Cylinder cyE && Math.Abs(cyE.Radius - Cm(dE / 2)) < 1e-6)
                    {
                        var dcs = baseV.get_DrawingCurves(fc);
                        if (dcs.Count > 0) { borde = dcs[1]; break; }
                    }
                var pRim = baseV.ModelToSheetSpace(tg.CreatePoint(Cm(xE), Cm(ro), Cm(dE / 2)));
                if (borde != null)
                    k.Leader("C7", "superior", new Seg { Curve = borde, Kind = "circle", Cx = pRim.X, Cy = pRim.Y }, pRim.X + 1.6, baseV.Top + 0.8,
                        $"Ø{dE:0.#} engrase", dE, "taladro de engrase (Ø)", "R-C5 Ø del taladro de engrase en la vista donde se ve como circunferencia (llamada)", N129);
                else log("    ✗ C7: borde del taladro de engrase no encontrado en la vista superior");
                try
                {
                    var eje = sheet.Centerlines.AddBisector(k.Intent(w1), k.Intent(w2));
                    if (f0 != null && k.Acepta("C8"))
                    {
                        var dimX = (GeneralDimension)sheet.DrawingDimensions.GeneralDimensions.AddLinear(k.P((o.X + M(xE, 0).X) / 2, Fila(1.8)), k.Intent(f0),
                            sheet.CreateGeometryIntent(eje, Type.Missing), DimensionTypeEnum.kHorizontalDimensionType);
                        k.Register(dimX, "C8", "lineal", "corte A-A", xE, "taladro de engrase (situación del eje)",
                            "R-C5 situación del eje del taladro desde la cara de referencia", N129);
                    }
                }
                catch (Exception e) { log($"    ✗ C8 eje del engrase: {e.Message}"); }
            }
            else log("    ✗ C7: paredes del taladro de engrase no encontradas");
        }

        k.NotaGeneral(s, id);
        k.RugosidadGeneral(21.5, 5.6, Opciones.Perfil.RugosidadGeneralRa);
        return k;
    }
}

public sealed class FamiliaCasquillo : IFamilia
{
    public string Codigo => "CAS"; public string Carpeta => "casquillos"; public string Nombre => "Casquillo";
    public object Sample(Random rnd) => Casquillo.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var cp = (CasquilloParams)p;
        var part = Casquillo.BuildPart(app, cp, ipt, log);
        return (part, CasquilloDrawing.Build(app, part, cp, id, log));
    }
}
