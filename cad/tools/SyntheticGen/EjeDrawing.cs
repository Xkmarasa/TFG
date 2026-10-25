using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Plano de fabricación de un EJE ESCALONADO acotado con reglas explícitas (criterios en docs/criterios_acotacion_sinteticos.md):
///  R-E1 Vista principal: alzado longitudinal con el eje horizontal (UNE-EN ISO 128-3, posición de mecanizado en torno).
///  R-E2 Diámetros acotados en la vista longitudinal con símbolo Ø (UNE-EN ISO 129-1).
///  R-E3 Longitudes en paralelo desde la cara de referencia izquierda (sin cadenas cerradas; ISO 129-1).
///  R-E4 Chaflanes por nota "c×45°"; R-E5 radios de acuerdo acotados con R.
///  R-E6 Chavetero: largo y situación en la vista principal; ancho y profundidad (d − t1) en el corte A-A.
///  R-E7 Ajuste ISO (h6) en el tramo de asiento/chavetero (UNE-EN ISO 286-1); resto: tolerancia general ISO 2768-m.
///  R-E8 Extremo roscado designado por su métrica (M20-6g) en lugar de Ø (UNE-EN ISO 6410-1).
///  R-E9 Ranura para anillo elástico: situación en la serie de longitudes, ancho m y Ø de fondo d2 (DIN 471).
/// </summary>
public static class EjeDrawing
{
    const string N129 = "UNE-EN ISO 129-1";

    public static DrawingKit Build(Application app, PartDocument part, EjeParams p, string id, Action<string> log)
    {
        var k = new DrawingKit(app, log);
        // D1 (E-047): la serie de longitudes toma su lado, fila y distancia del Colocador con la norma del perfil. Abajo
        // queda reservado para las cotas locales (ranura, chavetero) y el corte A-A, así que la serie va arriba.
        var n = Opciones.Perfil.Norma;
        k.Preparar(IntencionesFamilias.Eje(p), "alzado", n, IntencionesFamilias.OcupadosEje);
        var sheet = k.Sheet;
        int filasLong = p.Tramos.Count + (p.Ranura != null ? 1 : 0);
        bool top = p.Chavetero != null;
        var reservaSerie = n.PrimeraFilaCm + n.PasoFilaCm * filasLong;   // filas de la serie + margen de una fila

        // Escala y posiciones: se busca la mayor escala normalizada que cabe con las filas de cotas.
        double s = 1, frontY = 0, topY = 0, cx = 20.5;
        var escalas = new[] { 5.0, 2.0, 1.0, 0.5, 0.2, 0.1, 0.05 };   // 1:10 y 1:20 para ejes leídos largos (E-111)
        foreach (var cand in escalas)
        {
            var w = Cm(p.Longitud) * cand; var h = Cm(p.DMax) * cand;
            var dk = top ? Cm(p.Tramos[p.Chavetero!.Tramo].D) * cand : 0;
            var total = reservaSerie + h + (top ? 2.6 + 1.6 + dk + 1.2 : 0);
            var cabe = w <= 28 && total <= 20.5;
            // Si no cabe con ninguna, la menor (antes se quedaba en 1:1 con la vista en el borde de la hoja)
            if (!cabe && cand != escalas[^1]) continue;
            if (!cabe) log($"    ⚠ el eje no cabe en la hoja ni a {DrawingKit.EscalaTexto(cand)}");
            s = cand;
            frontY = 27.6 - reservaSerie - h / 2;
            topY = frontY - h / 2 - 3.2 - 1.6 - dk / 2;   // centro del corte A-A
            break;
        }

        var tg = app.TransientGeometry;
        var front = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(cx, frontY), s,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);

        // ── Vista principal ────────────────────────────────────────────────
        var cs = k.Curves(front);
        var verts = cs.Where(c => c.IsVertical()).ToList();
        var x0 = verts.Min(c => c.X1);
        double SX(double xmm) => x0 + Cm(xmm) * s;
        var endLeft = verts.Where(c => Math.Abs(c.X1 - x0) < 1e-3).OrderByDescending(c => c.Length).First();
        var yc = (endLeft.Y1 + endLeft.Y2) / 2;
        double SY(double ymm) => yc + Cm(ymm) * s;

