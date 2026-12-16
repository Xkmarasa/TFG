using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Plano de PLACA — arquitectura v1.0 (acción 5): este builder ya NO decide qué acotar ni dónde. Consume:
///  1. <see cref="IntencionesPlaca.Derivar"/>    → qué hay que definir (feature, valor, prioridad, regla, vistas admisibles);
///  2. <see cref="IntencionesPlaca.PlanVistas"/> → qué vistas hacen falta (§32, derivado de las intenciones);
///  3. <see cref="AsignadorVistas"/>             → en qué vista va cada intención;
///  4. <see cref="Colocador"/>                   → lado, fila y distancia iniciales (NormaDibujo, §10–12);
/// y aquí solo se RESUELVEN las anclas sobre la geometría real de Inventor y se crean las cotas. Los conflictos que
/// queden los resuelve después el optimizador global (Pipeline.Optimizar). Criterios en docs/criterios_acotacion_sinteticos.md.
/// </summary>
public static class PlacaDrawing
{
    /// <summary>Anchos de columna de la tabla de taladros (cm): marca, X, Y, taladro.</summary>
    static readonly double[] AnchosTabla = { 1.4, 1.6, 1.6, 4.0 };
    const double MargenTabla = 1.5;   // desde el borde de la hoja: el marco está a 1 cm

