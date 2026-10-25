using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Plano de BRIDA / DISCO (criterios en docs/criterios_acotacion_sinteticos.md):
///  R-B1 Vista principal: vista frontal circular (muestra el patrón de taladros); corte A-A por el eje para espesores y agujero central.
///  R-B2 Diámetros de circunferencias en la vista circular con Ø (exterior, cubo, agujero central).
///  R-B3 Agujero central con ajuste H7 (UNE-EN ISO 286-1).
///  R-B4 Circunferencia de taladros: línea de centros + Ø primitivo; nota "N× Øa pasante, equidistantes".
///  R-B5 Espesores en la vista lateral: espesor del disco y altura total (sin cadena cerrada).
///  R-B6 Chaflán por nota c×45°.
/// </summary>
public static class BridaDrawing
{
    const string N129 = "UNE-EN ISO 129-1";

    public static DrawingKit Build(Application app, PartDocument part, BridaParams p, string id, Action<string> log)
    {
        var k = new DrawingKit(app, log);
        // D1 (E-047): filas desde el perfil de estilo; el lado de cada cota lo fija la composición de la familia, salvo
        // el de la serie de espesores (arriba o debajo del corte), que puede pedirlo el perfil (V3, E-098). Debajo, la
        // etiqueta «A-A» baja por debajo de la última fila. Los Ø del corte siguen a su izquierda: a la derecha están el
        // símbolo de rugosidad del agujero y la nota del chaflán, y con ellos ahí la reparación metía los Ø dentro del corte.
        var n = Opciones.Perfil.Norma;
        var ladoE = Opciones.Perfil.LadoSerie(true, Lado.Arriba);
        k.Preparar(IntencionesFamilias.Brida(p), "frontal");
        var sheet = k.Sheet; var tg = app.TransientGeometry;

        // Escala: vista circular (D) + lateral (altura) + huecos para cotas.
        double s = 1;
        foreach (var cand in new[] { 2.0, 1.0, 0.5, 0.2, 0.1, 0.05 })   // 1:10 y 1:20 para piezas leídas grandes (E-111)
        {
            var w = Cm(p.D) * cand + 6 + Cm(p.Altura) * cand + 4;
            var h = Cm(p.D) * cand + 5;
            if (w <= 30 && h <= 21) { s = cand; break; }
            s = cand;
        }
        var cxF = 4 + 3 + Cm(p.D) * s / 2; var cy = 16.5;
        var front = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(cxF, cy), s,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        // R-B1: corte A-A por el centro (línea vertical en la vista circular); si Inventor lo rechaza, vista lateral.
        var posLat = tg.CreatePoint2d(cxF + Cm(p.D) * s / 2 + 6 + Cm(p.Altura) * s / 2, cy);
        var rS = Cm(p.D / 2) * s;
        var side = k.Section(front, tg.CreatePoint2d(cxF, cy + rS + 0.6), tg.CreatePoint2d(cxF, cy - rS - 0.6), posLat, "A")
                   ?? sheet.DrawingViews.AddProjectedView(front, posLat, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        var enCorte = side.ViewType == DrawingViewTypeEnum.kSectionDrawingViewType;

        var cs = k.Curves(front);
        var circles = cs.Where(c => c.Kind == "circle").ToList();
        Seg? Circ(double dMm) => circles.Where(c => Math.Abs(c.R - Cm(dMm / 2) * s) < 2e-3).OrderBy(c => Math.Abs(c.Cx - front.Center.X) + Math.Abs(c.Cy - front.Center.Y)).FirstOrDefault();
        var ccx = front.Center.X; var ccy = front.Center.Y;

        // R-B2 exterior: texto arriba a la izquierda, fuera de la vista.
        var ext = Circ(p.D);
        if (ext != null && !enCorte) k.Diameter("D1", "frontal", k.P(ext.Cx - ext.R * 0.9, ext.Cy - ext.R - 1.2), ext, p.D, "diámetro exterior", "R-B2 diámetro en vista circular con Ø", N129);
        else log("    ✗ D1: circunferencia exterior no encontrada");

        // R-B2/R-B3 agujero central con H7.
        var bore = Circ(p.DAgujero);
        if (bore != null && !enCorte)
        {
            var dim = k.Diameter("D2", "frontal", k.P(bore.Cx + bore.R * 0.5, bore.Cy - bore.R - 0.3 - (p.DCubo is null ? 0 : (Cm(p.DCubo.Value / 2) * s - bore.R))), bore, p.DAgujero,
                "agujero central (ajuste)", "R-B3 agujero central con ajuste H7", "UNE-EN ISO 286-1");
            if (dim != null) { try { dim.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, "H7", ""); dim.TolerancePrecision = 3; } catch (Exception ex) { log($"    ✗ H7: {ex.Message}"); } }
        }
        else if (bore == null) log("    ✗ D2: agujero central no encontrado");

        if (p.DCubo is double dh)
        {
            var hub = Circ(dh);
            if (hub != null && !enCorte) k.Diameter("D3", "frontal", k.P(hub.Cx - hub.R * 0.7, hub.Cy - hub.R - 0.9), hub, dh, "diámetro del cubo", "R-B2 diámetro en vista circular con Ø", N129);
            else log("    ✗ D3: cubo no encontrado");
        }

        // R-B4 circunferencia de taladros (línea de centros) + Ø primitivo + nota de taladros.
        var holes = circles.Where(c => Math.Abs(c.R - Cm(p.DTaladro / 2) * s) < 2e-3).ToList();
        if (holes.Count == p.N && bore != null)
        {
            try
            {
                var ents = app.TransientObjects.CreateObjectCollection();
                foreach (var h in holes.OrderBy(h => Math.Atan2(h.Cy - ccy, h.Cx - ccx))) ents.Add(k.Intent(h, PointIntentEnum.kCenterPointIntent));
                var cl = sheet.Centerlines.AddCenteredPattern(k.Intent(bore, PointIntentEnum.kCenterPointIntent), ents, Type.Missing, Type.Missing, true);
                var rP = Cm(p.DPrimitivo / 2) * s;
                if (k.Acepta("P1"))
                {
                    var dimP = (GeneralDimension)sheet.DrawingDimensions.GeneralDimensions.AddDiameter(k.P(ccx + rP * 0.7 + 1.0, ccy + rP * 0.7 + 1.0), sheet.CreateGeometryIntent(cl, Type.Missing));
                    k.Register(dimP, "P1", "diametro", "frontal", p.DPrimitivo, "circunferencia primitiva de taladros", "R-B4 Ø primitivo sobre línea de centros", N129);
                }
            }
            catch (Exception ex)
            {
                log($"    ✗ P1 (línea de centros): {ex.Message}");
                k.Records.Add(new DimRecord("P1", "diametro", "frontal", p.DPrimitivo, null, "", "circunferencia primitiva de taladros", "R-B4", N129, false));
            }
            var h0 = holes.OrderByDescending(h => h.Cy).ThenBy(h => h.Cx).First();
            var nota = $"{p.N}× Ø{p.DTaladro:0.#} pasante" + (p.DCajeado is double dcbN ? $"\ncajeado Ø{dcbN:0.#} prof. {p.ProfCajeado:0.#} (cara plana)" : "")
                       + "\nequidistantes" + (p.AnguloInicial != 0 ? $" (a {p.AnguloInicial:0.#}° del eje horizontal)" : "");
            k.Leader("T1", "frontal", h0, ccx + 0.8, ccy + Cm(p.D / 2) * s + (p.DCajeado != null ? 2.6 : 1.8), nota, p.DTaladro,
                p.DCajeado != null ? $"taladros cajeados {p.N}×Ø{p.DTaladro}/Ø{p.DCajeado}" : $"taladros pasantes {p.N}×Ø{p.DTaladro}",
                p.DCajeado != null ? "R-B7 taladros cajeados por nota (Ø paso, Ø y profundidad de cajeado)" : "R-B4 nota de taladros repetidos N× Ø",
                p.DCajeado != null ? "DIN 974-1 / ISO 4762" : N129);
        }
        else log($"    ✗ taladros: encontrados {holes.Count} de {p.N}");

        // R-B5 vista lateral: espesor del disco y altura total.
        var sc = k.Curves(side);
        var groups = sc.Where(c => c.IsVertical()).GroupBy(c => Math.Round(c.X1, 3))
            .Select(g => new { X = g.Key, Ext = g.Max(c => c.MaxY) - g.Min(c => c.MinY), Bajo = g.OrderBy(c => c.MinY).First(), Alto = g.OrderByDescending(c => c.MaxY).First(), MinY = g.Min(c => c.MinY), MaxY = g.Max(c => c.MaxY) })
            .OrderBy(g => g.X).ToList();
        var faceD = groups.Where(g => g.Ext > Cm(p.D - 2 * p.Chaflan - 0.5) * s).ToList();   // caras del disco
        if (faceD.Count >= 2)
        {
            var hubEnd = p.DCubo is double dh2 ? groups.Where(g => Math.Abs(g.Ext - Cm(dh2) * s) < 5e-3).OrderByDescending(g => Math.Abs(g.X - faceD.Average(f => f.X))).FirstOrDefault() : null;
            // cara z=0 = la cara del disco más alejada del cubo (o la izquierda si no hay cubo)
            // Cara z=0 (la plana, con el chaflán): se localiza proyectando un punto de modelo de esa cara a la hoja.
            var xZ0 = side.ModelToSheetSpace(tg.CreatePoint(0, Cm((p.DAgujero / 2 + p.D / 2) / 2), 0)).X;
            var f0 = faceD.OrderBy(f => Math.Abs(f.X - xZ0)).First();
            var fE = faceD.Where(f => f != f0).OrderByDescending(f => Math.Abs(f.X - f0.X)).First(); // cara z=e (no la línea del chaflán)
            // El borde real de la pieza, arriba y abajo (E-101): el agujero, y los taladros si el corte pasa por ellos, parten
            // las caras, y el trozo más largo de cada una no siempre llega al borde. Con él, la serie caía dentro del agujero
            // o entre los taladros (en 29 de las 50 bridas del lote de referencia).
            var top = groups.Max(g => g.MaxY); var bottom = groups.Min(g => g.MinY);
            double FilaE(double d) => ladoE == Lado.Abajo ? bottom - d : top + d;
            // Las auxiliares salen del trozo de cara del lado de la serie: si no, cruzarían el corte.
            Seg Cara(dynamic g) => ladoE == Lado.Abajo ? g.Bajo : g.Alto;
            k.Linear("E1", "corte A-A", k.P((f0.X + fE.X) / 2, FilaE(n.PrimeraFilaCortaCm)), k.Intent(Cara(f0)), k.Intent(Cara(fE)), DimensionTypeEnum.kHorizontalDimensionType,
                p.E, "espesor del disco", "R-B5 espesor en vista lateral", N129);
            if (hubEnd != null)
                k.Linear("E2", "corte A-A", k.P((f0.X + hubEnd.X) / 2, FilaE(1.8)), k.Intent(Cara(f0)), k.Intent(Cara(hubEnd)), DimensionTypeEnum.kHorizontalDimensionType,
                    p.Altura, "altura total (disco + cubo)", "R-B5 altura total desde la misma cara de referencia", N129);
            // La auxiliar pasa 0,3 cm la línea de cota (E-094): la etiqueta va por debajo de eso.
            if (ladoE == Lado.Abajo) k.BajarEtiqueta(side, FilaE(hubEnd != null ? 1.8 : n.PrimeraFilaCortaCm) - Planos.Geometria.FormaCota.ProlongacionAuxiliarCm);

            // R-B3 en el corte: Ø del agujero central (paredes del agujero = horizontales a ±d/2) con H7.
            if (enCorte)
            {
                var cyS = (sc.Max(c => Math.Max(c.Y1, c.Y2)) + sc.Min(c => Math.Min(c.Y1, c.Y2))) / 2;
                var wall = sc.Where(c => c.IsHorizontal() && Math.Abs(Math.Abs(c.Y1 - cyS) - Cm(p.DAgujero / 2) * s) < 3e-3).ToList();
                var wUp = wall.Where(c => c.Y1 > cyS).OrderByDescending(c => c.Length).FirstOrDefault();
                var wDn = wall.Where(c => c.Y1 < cyS).OrderByDescending(c => c.Length).FirstOrDefault();
                if (wUp != null && wDn != null)
                {
                    var xOut = hubEnd != null ? hubEnd.X : fE.X;
                    var dimB = k.Linear("D2", "corte A-A", k.P(xOut > f0.X ? xOut + n.PrimeraFilaCm : sc.Min(c => Math.Min(c.X1, c.X2)) - n.PrimeraFilaCm, cyS), k.Intent(wUp), k.Intent(wDn), DimensionTypeEnum.kVerticalDimensionType,
                        p.DAgujero, "agujero central (ajuste)", "R-B3 agujero central con Ø y ajuste H7 en el corte", "UNE-EN ISO 286-1", "Ø");
                    if (dimB != null) { try { dimB.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, "H7", ""); dimB.TolerancePrecision = 3; } catch (Exception ex) { log($"    ✗ H7: {ex.Message}"); } }
                    k.Rugosidad("S1", "corte A-A", wUp, (wUp.X1 + wUp.X2) / 2 + (xOut > f0.X ? -1.4 : 1.4), wUp.Y1 + 1.2, 1.6, "agujero central H7", "R-G2 Ra 1,6 en agujeros con ajuste");
                }
                else log("    ✗ D2: paredes del agujero no encontradas en el corte");

                // R-B2b: Ø exterior y Ø del cubo en el corte, a la izquierda, en filas por magnitud (§11): el menor más cerca.
                var xMin = sc.Min(c => Math.Min(c.X1, c.X2));
                Seg? Gen(double dmm, bool arriba) => sc.Where(c => c.IsHorizontal() && Math.Abs((arriba ? c.Y1 - cyS : cyS - c.Y1) - Cm(dmm / 2) * s) < 3e-3)
                                                     .OrderByDescending(c => c.Length).FirstOrDefault();
                // Si el agujero (Ø H7) se acotó en este mismo lado (cubo a la izquierda), ocupa la primera fila: el menor, más cerca.
                var fila = (hubEnd != null ? hubEnd.X : fE.X) < f0.X ? 1 : 0;
                foreach (var (idD, dmm, feat) in new[] { ("D3", p.DCubo ?? 0, "diámetro del cubo"), ("D1", p.D, "diámetro exterior") })
                {
                    if (dmm <= 0) continue;
                    var gUp = Gen(dmm, true); var gDn = Gen(dmm, false);
                    if (gUp == null || gDn == null) { log($"    ✗ {idD}: generatrices de Ø{dmm} no encontradas en el corte"); continue; }
                    k.Linear(idD, "corte A-A", k.P(xMin - n.PrimeraFilaCm - n.PasoFilaCm * fila++, cyS), k.Intent(gUp), k.Intent(gDn), DimensionTypeEnum.kVerticalDimensionType,
                        dmm, feat, "R-B2b Ø concéntrico en el corte (en la vista circular se cruzarían)", N129, "Ø");
                }
            }

            // R-B6 chaflán: línea inclinada de la esquina exterior de la cara z=0.
            // Chaflán del lado contrario a los espesores (el inferior en v1.0): la nota va por ahí, lejos de las demás.
            var abajo = ladoE != Lado.Abajo;
            var chafs = sc.Where(c => c.Kind == "line" && !c.IsVertical() && !c.IsHorizontal() && Math.Abs((c.MinX + c.MaxX) / 2 - f0.X) < Cm(2 * p.Chaflan) * s + 1e-3);
            var chaf = abajo ? chafs.OrderBy(c => c.MinY).FirstOrDefault() : chafs.OrderByDescending(c => c.MaxY).FirstOrDefault();
            if (chaf == null) log("    ✗ C1: línea del chaflán no encontrada en el corte");
            if (chaf != null)
                k.Leader("C1", "corte A-A", chaf, chaf.MinX + (f0.X < fE.X ? -1.2 : 1.2), abajo ? chaf.MinY - 1.2 : chaf.MaxY + 1.2, $"{p.Chaflan:0.#}×45°", p.Chaflan,
                    "chaflán exterior", "R-B6 chaflán por nota c×45°", N129);

            // R-B6 chaflán de la boca del agujero (E-102, bridas leídas): línea inclinada junto a la pared del agujero. La nota
            // sale hacia fuera del corte, por el lado de la cara donde está, a la altura de la pared de arriba.
            if (p.ChaflanInterior > 0)
            {
                var ejeY = (sc.Max(c => Math.Max(c.Y1, c.Y2)) + sc.Min(c => Math.Min(c.Y1, c.Y2))) / 2;
                var rMedio = Cm(p.DAgujero / 2 + p.ChaflanInterior / 2) * s;
                var xMedio = (sc.Min(c => Math.Min(c.X1, c.X2)) + sc.Max(c => Math.Max(c.X1, c.X2))) / 2;
                var boca = sc.Where(c => c.Kind == "line" && !c.IsVertical() && !c.IsHorizontal()
                                         && Math.Abs(Math.Abs((c.Y1 + c.Y2) / 2 - ejeY) - rMedio) < Cm(p.ChaflanInterior / 2) * s + 2e-3)
                             .OrderByDescending(c => c.MaxY).FirstOrDefault();
                if (boca == null) log("    ✗ C2: línea del chaflán del agujero no encontrada en el corte");
                else
                {
                    var fuera = (boca.MinX + boca.MaxX) / 2 > xMedio ? 1.4 : -1.4;
                    k.Leader("C2", "corte A-A", boca, (fuera > 0 ? boca.MaxX : boca.MinX) + fuera, boca.MaxY + 0.9, $"{p.ChaflanInterior:0.#}×45°", p.ChaflanInterior,
                        "chaflán del agujero", "R-B6 chaflán por nota c×45°", N129);
                }
            }
        }
        else log($"    ✗ vista lateral: caras del disco no encontradas ({faceD.Count})");

        k.NotaGeneral(s, id);
        k.RugosidadGeneral(21.5, 5.6, Opciones.Perfil.RugosidadGeneralRa);
        return k;
    }
}

public sealed class FamiliaBrida : IFamilia
{
    public string Codigo => "BRI"; public string Carpeta => "bridas"; public string Nombre => "Brida o disco";
    public object Sample(Random rnd) => Brida.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var bp = (BridaParams)p;
        var part = Brida.BuildPart(app, bp, ipt, log);
        return (part, BridaDrawing.Build(app, part, bp, id, log));
    }
}