        Seg VertAt(double xmm)
        {
            var x = SX(xmm);
            if (verts.Where(c => Math.Abs(c.X1 - x) < 2e-3).OrderByDescending(c => c.Length).FirstOrDefault() is Seg a) return a;
            // Pieza leída: la longitud leída va redondeada a 0,01 mm (en piezas en pulgadas, 1,5875 → 1,59) y, a escala 5:1,
            // la arista queda fuera de la tolerancia de 2e-3 cm (E-112, remache de Precious Plastic). Se toma la más cercana
            // si está a menos de 0,1 mm reales.
            var cerca = verts.OrderBy(c => Math.Abs(c.X1 - x)).ThenByDescending(c => c.Length).FirstOrDefault();
            if (cerca != null && Math.Abs(cerca.X1 - x) <= Cm(0.1) * s + 2e-3) return cerca;
            throw new InvalidOperationException($"no hay arista vertical en x = {xmm} mm" + (cerca != null ? $" (la más cercana, a {Math.Abs(cerca.X1 - x) / s * 10:0.###} mm)" : ""));
        }

        // R-E3: longitudes en paralelo desde la cara izquierda (x=0). Lado y fila de cada una: los del Colocador (por encima
        // de la vista, la menor más cerca).
        var baseI = k.Intent(endLeft);
        var targets = Enumerable.Range(1, p.Tramos.Count).Select(i => p.X0(i)).ToList(); // hombros + extremo derecho
        if (p.Ranura is { } rg) targets = targets.Append(rg.X).OrderBy(x => x).ToList();
        var yTop = SY(p.DMax / 2);
        for (var i = 0; i < targets.Count; i++)
        {
            var xt = targets[i];
            var dist = k.Intencion($"L{i + 1}")?.DistanciaCm is double d and > 0 ? d : n.PrimeraFilaCm + n.PasoFilaCm * i;
            var ty = yTop + dist;
            k.Linear($"L{i + 1}", "alzado", k.P((SX(0) + SX(xt)) / 2, ty), baseI, k.Intent(VertAt(xt)),
                DimensionTypeEnum.kHorizontalDimensionType, xt,
                i == targets.Count - 1 ? "longitud total" : p.Ranura != null && Math.Abs(xt - p.Ranura.X) < 1e-6 ? "ranura DIN 471 (situación)" : $"hombro en x={xt}",
                "R-E3 cotas en paralelo desde la cara de referencia izquierda", N129);
        }

        // Posición del símbolo de rugosidad del asiento: lejos de la cota Ø y, si hay chavetero, fuera de su zona.
        double SimboloX(int i, double xa, double xb, double xm)
        {
            if (p.Chavetero is { } c && c.Tramo == i)
            {
                var xc = p.CentroChavetero(c); var xl = SX(xc - c.Largo / 2); var xr = SX(xc + c.Largo / 2);
                return xm < (xa + xb) / 2 ? (xr + xb) / 2 : (xa + xl) / 2;
            }
            return xm + (xb - xa) * 0.25;
        }