    public static DrawingKit Build(Application app, PartDocument part, PlacaParams p, string id, Action<string> log, NormaDibujo? norma = null)
    {
        norma ??= Opciones.Perfil.Norma;
        var tabla = IntencionesPlaca.ConTabla(p);
        // Con tabla (arriba a la derecha), las vistas deben acabar antes de ella: hoja A3 de 42 cm, vistas desde x = 4,4.
        var anchoMax = tabla ? 42 - MargenTabla - AnchosTabla.Sum() - 0.5 - 4.4 : 30;
        // COMPOSICIÓN (§73–74): vista del espesor debajo de la planta (habitual) o a su derecha. Se evalúan las dos y se
        // elige la que permite la escala normalizada MAYOR; a igual escala, debajo. Con corte A-A (cajera), siempre debajo.
        (List<DimensionIntent> I, List<VistaPlan> P, (double Arriba, double Abajo, double Izquierda, double Derecha) R, double S) Componer(bool derecha)
        {
            var i0 = IntencionesPlaca.Derivar(p, derecha); var p0 = IntencionesPlaca.PlanVistas(i0, derecha);
            AsignadorVistas.Asignar(i0, p0); Colocador.Colocar(i0, p0, norma);
            var r0 = Colocador.Reserva(i0, IntencionesPlaca.Planta, norma);
            // 1:10 y 1:20 para chapas grandes leídas (E-111: una de 1205 mm salía a 1:5 y pisaba el cajetín)
            var s0 = 0.05;
            foreach (var cand in new[] { 2.0, 1.0, 0.5, 0.2, 0.1, 0.05 })
            {
                var w = derecha ? Cm(p.L) * cand + r0.Izquierda + r0.Derecha + 2.5 + Cm(p.T) * cand + 1.0 : Cm(p.L) * cand + r0.Izquierda + r0.Derecha + 0.5;
                var h = derecha ? Cm(p.W) * cand + r0.Arriba + r0.Abajo + 0.9 : Cm(p.W) * cand + r0.Arriba + 3.5 + Cm(p.T) * cand + 0.9;
                if (w <= anchoMax && h <= 21.5) { s0 = cand; break; }
            }
            return (i0, p0, r0, s0);
        }
        var debajo = Componer(false);
        var aDerecha = debajo.P.Any(v => v.EsCorte) || tabla ? debajo : Componer(true);
        var der = aDerecha.S > debajo.S;
        var (intents, plan, res, s) = der ? aDerecha : debajo;
        log($"    composición: vista lateral {(der ? "a la derecha" : "debajo")} · escala {DrawingKit.EscalaTexto(s)}" + (der ? $" (debajo sería {DrawingKit.EscalaTexto(debajo.S)})" : ""));
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Rechazada)) log($"    · {it.Id} rechazada: {it.Motivo}");

        var k = new DrawingKit(app, log) { Intenciones = intents, PlanVistas = plan };
        var sheet = k.Sheet; var tg = app.TransientGeometry;
        const string Planta = IntencionesPlaca.Planta;
        var inferior = plan.Single(v => v.Rol != Planta);

        var cx = 4.4 + res.Izquierda + Cm(p.L) * s / 2;
        var cy = 27.8 - res.Arriba - 0.2 - Cm(p.W) * s / 2;
        var front = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(cx, cy), s,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        var posInf = der ? tg.CreatePoint2d(cx + Cm(p.L) * s / 2 + res.Derecha + 2.5 + Cm(p.T) * s / 2, cy)
                         : tg.CreatePoint2d(cx, cy - Cm(p.W) * s / 2 - 3.0 - Cm(p.T) * s / 2);
        var wS = Cm(p.L) * s;
        DrawingView side = (inferior.EsCorte ? k.Section(front, tg.CreatePoint2d(cx - wS / 2 - 0.6, cy), tg.CreatePoint2d(cx + wS / 2 + 0.6, cy), posInf, "A") : null)
                           ?? sheet.DrawingViews.AddProjectedView(front, posInf, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        if (inferior.EsCorte && side.ViewType != DrawingViewTypeEnum.kSectionDrawingViewType)
        {
            // Inventor rechazó el corte: se re-asigna con el alzado (las intenciones «solo corte» pasan a su alternativa).
            log("    · corte rechazado por Inventor: se reasignan las vistas con el alzado");
            plan = new List<VistaPlan> { plan[0], new(IntencionesPlaca.Alzado, false, "corte rechazado por Inventor", new[] { Lado.Arriba }) };
            k.PlanVistas = plan;
            intents = IntencionesPlaca.Derivar(p); k.Intenciones = intents;
            AsignadorVistas.Asignar(intents, plan); Colocador.Colocar(intents, plan, norma);
        }
        var nombreInf = plan[1].Rol;
        // Esquina libre: la opuesta a los lados de las dos series (con series arriba y a la derecha, abajo a la izquierda).
        var ladoX = intents.FirstOrDefault(i => i.Grupo == "serie-x")?.Lado; var ladoY = intents.FirstOrDefault(i => i.Grupo == "serie-y")?.Lado;
        double esqY = ladoX == Lado.Abajo ? -1 : 1, esqX = ladoY == Lado.Izquierda ? -1 : 1;   // signo de ordenación: +1 = buscar el mínimo

        // ── Resolución de anclas (coordenadas de pieza → curvas de la vista) ──
        var cs = k.Curves(front);
        var verts = cs.Where(c => c.IsVertical()).ToList(); var hors = cs.Where(c => c.IsHorizontal()).ToList();
        var x0 = verts.Min(c => c.X1); var y0 = hors.Min(c => c.Y1);
        double SX(double x) => x0 + Cm(x) * s; double SY(double y) => y0 + Cm(y) * s;
        Seg VLine(double x) => verts.Where(c => Math.Abs(c.X1 - SX(x)) < 2e-3).OrderByDescending(c => c.Length).First();
        Seg HLine(double y) => hors.Where(c => Math.Abs(c.Y1 - SY(y)) < 2e-3).OrderByDescending(c => c.Length).First();
        // En roscados nativos el Ø modelado lo fija la tabla de roscas: se toma la menor circunferencia con ese centro.
        bool Roscado(double x, double y, double d) => p.Taladros == null
            ? p.Rosca != null && Math.Abs(d - p.DTaladro) < 1e-9
            : p.Taladros.Any(h => h.Rosca != null && Math.Abs(h.X - x) < 1e-6 && Math.Abs(h.Y - y) < 1e-6);
        Seg? CircleAt(double x, double y, double d)
        {
            var enCentro = cs.Where(c => c.Kind == "circle" && Math.Abs(c.Cx - SX(x)) < 2e-3 && Math.Abs(c.Cy - SY(y)) < 2e-3).ToList();
            return enCentro.FirstOrDefault(c => Math.Abs(c.R - Cm(d / 2) * s) < 2e-3) ?? (Roscado(x, y, d) ? enCentro.OrderBy(c => c.R).FirstOrDefault() : null);
        }
        var sc = k.Curves(side); var sh = sc.Where(c => c.IsHorizontal()).ToList();
        // Caras extremas del espesor: horizontales si la vista va debajo; verticales si va a la derecha.
        var caras = der ? sc.Where(c => c.IsVertical()).ToList() : sh;
        Seg? hi = der ? caras.OrderByDescending(c => c.X1).FirstOrDefault() : sh.OrderByDescending(c => c.Y1).FirstOrDefault();
        Seg? lo = der ? caras.OrderBy(c => c.X1).FirstOrDefault() : sh.OrderBy(c => c.Y1).FirstOrDefault();

        Seg Curva(Ancla a, string vista)
        {
            if (vista == Planta)
                return a.Tipo switch
                {
                    "arista_x" => VLine(a.X),
                    "arista_y" => HLine(a.Y),
                    "centro" or "circulo" => CircleAt(a.X, a.Y, a.D) ?? throw new InvalidOperationException($"taladro {a} no encontrado"),
                    "arco_esquina" => cs.Where(c => c.Kind == "arc" && Math.Abs(c.R - Cm(a.D) * s) < 2e-3).OrderBy(c => esqX * c.Cx + esqY * c.Cy).FirstOrDefault()
                                      ?? throw new InvalidOperationException("arco de esquina no encontrado"),
                    "arco_cajera" => cs.Where(c => c.Kind == "arc" && Math.Abs(c.R - Cm(a.D) * s) < 2e-3
                                                   && Math.Abs(c.Cx - SX(p.L / 2)) < Cm(p.CajeraL!.Value / 2) * s && Math.Abs(c.Cy - SY(p.W / 2)) < Cm(p.CajeraW!.Value / 2) * s)
                                     .OrderBy(c => c.Cx + c.Cy).FirstOrDefault() ?? throw new InvalidOperationException("radio de cajera no encontrado"),
                    _ => throw new InvalidOperationException($"ancla {a.Tipo} no válida en planta"),
                };
            if (hi == null || lo == null || hi == lo) throw new InvalidOperationException("aristas de la vista inferior no encontradas");
            return a.Tipo switch
            {
                "cara_superior" => hi,
                "cara_inferior" => lo,
                // Fondo de la cajera: horizontal de longitud L_cajera a la profundidad indicada desde la cara superior (o inferior).
                "fondo_cajera" => sh.Where(c => Math.Abs(c.Length - Cm(p.CajeraL!.Value) * s) < 3e-3 && Math.Abs(c.Y1 - (hi.Y1 - Cm(a.X) * s)) < 3e-3).FirstOrDefault()
                                  ?? sh.Where(c => Math.Abs(c.Y1 - (lo.Y1 + Cm(a.X) * s)) < 3e-3 && c.Length < Cm(p.L) * s - 1e-3).FirstOrDefault()
                                  ?? throw new InvalidOperationException("fondo de la cajera no encontrado en el corte"),
                _ => throw new InvalidOperationException($"ancla {a.Tipo} no válida en {vista}"),
            };
        }
        GeometryIntent Intent(Ancla a, string vista) =>
            a.Tipo == "centro" ? k.Intent(Curva(a, vista), PointIntentEnum.kCenterPointIntent) : k.Intent(Curva(a, vista));
        // Con radio de esquina el canto recto no llega a la esquina: las auxiliares de las dos series arrancarían al final de los
        // tramos rectos y se cruzarían junto a ella. Se mide desde la esquina teórica, la intersección de los cantos prolongados
        // (ISO 129-1), del lado en que va la cota. Lo mismo con entallas o esquinas recortadas (E-121): el canto queda partido
        // y su tramo más largo puede no llegar a la esquina.
        bool Es(double v, double a) => Math.Abs(v - a) < 1e-9;
        GeometryIntent IntentLineal(Ancla a, string vista, Lado? lado)
        {
            if (p.RadioEsquina is null && p.Entallas is not { Count: > 0 } || vista != Planta) return Intent(a, vista);
            if (a.Tipo == "arista_x" && (Es(a.X, 0) || Es(a.X, p.L)) && lado is Lado.Abajo or Lado.Arriba)
                return sheet.CreateGeometryIntent(VLine(a.X).Curve, HLine(lado == Lado.Abajo ? 0 : p.W).Curve);
            if (a.Tipo == "arista_y" && (Es(a.Y, 0) || Es(a.Y, p.W)) && lado is Lado.Izquierda or Lado.Derecha)
                return sheet.CreateGeometryIntent(HLine(a.Y).Curve, VLine(lado == Lado.Izquierda ? 0 : p.L).Curve);
            return Intent(a, vista);
        }

        var centrosRejilla = p.Agujeros.Select(h => (SX(h.X), SY(h.Y))).ToList();
        double anguloD1 = double.NaN;

        // ── Creación en orden de prioridad (§45, §81): P0 primero ──
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Aceptada).OrderBy(i => i.PrioridadColocacion).ThenBy(i => intents.IndexOf(i)))
        {
            try
            {
                var vista = it.Vista!;
                var nombreVista = vista == Planta ? "planta" : nombreInf;
                bool creada;
                switch (it.TipoFinal)
                {
                    case TipoCota.Lineal:
                    {
                        var a = Curva(it.Anclas[0], vista); var b = Curva(it.Anclas[1], vista);
                        var ia = IntentLineal(it.Anclas[0], vista, it.Lado); var ib = IntentLineal(it.Anclas[1], vista, it.Lado);
                        var horiz = it.Orientacion == Orientacion.Horizontal;
                        double Cx(Seg g) => g.Kind is "circle" or "arc" ? g.Cx : (g.X1 + g.X2) / 2;
                        double Cy(Seg g) => g.Kind is "circle" or "arc" ? g.Cy : (g.Y1 + g.Y2) / 2;
                        Point2d pt;
                        if (vista == Planta)
                        {
                            pt = it.Lado switch
                            {
                                Lado.Arriba => k.P((Cx(a) + Cx(b)) / 2, SY(p.W) + it.DistanciaCm),
                                Lado.Abajo => k.P((Cx(a) + Cx(b)) / 2, SY(0) - it.DistanciaCm),
                                Lado.Derecha => k.P(SX(p.L) + it.DistanciaCm, (Cy(a) + Cy(b)) / 2),
                                Lado.Izquierda => k.P(SX(0) - it.DistanciaCm, (Cy(a) + Cy(b)) / 2),
                                // Junto al elemento (cajera): el largo dentro del hueco, bajo su arista superior; el ancho justo
                                // FUERA de su arista derecha. Si los dos fueran dentro, sus líneas de cota se cruzarían siempre.
                                _ => horiz ? k.P((Cx(a) + Cx(b)) / 2, Math.Min(a.MaxY, b.MaxY) - it.DistanciaCm)
                                           : k.P(Math.Max(Math.Max(a.MaxX, b.MaxX), p.CajeraL is double clx ? SX(p.L / 2 + clx / 2) : double.MinValue) + norma.PasoFilaCm, (Cy(a) + Cy(b)) / 2),
                                // ↑ desde el borde REAL de la cajera: el tramo recto de su arista acaba antes por el radio de la esquina
                            };
                        }
                        else
                        {
                            var ymid = (Cy(a) + Cy(b)) / 2;
                            pt = horiz ? k.P((Cx(a) + Cx(b)) / 2, Math.Min(a.MinY, b.MinY) - 1.0)
                               : it.Lado == Lado.Derecha ? k.P(Math.Max(a.MaxX, b.MaxX) + 1.0, ymid) : k.P(Math.Min(a.MinX, b.MinX) - 1.0, ymid);
                        }
                        creada = k.Linear(it.Id, nombreVista, pt, ia, ib, horiz ? DimensionTypeEnum.kHorizontalDimensionType : DimensionTypeEnum.kVerticalDimensionType,
                            it.ValorMm, it.Feature, it.Regla, it.Norma, it.Prefijo) != null;
                        break;
                    }
                    case TipoCota.Diametro:
                    {
                        var c = Curva(it.Anclas[0], vista);
                        anguloD1 = Colocador.DireccionDespejada(c.Cx, c.Cy, centrosRejilla);
                        // El texto se CENTRA en su origen: hay que alejarlo del agujero media longitud de texto
                        // (≈2 cm con ajuste y tolerancia, ≈0,8 cm sin ella) además del margen, o arranca sobre la circunferencia.
                        var rt = c.R + 0.5 + (it.AjusteAgujero != null ? 2.1 : 0.8); var ar = anguloD1 * Math.PI / 180;
                        var dim = k.Diameter(it.Id, nombreVista, k.P(c.Cx + rt * Math.Cos(ar), c.Cy + rt * Math.Sin(ar)), c, it.ValorMm, it.Feature, it.Regla, it.Norma);
                        if (dim != null && it.AjusteAgujero != null)
                        {
                            try { dim.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, it.AjusteAgujero, ""); dim.TolerancePrecision = 3; }
                            catch (Exception ex) { log($"    ✗ {it.AjusteAgujero}: {ex.Message}"); }
                        }
                        creada = dim != null;
                        break;
                    }
                    case TipoCota.Radio:
                    {
                        var arc = Curva(it.Anclas[0], vista);
                        // Esquina: en la esquina a la que no llega ninguna serie, texto hacia fuera; cajera: texto DENTRO del hueco
                        // (espacio sin geometría), junto a su esquina inferior izquierda.
                        var pt = it.Anclas[0].Tipo == "arco_esquina" ? k.P(arc.Cx - esqX * 1.4, arc.Cy - esqY * 0.6) : k.P(arc.Cx + 1.4, arc.Cy + 0.7);
                        var dim = k.Radius(it.Id, nombreVista, pt, arc, it.ValorMm, it.Feature, it.Regla, it.Norma);
                        if (dim != null && it.Prefijo != null) { try { dim.Text.FormattedText = it.Prefijo + "<DimensionValue/>"; } catch { } }
                        creada = dim != null;
                        break;
                    }
                    case TipoCota.Nota:
                    {
                        if (it.Id.StartsWith("T") && int.TryParse(it.Id[1..], out var nNota))
                            // Notas de taladros: arriba a la derecha de la planta; en la placa general, una debajo de otra.
                            creada = k.Leader(it.Id, nombreVista, Curva(it.Anclas[0], vista), SX(p.L) + res.Derecha + 0.6, SY(p.W) + 0.8 - 1.1 * (nNota - 1),
                                it.TextoNota!, it.ValorMm, it.Feature, it.Regla, it.Norma);
                        else
                        {
                            // Alternativa de una cota sin vista admisible (p. ej. profundidad de cajera sin corte): nota bajo la planta.
                            var xl = p.L / 2 - (p.CajeraL ?? 0) / 2;
                            creada = k.Leader(it.Id, nombreVista, HLine(p.W / 2 - (p.CajeraW ?? 0) / 2), SX(xl) + 0.5, SY(0) - 0.9,
                                it.TextoNota!, it.ValorMm, it.Feature, it.Regla + " (alternativa: nota)", it.Norma);
                        }
                        break;
                    }
                    case TipoCota.Rugosidad when it.Vista == "general":
                        k.RugosidadGeneral(21.5, 5.6, Opciones.Perfil.RugosidadGeneralRa);   // estilo (perfil); la intención trae 3,2
                        creada = k.Records.Any(r => r.Id == "RG");
                        break;
                    case TipoCota.Rugosidad:
                    {
                        var c = Curva(it.Anclas[0], vista);
                        // Diagonal opuesta a la cota Ø; nunca horizontal (ahí iría una línea de corte).
                        var op = double.IsNaN(anguloD1) ? 225 : (anguloD1 + 180) % 360;
                        var a2 = op % 90 != 0 ? op : Colocador.DireccionDespejada(c.Cx, c.Cy, centrosRejilla, new[] { anguloD1, 0, 90, 180, 270 });
                        // El símbolo y su texto «Ra x» (≈1,7 × 0,8 cm, a la derecha del punto) también deben quedar en un hueco sin
                        // líneas ni otros elementos (R-G3): se prueban direcciones y distancias y se toma la primera libre, midiendo
                        // contra las cotas ya creadas, sus líneas, las líneas de centros y la geometría.
                        var med = Pipeline.MedidorActual(k);
                        (double X, double Y) Pos(double ang, double dist)
                        {
                            var ra = ang * Math.PI / 180;
                            return (c.Cx + (c.R + dist) * Math.Cos(ra) - (Math.Cos(ra) < 0 ? 1.5 : 0), c.Cy + (c.R + dist) * Math.Sin(ra) - (Math.Sin(ra) < 0 ? 0.4 : 0));
                        }
                        var cands = new[] { 1.6, 2.6, 3.6, 4.6 }.SelectMany(dist => new[] { a2, 225.0, 135, 315, 45, 180, 0, 270, 90 }.Distinct().Select(ang => Pos(ang, dist))).ToList();
                        var (sx, sy) = cands.FirstOrDefault(q => med.Libre(new Planos.Geometria.Caja(q.X - 0.5, q.X + 1.7, q.Y - 0.2, q.Y + 0.8)), cands[0]);
                        k.Rugosidad(it.Id, nombreVista, c, sx, sy, it.Ra!.Value, it.Feature, it.Regla);
                        creada = k.Records.Any(r => r.Id == it.Id && r.Ok);
                        break;
                    }
                    case TipoCota.Tabla:
                        creada = TablaTaladros(k, it, p, cs, SX, SY, x0, y0, s, CircleAt, centrosRejilla, log);
                        break;
                    case TipoCota.LineaCentros:
                    {
                        var ents = app.TransientObjects.CreateObjectCollection();
                        foreach (var a in it.Anclas) ents.Add(Intent(a, vista));
                        sheet.Centerlines.Add(ents, Type.Missing, Type.Missing, false);
                        k.Records.Add(new DimRecord(it.Id, "linea_centros", nombreVista, it.ValorMm, it.ValorMm, "", it.Feature, it.Regla, it.Norma, true,
                            SX(it.ValorMm), SY(p.W) + 0.2));
                        creada = true;
                        break;
                    }
                    default:
                        throw new InvalidOperationException($"tipo {it.TipoFinal} sin creador");
                }
                if (creada) it.Pasar(EstadoIntencion.Colocada, $"{it.TipoFinal} en «{nombreVista}», lado {it.Lado}, fila {it.Fila}");
                else it.Pasar(EstadoIntencion.Rechazada, "Inventor no pudo crear la cota (ver registro)");
            }
            catch (Exception ex)
            {
                log($"    ✗ {it.Id}: {ex.Message}");
                it.Pasar(EstadoIntencion.Rechazada, $"geometría no resuelta: {ex.Message}");
            }
        }

        k.NotaGeneral(s, id);
        return k;
    }

    /// <summary>
    /// R-P8 (E-061): marca junto a cada taladro y tabla con su posición desde la esquina inferior izquierda, medida en la
    /// propia vista (centro de la circunferencia respecto a los cantos), no copiada de los parámetros: si no coincide con
    /// la esperada, la fila queda sin validar.
    /// </summary>
    static bool TablaTaladros(DrawingKit k, DimensionIntent it, PlacaParams p, List<Seg> cs, Func<double, double> SX, Func<double, double> SY,
        double x0, double y0, double s, Func<double, double, double, Seg?> CircleAt, List<(double, double)> centros, Action<string> log)
    {
        var sheet = k.Sheet; var filas = new List<string[]>(); var todas = true;
        foreach (var (marca, h) in IntencionesPlaca.Marcas(p))
        {
            var c = CircleAt(h.X, h.Y, h.D);
            if (c == null) { log($"    ✗ {marca}: taladro no encontrado en la vista"); todas = false; continue; }
            var xm = Math.Round((c.Cx - x0) / s * 10, 3); var ym = Math.Round((c.Cy - y0) / s * 10, 3);
            var ok = Math.Abs(xm - h.X) < 0.05 && Math.Abs(ym - h.Y) < 0.05;
            todas &= ok;
            // Marca en la dirección más despejada de los otros taladros, fuera de la circunferencia.
            var ang = Colocador.DireccionDespejada(c.Cx, c.Cy, centros) * Math.PI / 180;
            double dx = Math.Cos(ang), dy = Math.Sin(ang), dist = c.R + 0.2;
            var tx = c.Cx + dist * dx - (dx < -0.3 ? 0.55 : dx < 0.3 ? 0.27 : 0);
            var ty = c.Cy + dist * dy + (dy > 0.3 ? 0.35 : dy > -0.3 ? 0.17 : 0);
            k.Note(tx, ty, marca);
            var desc = h.Rosca != null ? $"{h.Rosca}-6H pasante" : $"Ø{h.D:0.#} pasante";
            filas.Add(new[] { marca, $"{xm:0.#}", $"{ym:0.#}", desc });
            k.Records.Add(new DimRecord($"TT-{marca}", "tabla", "planta", h.X, xm, $"{marca}: X {xm:0.#} · Y {ym:0.#} · {desc}",
                $"posición del taladro {marca}", it.Regla, it.Norma, ok, tx, ty));
        }
        // Ventanas, colisos y entallas de una chapa (E-121): fila con su posición, medida en la vista por sus aristas
        // rectas (no copiada de los parámetros), y su tamaño.
        double SXmm(double mm) => x0 + mm * s / 10; double SYmm(double mm) => y0 + mm * s / 10;
        Seg? Recta(bool vertical, double pos, double a, double b) => cs.FirstOrDefault(c => c.Kind == "line"
            && (vertical ? Math.Abs(c.X1 - c.X2) < 1e-4 && Math.Abs(c.X1 - pos) < 0.02 && Math.Min(c.Y1, c.Y2) < b + 0.02 && Math.Max(c.Y1, c.Y2) > a - 0.02
                         : Math.Abs(c.Y1 - c.Y2) < 1e-4 && Math.Abs(c.Y1 - pos) < 0.02 && Math.Min(c.X1, c.X2) < b + 0.02 && Math.Max(c.X1, c.X2) > a - 0.02));
        void Fila(string marca, string desc, double xm, double ym, bool ok, double tx, double ty, string feature, double esperado)
        {
            todas &= ok;
            k.Note(tx, ty, marca);
            filas.Add(new[] { marca, $"{xm:0.#}", $"{ym:0.#}", desc });
            k.Records.Add(new DimRecord($"TT-{marca}", "tabla", "planta", esperado, xm, $"{marca}: X {xm:0.#} · Y {ym:0.#} · {desc}",
                feature, it.Regla, it.Norma, ok, tx, ty));
        }
        foreach (var (marca, v) in IntencionesPlaca.MarcasVentanas(p))
        {
            double xl = SXmm(v.X - v.W / 2), xr = SXmm(v.X + v.W / 2), yb = SYmm(v.Y - v.H / 2), yt = SYmm(v.Y + v.H / 2);
            // Las aristas rectas que tiene: las cuatro en una ventana (si el radio no las ocupa enteras) y las dos largas en un coliso.
            var horizontal = v.W >= v.H;
            Seg? i0 = v.Tipo == "coliso" && horizontal ? null : Recta(true, xl, yb, yt), d0 = v.Tipo == "coliso" && horizontal ? null : Recta(true, xr, yb, yt);
            Seg? b0 = v.Tipo == "coliso" && !horizontal ? null : Recta(false, yb, xl, xr), a0 = v.Tipo == "coliso" && !horizontal ? null : Recta(false, yt, xl, xr);
            var ok = v.Tipo == "coliso" ? (horizontal ? b0 != null && a0 != null : i0 != null && d0 != null) : i0 != null && d0 != null && b0 != null && a0 != null;
            if (!ok) log($"    ✗ {marca}: {IntencionesPlaca.Descripcion(v)} no encontrada en la vista");
            var xm = i0 != null && d0 != null ? Math.Round(((i0.X1 + d0.X1) / 2 - x0) / s * 10, 3)
                : b0 != null ? Math.Round(((Math.Min(b0.X1, b0.X2) + Math.Max(b0.X1, b0.X2)) / 2 - x0) / s * 10, 3) : v.X;
            var ym = b0 != null && a0 != null ? Math.Round(((b0.Y1 + a0.Y1) / 2 - y0) / s * 10, 3)
                : i0 != null ? Math.Round(((Math.Min(i0.Y1, i0.Y2) + Math.Max(i0.Y1, i0.Y2)) / 2 - y0) / s * 10, 3) : v.Y;
            ok &= Math.Abs(xm - v.X) < 0.05 && Math.Abs(ym - v.Y) < 0.05;
            // Marca dentro del hueco si cabe; si no, junto a su esquina superior del lado del centro de la placa, lejos del canto
            // más cercano (E-122: junto al canto, la marca caía sobre el contorno).
            var dentro = (xr - xl) > 0.9 && (yt - yb) > 0.55;
            var (tx, ty) = dentro ? ((xl + xr) / 2 - 0.27, (yb + yt) / 2 + 0.17) : (v.X > p.L / 2 ? xl - 0.1 - 0.27 * marca.Length : xr + 0.1, yt + 0.35);
            Fila(marca, IntencionesPlaca.Descripcion(v), xm, ym, ok, tx, ty, $"posición y tamaño de {(v.Tipo == "coliso" ? "el coliso" : "la ventana")} {marca}", v.X);
        }
        foreach (var (marca, e) in IntencionesPlaca.MarcasEntallas(p))
        {
            if (IntencionesPlaca.EsEsquina(e))
            {
                // Esquina recortada: sus dos paredes interiores; la posición es la de la esquina de la placa.
                bool izq = e.Canto.EndsWith("izquierda"), inf = e.Canto.Contains("inferior");
                double xv = SXmm(izq ? e.Ancho : p.L - e.Ancho), yh = SYmm(inf ? e.Fondo : p.W - e.Fondo);
                double ya = SYmm(inf ? 0 : p.W - e.Fondo), yb2 = SYmm(inf ? e.Fondo : p.W), xa = SXmm(izq ? 0 : p.L - e.Ancho), xb2 = SXmm(izq ? e.Ancho : p.L);
                var pv = Recta(true, xv, ya, yb2); var ph = Recta(false, yh, xa, xb2);
                var okE = pv != null && ph != null;
                if (!okE) log($"    ✗ {marca}: {IntencionesPlaca.Descripcion(e)} no encontrada en la vista");
                // Varias esquinas en la misma esquina de la placa (escalonada, E-122): sus marcas, una al lado de otra hacia
                // fuera, separadas por el ancho de cada texto (≈0,27 cm por carácter).
                var antes = IntencionesPlaca.MarcasEntallas(p).Where(m => m.E.Canto == e.Canto).Select(m => m.Marca).TakeWhile(m => m != marca).Sum(m => 0.27 * m.Length + 0.15);
                var txe = izq ? SXmm(0) - 0.2 - 0.27 * marca.Length - antes : SXmm(p.L) + 0.15 + antes;
                var tye = SYmm(inf ? 0 : p.W) + (inf ? -0.25 : 0.55);
                Fila(marca, IntencionesPlaca.Descripcion(e), e.X, e.Y, okE, txe, tye, $"tamaño de la esquina recortada {marca}", e.Ancho);
                continue;
            }
            // Las dos paredes laterales y el fondo; la posición es la del centro de la boca sobre el canto.
            bool alongX = e.Canto is "inferior" or "superior";
            double c = alongX ? SXmm(e.X) : SYmm(e.Y), m = e.Ancho / 2 * s / 10;
            double fondo = e.Canto switch { "inferior" => SYmm(e.Fondo), "superior" => SYmm(p.W - e.Fondo), "izquierdo" => SXmm(e.Fondo), _ => SXmm(p.L - e.Fondo) };
            double boca = e.Canto switch { "inferior" => SYmm(0), "superior" => SYmm(p.W), "izquierdo" => SXmm(0), _ => SXmm(p.L) };
            var (lo, hi) = (Math.Min(boca, fondo), Math.Max(boca, fondo));
            var l1 = Recta(alongX, c - m, lo, hi); var l2 = Recta(alongX, c + m, lo, hi); var f0 = Recta(!alongX, fondo, c - m, c + m);
            var ok = l1 != null && l2 != null && f0 != null;
            if (!ok) log($"    ✗ {marca}: {IntencionesPlaca.Descripcion(e)} no encontrada en la vista");
            var med = l1 != null && l2 != null ? Math.Round(((alongX ? l1.X1 + l2.X1 : l1.Y1 + l2.Y1) / 2 - (alongX ? x0 : y0)) / s * 10, 3) : (alongX ? e.X : e.Y);
            double xm = alongX ? med : e.X, ym = alongX ? e.Y : med;
            ok &= Math.Abs(xm - e.X) < 0.05 && Math.Abs(ym - e.Y) < 0.05;
            var (tx, ty) = e.Canto switch
            {
                "inferior" => (SXmm(e.X) - 0.27, SYmm(0) - 0.25),
                "superior" => (SXmm(e.X) - 0.27, SYmm(p.W) + 0.55),
                "izquierdo" => (SXmm(0) - 0.75, SYmm(e.Y) + 0.17),
                _ => (SXmm(p.L) + 0.15, SYmm(e.Y) + 0.17),
            };
            Fila(marca, IntencionesPlaca.Descripcion(e), xm, ym, ok, tx, ty, $"posición y tamaño de la entalla {marca}", alongX ? e.X : e.Y);
        }
        try
        {
            var titulos = new[] { "MARCA", "X", "Y", p.TieneHuecos ? "ELEMENTO" : "TALADRO" };
            var contenido = filas.SelectMany(f => f).ToArray();
            var ancho = AnchosTabla.Sum();
            var pt = k.P(sheet.Width - MargenTabla - ancho, sheet.Height - MargenTabla);
            var t = sheet.CustomTables.Add(p.TieneHuecos ? "TALADROS Y HUECOS · origen: esquina inf. izq." : "TALADROS · origen: esquina inf. izq.",
                pt, 4, filas.Count, ref titulos, contenido, AnchosTabla);
            k.Records.Add(new DimRecord(it.Id, "tabla", "planta", filas.Count, filas.Count, t.Title, it.Feature, it.Regla, it.Norma, todas,
                pt.X, pt.Y));
            // El Ø de cada grupo de taladros queda definido en la tabla (para el QA: no es una circunferencia sin cota).
            foreach (var g in p.Agujeros.GroupBy(h => (h.D, h.Rosca)))
                k.Records.Add(new DimRecord($"TT-Ø{g.Key.D:0.##}{g.Key.Rosca}", "tabla", "planta", g.Key.D, g.Key.D,
                    $"{g.Count()}× {(g.Key.Rosca != null ? g.Key.Rosca + "-6H" : $"Ø{g.Key.D:0.#}")} (tabla)", "Ø de taladros en la tabla", it.Regla, it.Norma, todas));
            // Lo mismo con los radios de ventanas, colisos, entallas y esquinas: los define su fila (E-121).
            var radios = (p.Ventanas ?? Array.Empty<VentanaPlaca>()).Select(v => v.R).Concat((p.Entallas ?? Array.Empty<EntallaPlaca>()).Select(e => e.R)).Where(r => r > 0);
            foreach (var g in radios.GroupBy(r => Math.Round(r, 3)))
                k.Records.Add(new DimRecord($"TT-R{g.Key:0.##}", "tabla", "planta", g.Key, g.Key, $"{g.Count()}× R{g.Key:0.#} (tabla)",
                    "R de huecos en la tabla", it.Regla, it.Norma, todas));
            return true;
        }
        catch (Exception ex)
        {
            log($"    ✗ tabla de taladros: {ex.Message}");
            k.Records.Add(new DimRecord(it.Id, "tabla", "planta", filas.Count, null, "", it.Feature, it.Regla, it.Norma, false));
            return false;
        }
    }
}

/// <summary>Placa general (E-060): los mismos elementos que la placa, pero con los taladros en cualquier posición.</summary>
public sealed class FamiliaPlacaGeneral : IFamilia
{
    public string Codigo => "PLG"; public string Carpeta => "placas_generales"; public string Nombre => "Placa general";
    public object Sample(Random rnd) => Placa.SampleGeneral(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var pp = (PlacaParams)p;
        var part = Placa.BuildPart(app, pp, ipt, log);
        return (part, PlacaDrawing.Build(app, part, pp, id, log));
    }
}

public sealed class FamiliaPlaca : IFamilia
{
    public string Codigo => "PLA"; public string Carpeta => "placas"; public string Nombre => "Placa con taladros";
    public object Sample(Random rnd) => Placa.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var pp = (PlacaParams)p;
        var part = Placa.BuildPart(app, pp, ipt, log);
        return (part, Opciones.V09 ? PlacaDrawingV09.Build(app, part, pp, id, log) : PlacaDrawing.Build(app, part, pp, id, log));
    }
}

/// <summary>Opciones globales de la ejecución (línea de órdenes).</summary>
public static class Opciones
{
    /// <summary>--v09: generador anterior (sin capa de intención ni colocación global), para comparaciones A/B.</summary>
    public static bool V09;
    /// <summary>--sin-optimizador (E-067): sin el optimizador de colocación reutilizado de 3DDescomposer; solo la colocación
    /// del Colocador y la reparación propias (Medidor). Para medir si el producto puede prescindir de él.</summary>
    public static bool SinOptimizador;
    /// <summary>--producto (E-069): el camino del producto, solo con código propio. Implica <see cref="SinOptimizador"/> y
    /// sustituye el QA reutilizado por el control propio (<see cref="Control"/>).</summary>
    public static bool Producto;
    /// <summary>--perfil &lt;archivo.json&gt;: perfil de estilo de la empresa (V3). Por defecto, el de SyntheticGen 1.0.</summary>
    public static PerfilEstilo Perfil = PerfilEstilo.Defecto;
    /// <summary>Perfil de norma (E-118): el del objeto «Normas» del perfil de la empresa, o el ISO.</summary>
    public static PerfilNorma Norma = PerfilNorma.Iso;
    /// <summary>¿Declara el perfil cargado su tolerancia general? El perfil por defecto no (E-118): en las piezas de un
    /// cliente, el informe de justificación avisa.</summary>
    public static bool ToleranciaDeclarada;

    /// <summary>Carga el perfil de la empresa: estilo, norma y si declara la tolerancia general.</summary>
    public static void CargarPerfil(string ruta)
    {
        var json = System.IO.File.ReadAllText(ruta);
        Perfil = PerfilEstilo.Leer(json);
        Norma = PerfilNorma.DePerfil(json);
        ToleranciaDeclarada = PerfilEstilo.DeclaraTolerancia(json);
    }

    /// <summary>Lo que se anota en pieza.json sobre la norma y la tolerancia general (registro de revisión, E-118).</summary>
    public static void Registrar(Dictionary<string, object?> info)
    {
        info["norma"] = Norma.Registro();
        info["tolerancia_general"] = new Dictionary<string, object?>
        {
            ["texto"] = Perfil.ToleranciaGeneral,
            ["declarada"] = ToleranciaDeclarada,
            ["admitida"] = Norma.ToleranciaAdmitida(Perfil.ToleranciaGeneral),
        };
        info["aprobado_por"] = null;   // campo «Approved by» del cajetín (UNE-EN ISO 7200): lo rellena quien aprueba el plano
    }
}