        // R-E2 / R-E7: diámetro de cada tramo (siluetas superior/inferior).
        var hors = cs.Where(c => c.IsHorizontal()).ToList();
        for (var i = 0; i < p.Tramos.Count; i++)
        {
            var t = p.Tramos[i]; var xa = SX(p.X0(i)); var xb = SX(p.X0(i + 1));
            Seg? Sil(double ymm) => hors.Where(c => Math.Abs(c.Y1 - SY(ymm)) < 2e-3 && c.MaxX > xa + 1e-3 && c.MinX < xb - 1e-3)
                                        .OrderByDescending(c => c.Length).FirstOrDefault();
            var up = Sil(t.D / 2); var dn = Sil(-t.D / 2);
            if (up == null || dn == null) { log($"    ✗ D{i + 1}: siluetas no encontradas"); continue; }
            // Tramo con chavetero: su Ø (y el ajuste) se acota en el corte A-A, donde se ve como circunferencia.
            // En la vista principal ese tramo ya concentra la línea de corte, su etiqueta y las cotas del chavetero
            // (especificación §46: ante un conflicto, cambiar de vista antes que apretar anotaciones).
            if (p.Chavetero?.Tramo == i) continue;
            var xm = (xa + xb) / 2; // línea de cota en el centro del tramo (las líneas auxiliares se prolongan si hace falta)
            if (p.Ranura is { } rgk && rgk.Tramo == i)
            {
                var g0 = SX(rgk.X); var g1 = SX(rgk.X + rgk.M);
                xm = (g0 - xa) > (xb - g1) ? Math.Min((xa + g0) / 2, g0 - 1.6) : Math.Max((g1 + xb) / 2, g1 + 1.6);
            }
            if (p.Chavetero is { } chk && chk.Tramo == i)
            {
                // Con chavetero, el centro lo ocupa la línea de corte A-A: la cota va al hueco libre mayor del tramo.
                var xcK = p.CentroChavetero(chk); var xLk = SX(xcK - chk.Largo / 2); var xRk = SX(xcK + chk.Largo / 2);
                // Hueco izquierdo salvo que no quepa: la etiqueta de la línea de corte queda a su derecha.
                xm = (xLk - xa) >= 0.5 ? (xa + xLk) / 2 : (xRk + xb) / 2;
            }
            // Asiento con ajuste en un extremo y demasiado corto para el texto «Øx h6 (+0/−0,0xx)»: la cota va FUERA,
            // junto a la cara extrema (especificación §23: exterior cuando el interior no deja leerla).
            var fuera = false;
            if (i == p.TramoAjuste && (xb - xa) < 3.6 && (i == 0 || i == p.Tramos.Count - 1))
            {
                xm = i == 0 ? xa - 1.6 : xb + 1.6;
                fuera = true;
            }
            var roscado = p.Rosca != null && i == p.Tramos.Count - 1;
            var dim = k.Linear($"D{i + 1}", "alzado", k.P(xm, yc), k.Intent(up), k.Intent(dn),
                DimensionTypeEnum.kVerticalDimensionType, t.D, roscado ? $"tramo {i + 1} roscado {p.Rosca}" : $"tramo {i + 1} (cilindro Ø{t.D})",
                roscado ? "R-E8 rosca exterior designada por su métrica" : "R-E2 diámetro en vista longitudinal con símbolo Ø",
                roscado ? "UNE-EN ISO 6410-1" : N129, roscado ? "M" : "Ø");
            if (dim != null && roscado) { try { dim.Text.FormattedText = "M<DimensionValue/>-6g"; } catch { } }
            if (i == p.TramoAjuste && p.Chavetero?.Tramo != i)   // con chavetero, se indica en el corte A-A
                k.Rugosidad($"S{i + 1}", "alzado", dn, fuera ? (xa + xb) / 2 : SimboloX(i, xa, xb, xm), 0, 0.8, $"asiento h6 del tramo {i + 1}", "R-G2 Ra 0,8 en superficies de ajuste de eje (rectificado)", sobreSuperficie: true);
            if (dim != null && i == p.TramoAjuste)
            {
                try { k.FitOnly(dim, "h6"); }
                catch (Exception ex) { log($"    ✗ ajuste h6: {ex.Message}"); }
            }
        }

        // R-E4: chaflanes en los extremos (línea inclinada junto a x=0 y x=L, lado superior).
        var diag = cs.Where(c => c.Kind == "line" && !c.IsVertical() && !c.IsHorizontal()).ToList();
        Seg? Chaf(double xmm) => diag.Where(c => Math.Abs((c.MinX + c.MaxX) / 2 - SX(xmm)) < Cm(p.Chaflan) * s + 1e-3 && c.MaxY > yc)
                                    .OrderByDescending(c => c.MaxY).FirstOrDefault();
        var txt = $"{p.Chaflan:0.#}×45°";
        // Si la cota Ø de un asiento corto va fuera junto a esa cara extrema, la nota del chaflán se aparta más.
        bool FueraEn(int i) => i == p.TramoAjuste && SX(p.X0(i + 1)) - SX(p.X0(i)) < 3.6;
        var dxL = FueraEn(0) ? 2.4 : 0; var dxR = FueraEn(p.Tramos.Count - 1) ? 2.4 : 0;
        if (Chaf(0) is { } cl) k.Leader("C1", "alzado", cl, SX(0) - 1.2 - dxL, SY(p.Tramos[0].D / 2) + 0.6 + dxL / 2, txt, p.Chaflan, "chaflán extremo izquierdo", "R-E4 chaflán por nota c×45°", N129);
        if (Chaf(p.Longitud) is { } cr) k.Leader("C2", "alzado", cr, SX(p.Longitud) + 1.2 + dxR, SY(p.Tramos[^1].D / 2) + 0.6 + dxR / 2, txt, p.Chaflan, "chaflán extremo derecho", "R-E4 chaflán por nota c×45°", N129);

        // R-E5: radios de acuerdo (arcos por encima del eje).
        var arcs = cs.Where(c => c.Kind == "arc" && Math.Abs(c.R - Cm(p.Redondeo) * s) < 2e-3 && c.Cy > yc).OrderBy(c => c.Cx).ToList();
        for (var i = 0; i < arcs.Count; i++)
            k.Radius($"R{i + 1}", "alzado", k.P(arcs[i].Cx + 0.9, arcs[i].Cy + 0.9), arcs[i], p.Redondeo,
                $"redondeo del escalón {i + 1}", "R-E5 radio de acuerdo con R", N129);

        // ── Ranura DIN 471: ancho m y Ø de fondo d2 ──
        if (p.Ranura is { } rn)
        {
            var gx0 = SX(rn.X); var gx1 = SX(rn.X + rn.M);
            var gL = verts.Where(c => Math.Abs(c.X1 - gx0) < 2e-3).OrderByDescending(c => c.MaxY).FirstOrDefault();
            var gR = verts.Where(c => Math.Abs(c.X1 - gx1) < 2e-3).OrderByDescending(c => c.MaxY).FirstOrDefault();
            var fUp = hors.Where(c => Math.Abs(c.Y1 - SY(rn.D2 / 2)) < 2e-3 && c.MinX >= gx0 - 2e-3 && c.MaxX <= gx1 + 2e-3).FirstOrDefault();
            var fDn = hors.Where(c => Math.Abs(c.Y1 - SY(-rn.D2 / 2)) < 2e-3 && c.MinX >= gx0 - 2e-3 && c.MaxX <= gx1 + 2e-3).FirstOrDefault();
            var yG = SY(-p.DMax / 2) - 1.0 - (p.Chavetero != null ? 1.6 : 0);
            if (gL != null && gR != null)
                k.Linear("G1", "alzado", k.P((gx0 + gx1) / 2, yG), k.Intent(gL), k.Intent(gR), DimensionTypeEnum.kHorizontalDimensionType,
                    rn.M, "ranura DIN 471 (ancho m)", "R-E9 ranura para anillo: ancho", "DIN 471");
            else log("    ✗ G1: flancos de la ranura no encontrados");
            if (fUp != null && fDn != null)
                k.Linear("G2", "alzado", k.P((gx0 - SX(p.X0(rn.Tramo))) > (SX(p.X0(rn.Tramo + 1)) - gx1) ? gx0 - 0.6 : gx1 + 0.6, yc), k.Intent(fUp), k.Intent(fDn), DimensionTypeEnum.kVerticalDimensionType,
                    rn.D2, "ranura DIN 471 (Ø de fondo d2)", "R-E9 ranura para anillo: Ø de fondo", "DIN 471", "Ø");
            else log("    ✗ G2: fondo de la ranura no encontrado");
        }

        // ── Chavetero: largo y situación en la vista principal + corte A-A (ancho y d−t1) ──
        if (p.Chavetero is { } ch)
        {
            var r = p.Tramos[ch.Tramo].D / 2;
            var xc = p.CentroChavetero(ch);
            var xL = SX(xc - ch.Largo / 2); var xR = SX(xc + ch.Largo / 2);
            // En alzado, los extremos del chavetero son curvas que acaban en la silueta superior del tramo.
            GeometryIntent? Extremo(double xs)
            {
                foreach (var c in cs.Where(c => c.Kind is "other" or "arc"))
                {
                    if (Math.Abs(c.X1 - xs) < 2e-3 && Math.Abs(c.Y1 - SY(r)) < 2e-3) return k.Intent(c, PointIntentEnum.kStartPointIntent);
                    if (Math.Abs(c.X2 - xs) < 2e-3 && Math.Abs(c.Y2 - SY(r)) < 2e-3) return k.Intent(c, PointIntentEnum.kEndPointIntent);
                }
                return null;
            }
            var iL = Extremo(xL); var iR = Extremo(xR);
            var yBot = SY(-p.DMax / 2);
            if (iL != null && iR != null)
            {
                k.Linear("K1", "alzado", k.P((xL + xR) / 2, yBot - 1.6), iL, iR, DimensionTypeEnum.kHorizontalDimensionType,
                    ch.Largo, "chavetero (longitud)", "R-E6 chavetero: longitud en la vista principal", N129);
                k.Linear("K2", "alzado", k.P((SX(0) + xL) / 2, yBot - 2.4), baseI, Extremo(xL)!, DimensionTypeEnum.kHorizontalDimensionType,
                    xc - ch.Largo / 2, "chavetero (situación)", "R-E6 situación desde la cara de referencia", N129);
            }
            else log($"    ✗ chavetero en alzado: extremos no encontrados ({iL != null}/{iR != null})");

            // Corte A-A por el centro del chavetero, bajo la vista principal.
            // Los extremos de la línea de corte salen por fuera de las series de cotas (arriba, la de longitudes; abajo, las del
            // chavetero): las etiquetas «A / …» que Inventor escribe junto a cada extremo quedaban atravesadas por sus líneas (R-G3).
            var sec = k.Section(front, k.P(SX(xc), yTop + n.PrimeraFilaCm + n.PasoFilaCm * (targets.Count - 1) + 0.9), k.P(SX(xc), yBot - 3.4), k.P(SX(xc), topY), "A");
            if (sec != null)
            {
                var sc = k.Curves(sec);
                var outer = sc.Where(c => c.Kind is "arc" or "circle" && Math.Abs(c.R - Cm(r) * s) < 2e-3).OrderByDescending(c => c.R).FirstOrDefault();
                var bLine = sc.Where(c => c.IsHorizontal() && Math.Abs(c.Length - Cm(ch.B) * s) < 2e-3).FirstOrDefault();
                var sides = sc.Where(c => c.IsVertical() && c.Length < Cm(ch.T1 + 0.5) * s + 1e-3 && c.Length > 1e-3).OrderBy(c => c.X1).ToList();
                if (outer != null && bLine != null && sides.Count >= 2)
                {
                    var arriba = bLine.Y1 > outer.Cy; // el chavetero está en la parte superior del corte
                    k.Linear("K3", "corte A-A", k.P((sides[0].X1 + sides[^1].X1) / 2, (arriba ? outer.Cy + outer.R : outer.Cy - outer.R) + (arriba ? 0.9 : -0.9)),
                        k.Intent(sides[0]), k.Intent(sides[^1]), DimensionTypeEnum.kHorizontalDimensionType, ch.B,
                        $"chavetero (ancho, chaveta {ch.B}×{ch.T1})", "R-E6 ancho del chavetero en el corte", "DIN 6885-1 / UNE 17102-1");
                    // Ø del tramo (con h6 si es el asiento) en el corte, texto abajo a la izquierda.
                    var a225 = 225 * Math.PI / 180;
                    var dimK = k.Diameter($"D{ch.Tramo + 1}", "corte A-A", k.P(outer.Cx + (outer.R + 2.6) * Math.Cos(a225), outer.Cy + (outer.R + 2.6) * Math.Sin(a225)),
                        outer, 2 * r, $"tramo {ch.Tramo + 1} (cilindro Ø{2 * r}, con chavetero)", "R-E2b Ø del tramo con chavetero en el corte A-A (vista circular)", N129);
                    if (dimK != null && p.TramoAjuste == ch.Tramo) { try { k.FitOnly(dimK, "h6"); } catch (Exception ex) { log($"    ✗ ajuste h6: {ex.Message}"); } }
                    if (p.TramoAjuste == ch.Tramo)
                        k.Rugosidad($"S{ch.Tramo + 1}", "corte A-A", outer, outer.Cx - outer.R - 2.4, outer.Cy + 0.3, 0.8,
                            $"asiento h6 del tramo {ch.Tramo + 1}", "R-G2 Ra 0,8 en superficies de ajuste de eje (rectificado), indicada en el corte");
                    k.Linear("K4", "corte A-A", k.P(outer.Cx + outer.R + 1.0, outer.Cy), k.Intent(bLine),
                        k.Intent(outer, arriba ? PointIntentEnum.kCircularBottomPointIntent : PointIntentEnum.kCircularTopPointIntent),
                        DimensionTypeEnum.kVerticalDimensionType, 2 * r - ch.T1, $"chavetero (profundidad: d − t1, t1 = {ch.T1})",
                        "R-E6 profundidad del chavetero como d − t1 en el corte", "DIN 6885-1 / UNE 17102-1");
                }
                else log($"    ✗ corte A-A: curvas no encontradas (exterior {outer != null}, fondo {bLine != null}, laterales {sides.Count})");
            }
        }

        // Notas generales (esquina inferior izquierda, fuera del cajetín).
        k.NotaGeneral(s, id);
        k.RugosidadGeneral(21.5, 5.6, Opciones.Perfil.RugosidadGeneralRa);
        return k;
    }
}
