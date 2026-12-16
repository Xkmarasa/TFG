namespace SyntheticGen;

/// <summary>
/// Intenciones de acotación de una PLACA, derivadas solo de sus parámetros (criterios R-P* de
/// docs/criterios_acotacion_sinteticos.md). No decide posiciones de hoja: solo qué, con qué prioridad, desde qué
/// referencia, en qué vistas admisibles y con qué regla.
/// </summary>
public static class IntencionesPlaca
{
    const string N129 = "UNE-EN ISO 129-1";

    /// <summary>
    /// R-P8 (E-061): con más de estas coordenadas distintas en una serie, las posiciones de los taladros van en una tabla.
    /// La acotación en paralelo de E-060 sacaba 97,8 de QA con 3 coordenadas o menos y caía a 88,7 con 4–5 y a 48,5 con 8.
    /// </summary>
    public const int MaxCoordenadasSerie = 3;

    /// <summary>¿Lleva la placa tabla de taladros (R-P8)? También si tiene ventanas, colisos o entallas (E-121), que van en
    /// ella con su posición y su tamaño.</summary>
    public static bool ConTabla(PlacaParams p) => p.Taladros != null && (p.TieneHuecos || p.Taladros is { Count: > 0 } t
        && Math.Max(t.Select(h => Math.Round(h.X, 2)).Distinct().Count(), t.Select(h => Math.Round(h.Y, 2)).Distinct().Count()) > MaxCoordenadasSerie);

    /// <summary>Taladros de la tabla, en el orden de sus marcas (A1, A2…): por X y, a igual X, por Y.</summary>
    public static IReadOnlyList<(string Marca, TaladroXY T)> Marcas(PlacaParams p) =>
        p.Agujeros.OrderBy(h => Math.Round(h.X, 2)).ThenBy(h => Math.Round(h.Y, 2)).Select((h, i) => ($"A{i + 1}", h)).ToList();

    /// <summary>Ventanas y colisos de la tabla (B1, B2…) y entallas (C1, C2…), por X y, a igual X, por Y (E-121).</summary>
    public static IReadOnlyList<(string Marca, VentanaPlaca V)> MarcasVentanas(PlacaParams p) =>
        (p.Ventanas ?? Array.Empty<VentanaPlaca>()).OrderBy(v => Math.Round(v.X, 2)).ThenBy(v => Math.Round(v.Y, 2)).Select((v, i) => ($"B{i + 1}", v)).ToList();
    public static IReadOnlyList<(string Marca, EntallaPlaca E)> MarcasEntallas(PlacaParams p) =>
        (p.Entallas ?? Array.Empty<EntallaPlaca>()).OrderBy(e => Math.Round(e.X, 2)).ThenBy(e => Math.Round(e.Y, 2)).Select((e, i) => ($"C{i + 1}", e)).ToList();

    /// <summary>Texto de la tabla para una ventana, un coliso o una entalla (E-121).</summary>
    public static string Descripcion(VentanaPlaca v) => v.Tipo == "coliso"
        ? $"Coliso {Math.Max(v.W, v.H):0.#}×{Math.Min(v.W, v.H):0.#}"
        : $"Ventana {v.W:0.#}×{v.H:0.#}" + (v.R > 0 ? $" R{v.R:0.#}" : "");
    public static string Descripcion(EntallaPlaca e) => (EsEsquina(e) ? "Esquina" : "Entalla") + $" {e.Ancho:0.#}×{e.Fondo:0.#}" + (e.R > 0 ? $" R{e.R:0.#}" : "");
    /// <summary>¿Es una esquina recortada (y no una entalla en un canto)?</summary>
    public static bool EsEsquina(EntallaPlaca e) => e.Canto.StartsWith("esquina");
    public const string Planta = "planta", Corte = "corte A-A", Alzado = "alzado";

    /// <param name="alzadoDerecha">Composición con la vista del espesor a la DERECHA de la planta en lugar de debajo:
    /// el espesor se ve entonces en horizontal (§73–74: se elige la composición que permite la escala mayor).</param>
    public static List<DimensionIntent> Derivar(PlacaParams p, bool alzadoDerecha = false)
    {
        if (p.Taladros != null) return DerivarGeneral(p, alzadoDerecha);
        var l = new List<DimensionIntent>();

        // R-P2: series en paralelo desde el canto izquierdo (X) y desde el canto inferior (Y). La total cierra cada serie.
        var xs = p.Xs.Select(x => (v: x, what: "columna de taladros", b: Ancla.Centro(x, p.My, p.DTaladro))).ToList();
        var ys = p.Ys.Select(y => (v: y, what: "fila de taladros", b: Ancla.Centro(p.Xs.Last(), y, p.DTaladro))).ToList();
        // Cualquier taladro de la columna (fila) define su x (y): el Colocador elige el más cercano a la serie.
        List<Ancla>? Equiv(string what, double v, bool esX) =>
            what.StartsWith("columna") && esX ? p.Ys.Select(y => Ancla.Centro(v, y, p.DTaladro)).ToList()
            : what.StartsWith("fila") && !esX ? p.Xs.Select(x => Ancla.Centro(x, v, p.DTaladro)).ToList() : null;
        if (p.DCentral is double dc0)
        {
            xs.Add((p.L / 2, "centro agujero central", Ancla.Centro(p.L / 2, p.W / 2, dc0)));
            ys.Add((p.W / 2, "centro agujero central", Ancla.Centro(p.L / 2, p.W / 2, dc0)));
        }
        if (p.CajeraL is double cl0 && p.CajeraW is double cw0)
        {
            xs.Add((p.L / 2 - cl0 / 2, "cajera (canto izquierdo)", Ancla.AristaX(p.L / 2 - cl0 / 2)));
            ys.Add((p.W / 2 - cw0 / 2, "cajera (canto inferior)", Ancla.AristaY(p.W / 2 - cw0 / 2)));
        }
        xs.Add((p.L, "longitud total", Ancla.AristaX(p.L)));
        ys.Add((p.W, "anchura total", Ancla.AristaY(p.W)));

        // R-P2b: si el agujero central coincide en X con una columna, la cota común se refiere al agujero central
        // (elemento funcional H7) y la alineación de la columna se hace explícita con una línea de centros común.
        var alineadasX = xs.GroupBy(t => Math.Round(t.v, 3))
                           .Where(g => g.Any(t => t.what.StartsWith("centro")) && g.Any(t => t.what.StartsWith("columna")))
                           .Select(g => g.First().v).ToList();
        xs = xs.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.OrderBy(t => t.what.StartsWith("centro") ? 0 : 1).First()).OrderBy(t => t.v).ToList();
        ys = ys.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.First()).OrderBy(t => t.v).ToList();

        string PrioSerie(string what) => what.StartsWith("columna") || what.StartsWith("fila") || what.StartsWith("centro") ? "P0" : "P1";
        for (var i = 0; i < xs.Count; i++)
            l.Add(new DimensionIntent
            {
                Id = $"X{i + 1}", Tipo = TipoCota.Lineal, Feature = xs[i].what, ValorMm = xs[i].v, Prioridad = PrioSerie(xs[i].what),
                Regla = "R-P2 cotas en paralelo desde el canto izquierdo", Norma = N129, Orientacion = Orientacion.Horizontal,
                Anclas = { Ancla.AristaX(0), xs[i].b }, AnclasEquivalentes = Equiv(xs[i].what, xs[i].v, true), Grupo = "serie-x", Referencia = "canto izquierdo", VistasPermitidas = { Planta },
            });
        for (var j = 0; j < ys.Count; j++)
            l.Add(new DimensionIntent
            {
                Id = $"Y{j + 1}", Tipo = TipoCota.Lineal, Feature = ys[j].what, ValorMm = ys[j].v, Prioridad = PrioSerie(ys[j].what),
                Regla = "R-P2 cotas en paralelo desde el canto inferior", Norma = N129, Orientacion = Orientacion.Vertical,
                Anclas = { Ancla.AristaY(0), ys[j].b }, AnclasEquivalentes = Equiv(ys[j].what, ys[j].v, false), Grupo = "serie-y", Referencia = "canto inferior", VistasPermitidas = { Planta },
            });
        for (var a = 0; a < alineadasX.Count; a++)
        {
            var xa = alineadasX[a];
            l.Add(new DimensionIntent
            {
                Id = $"A{a + 1}", Tipo = TipoCota.LineaCentros, Feature = $"columna de taladros x={xa} alineada con el agujero central",
                ValorMm = xa, Prioridad = "P0", Regla = "R-P2b alineación por línea de centros común con el agujero central", Norma = N129,
                Anclas = { Ancla.Centro(xa, p.My, p.DTaladro), Ancla.Centro(xa, p.W / 2, p.DCentral!.Value), Ancla.Centro(xa, p.W - p.My, p.DTaladro) },
                VistasPermitidas = { Planta }, LadoPreferido = Lado.Interior,
            });
        }

        // R-P3: taladros iguales en una sola nota.
        var n = 2 * p.Nx;
        l.Add(new DimensionIntent
        {
            Id = "T1", Tipo = TipoCota.Nota, ValorMm = p.DTaladro, Prioridad = "P0", VistasPermitidas = { Planta },
            Feature = p.Rosca != null ? $"taladros roscados {n}×{p.Rosca}" : $"taladros pasantes {n}×Ø{p.DTaladro}",
            TextoNota = p.Rosca != null ? $"{n}× {p.Rosca}-6H pasante" : $"{n}× Ø{p.DTaladro:0.#} pasante",
            Regla = p.Rosca != null ? "R-P3 nota de roscas iguales N× M (UNE-EN ISO 6410)" : "R-P3 nota de taladros iguales N× Ø",
            Norma = p.Rosca != null ? "UNE-EN ISO 6410-1" : N129, FuenteRegla = Fuentes.Tabla,
            Anclas = { Ancla.Circulo(p.Xs.Last(), p.W - p.My, p.DTaladro) },
        });

        Comunes(p, l, alzadoDerecha);
        return l;
    }

    /// <summary>Intenciones que no dependen de cómo estén dispuestos los taladros: agujero central, cajera, radios de
    /// esquina, espesor y rugosidad general (en este orden, el de siempre).</summary>
    static void Comunes(PlacaParams p, List<DimensionIntent> l, bool alzadoDerecha)
    {
        // R-P4: agujero central con Ø y ajuste H7 (vista donde es circunferencia) + rugosidad funcional R-G2.
        if (p.DCentral is double dc)
        {
            l.Add(new DimensionIntent
            {
                Id = "D1", Tipo = TipoCota.Diametro, Feature = "agujero central (ajuste)", ValorMm = dc, Prioridad = "P0",
                Regla = "R-P4 Ø con ajuste H7", Norma = "UNE-EN ISO 286-1", FuenteRegla = Fuentes.Tabla, AjusteAgujero = "H7",
                Anclas = { Ancla.Circulo(p.L / 2, p.W / 2, dc) }, VistasPermitidas = { Planta },
            });
            l.Add(new DimensionIntent
            {
                Id = "S1", Tipo = TipoCota.Rugosidad, Feature = "agujero central H7", ValorMm = 1.6, Ra = 1.6, Prioridad = "P0",
                Regla = "R-G2 Ra 1,6 en agujeros con ajuste", Norma = "UNE-EN ISO 1302", FuenteRegla = Fuentes.Tabla,
                Anclas = { Ancla.Circulo(p.L / 2, p.W / 2, dc) }, VistasPermitidas = { Planta },
            });
        }

        // R-P5: cajera — largo y ancho en planta (dentro de la cajera), profundidad en el corte (o nota si no hay corte).
        if (p.CajeraL is double cl && p.CajeraW is double cw && p.CajeraProf is double cp)
        {
            double xl = p.L / 2 - cl / 2, xr = p.L / 2 + cl / 2, yb = p.W / 2 - cw / 2, yt = p.W / 2 + cw / 2;
            l.Add(new DimensionIntent
            {
                Id = "K1", Tipo = TipoCota.Lineal, Feature = "cajera (largo)", ValorMm = cl, Prioridad = "P1", Regla = "R-P5 cajera: largo", Norma = N129,
                Orientacion = Orientacion.Horizontal, Anclas = { Ancla.AristaX(xl), Ancla.AristaX(xr) }, VistasPermitidas = { Planta }, LadoPreferido = Lado.Interior,
            });
            l.Add(new DimensionIntent
            {
                Id = "K2", Tipo = TipoCota.Lineal, Feature = "cajera (ancho)", ValorMm = cw, Prioridad = "P1", Regla = "R-P5 cajera: ancho", Norma = N129,
                Orientacion = Orientacion.Vertical, Anclas = { Ancla.AristaY(yb), Ancla.AristaY(yt) }, VistasPermitidas = { Planta }, LadoPreferido = Lado.Interior,
            });
            l.Add(new DimensionIntent
            {
                Id = "K3", Tipo = TipoCota.Lineal, Feature = "cajera (profundidad)", ValorMm = cp, Prioridad = "P1",
                Regla = "R-P5 profundidad de la cajera en el corte", Norma = N129, Orientacion = Orientacion.Vertical,
                Anclas = { Ancla.CaraSuperior, Ancla.FondoCajera(cp) }, VistasPermitidas = { Corte }, LadoPreferido = Lado.Derecha,
                Alternativa = (TipoCota.Nota, Planta), TextoNota = $"Prof. cajera = {cp:0.#}",
            });
            if (p.CajeraRadio is double crr)
                l.Add(new DimensionIntent
                {
                    Id = "R2", Tipo = TipoCota.Radio, Feature = "radios interiores de la cajera (4)", ValorMm = crr, Prioridad = "P1",
                    Regla = "R-P5 radios de cajera iguales en una sola cota 4× R", Norma = N129, Prefijo = "4× ",
                    Anclas = { Ancla.ArcoCajera(crr) }, VistasPermitidas = { Planta },
                });
        }

        // R-P6: radios de esquina iguales, una sola cota.
        if (p.RadioEsquina is double r)
            l.Add(new DimensionIntent
            {
                Id = "R1", Tipo = TipoCota.Radio, Feature = "radios de esquina (4)", ValorMm = r, Prioridad = "P1",
                Regla = "R-P6 radios iguales en una sola cota 4× R", Norma = N129, Prefijo = "4× ",
                Anclas = { Ancla.ArcoEsquina(r) }, VistasPermitidas = { Planta },
            });

        // R-P7: espesor en la vista inferior (alzado o corte, la que exista).
        l.Add(new DimensionIntent
        {
            Id = "E1", Tipo = TipoCota.Lineal, Feature = "espesor", ValorMm = p.T, Prioridad = "P1", Regla = "R-P7 espesor en la vista inferior", Norma = N129,
            Orientacion = alzadoDerecha ? Orientacion.Horizontal : Orientacion.Vertical, Anclas = { Ancla.CaraSuperior, Ancla.CaraInferior },
            VistasPermitidas = { Alzado, Corte }, LadoPreferido = alzadoDerecha ? Lado.Abajo : Lado.Izquierda,
        });

        // R-G1: rugosidad general del plano.
        l.Add(new DimensionIntent
        {
            Id = "RG", Tipo = TipoCota.Rugosidad, Feature = "resto de superficies", ValorMm = 3.2, Ra = 3.2, Prioridad = "P3",
            Regla = "R-G1 rugosidad general del plano (símbolo mayoritario)", Norma = "UNE-EN ISO 1302", VistasPermitidas = { "general" },
        });
    }

    /// <summary>
    /// Placa general (E-060): taladros en cualquier posición. R-P2 igual que en la rejilla, pero con una cota por cada X
    /// (y cada Y) distinta de los taladros; cualquier taladro con esa coordenada sirve de ancla. R-P3: una nota por cada
    /// grupo de taladros iguales (mismo Ø y misma rosca).
    /// </summary>
    static List<DimensionIntent> DerivarGeneral(PlacaParams p, bool alzadoDerecha)
    {
        var l = new List<DimensionIntent>();
        var tabla = ConTabla(p);
        var ag = tabla ? new List<TaladroXY>() : p.Agujeros;     // con tabla, las posiciones de los taladros no se acotan
        static double R(double v) => Math.Round(v, 2);
        var xs = ag.GroupBy(h => R(h.X)).Select(g => (v: g.Key, what: "columna de taladros", b: Ancla.Centro(g.Key, g.Min(h => h.Y), g.OrderBy(h => h.Y).First().D),
                                                     eq: g.Select(h => Ancla.Centro(h.X, h.Y, h.D)).ToList())).ToList();
        var ys = ag.GroupBy(h => R(h.Y)).Select(g => (v: g.Key, what: "fila de taladros", b: Ancla.Centro(g.OrderByDescending(h => h.X).First().X, g.Key, g.OrderByDescending(h => h.X).First().D),
                                                     eq: g.Select(h => Ancla.Centro(h.X, h.Y, h.D)).ToList())).ToList();
        if (p.DCentral is double dc0)
        {
            xs.Add((p.L / 2, "centro agujero central", Ancla.Centro(p.L / 2, p.W / 2, dc0), new List<Ancla>()));
            ys.Add((p.W / 2, "centro agujero central", Ancla.Centro(p.L / 2, p.W / 2, dc0), new List<Ancla>()));
        }
        if (p.CajeraL is double cl0 && p.CajeraW is double cw0)
        {
            xs.Add((p.L / 2 - cl0 / 2, "cajera (canto izquierdo)", Ancla.AristaX(p.L / 2 - cl0 / 2), new List<Ancla>()));
            ys.Add((p.W / 2 - cw0 / 2, "cajera (canto inferior)", Ancla.AristaY(p.W / 2 - cw0 / 2), new List<Ancla>()));
        }
        xs.Add((p.L, "longitud total", Ancla.AristaX(p.L), new List<Ancla>()));
        ys.Add((p.W, "anchura total", Ancla.AristaY(p.W), new List<Ancla>()));
        // Una sola cota por coordenada; si coinciden, manda el agujero central (elemento funcional).
        xs = xs.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.OrderBy(t => t.what.StartsWith("centro") ? 0 : 1).First()).OrderBy(t => t.v).ToList();
        ys = ys.GroupBy(t => Math.Round(t.v, 3)).Select(g => g.OrderBy(t => t.what.StartsWith("centro") ? 0 : 1).First()).OrderBy(t => t.v).ToList();
        string PrioSerie(string what) => what.StartsWith("columna") || what.StartsWith("fila") || what.StartsWith("centro") ? "P0" : "P1";
        for (var i = 0; i < xs.Count; i++)
            l.Add(new DimensionIntent
            {
                Id = $"X{i + 1}", Tipo = TipoCota.Lineal, Feature = xs[i].what, ValorMm = xs[i].v, Prioridad = PrioSerie(xs[i].what),
                Regla = "R-P2 cotas en paralelo desde el canto izquierdo", Norma = N129, Orientacion = Orientacion.Horizontal,
                Anclas = { Ancla.AristaX(0), xs[i].b }, AnclasEquivalentes = xs[i].eq.Count > 1 ? xs[i].eq : null, Grupo = "serie-x",
                Referencia = "canto izquierdo", VistasPermitidas = { Planta },
            });
        for (var j = 0; j < ys.Count; j++)
            l.Add(new DimensionIntent
            {
                Id = $"Y{j + 1}", Tipo = TipoCota.Lineal, Feature = ys[j].what, ValorMm = ys[j].v, Prioridad = PrioSerie(ys[j].what),
                Regla = "R-P2 cotas en paralelo desde el canto inferior", Norma = N129, Orientacion = Orientacion.Vertical,
                Anclas = { Ancla.AristaY(0), ys[j].b }, AnclasEquivalentes = ys[j].eq.Count > 1 ? ys[j].eq : null, Grupo = "serie-y",
                Referencia = "canto inferior", VistasPermitidas = { Planta },
            });

        // R-P3: una nota por grupo de taladros iguales, de mayor a menor Ø; la directriz va al taladro más alto y a la derecha.
        var grupos = ag.GroupBy(h => (D: R(h.D), h.Rosca)).OrderByDescending(g => g.Key.D).ToList();
        for (var g = 0; g < grupos.Count; g++)
        {
            var n = grupos[g].Count(); var (d, rosca) = grupos[g].Key;
            var h0 = grupos[g].OrderByDescending(h => h.Y).ThenByDescending(h => h.X).First();
            l.Add(new DimensionIntent
            {
                Id = $"T{g + 1}", Tipo = TipoCota.Nota, ValorMm = d, Prioridad = "P0", VistasPermitidas = { Planta },
                Feature = rosca != null ? $"taladros roscados {n}×{rosca}" : $"taladros pasantes {n}×Ø{d}",
                TextoNota = rosca != null ? $"{n}× {rosca}-6H pasante" : $"{n}× Ø{d:0.#} pasante",
                Regla = rosca != null ? "R-P3 nota de roscas iguales N× M (UNE-EN ISO 6410)" : "R-P3 nota de taladros iguales N× Ø",
                Norma = rosca != null ? "UNE-EN ISO 6410-1" : N129, FuenteRegla = Fuentes.Tabla,
                Anclas = { Ancla.Circulo(h0.X, h0.Y, h0.D) },
            });
        }
        if (tabla)
        {
            var n = p.Agujeros.Count + (p.Ventanas?.Count ?? 0) + (p.Entallas?.Count ?? 0);
            // El ancla es el primer taladro; en una chapa con huecos y sin taladros, el centro del primer hueco (E-121).
            var ancla = p.Agujeros.Count > 0 ? Ancla.Circulo(p.Agujeros[0].X, p.Agujeros[0].Y, p.Agujeros[0].D)
                : p.Ventanas is { Count: > 0 } vs ? Ancla.Centro(vs[0].X, vs[0].Y, Math.Min(vs[0].W, vs[0].H))
                : Ancla.Centro(p.Entallas![0].X, p.Entallas[0].Y, p.Entallas[0].Ancho);
            l.Add(new DimensionIntent
            {
                Id = "TT", Tipo = TipoCota.Tabla, Feature = p.TieneHuecos ? $"tabla de taladros y huecos ({n})" : $"tabla de taladros ({n})", ValorMm = n,
                Prioridad = "P0", VistasPermitidas = { Planta },
                Regla = p.TieneHuecos
                    ? "R-P8 tabla de taladros y huecos (marca, X, Y, elemento) desde la esquina inferior izquierda: ventanas, colisos, entallas y esquinas recortadas de una chapa"
                    : $"R-P8 tabla de taladros (marca, X, Y, Ø) desde la esquina inferior izquierda: más de {MaxCoordenadasSerie} coordenadas por serie",
                Norma = N129, Anclas = { ancla },
            });
        }
        Comunes(p, l, alzadoDerecha);
        return l;
    }

    /// <summary>
    /// Vistas necesarias, DERIVADAS de las intenciones (§32: una sección solo si aporta información que ninguna otra
    /// vista da). Planta siempre; debajo, el corte A-A si alguna intención solo se puede mostrar en él, si no el alzado.
    /// </summary>
    public static List<VistaPlan> PlanVistas(IReadOnlyList<DimensionIntent> intents, bool alzadoDerecha = false)
    {
        var soloCorte = intents.Where(i => i.VistasPermitidas.Count > 0 && i.VistasPermitidas.All(v => v.StartsWith("corte"))).Select(i => i.Id).ToList();
        var inferior = soloCorte.Count > 0
            ? new VistaPlan(Corte, true, $"necesario para {string.Join(", ", soloCorte)} (solo visible en corte)", new[] { Lado.Arriba })
            : new VistaPlan(Alzado, false, "ninguna intención exige corte: vista proyectada para el espesor (§32)", new[] { Lado.Arriba });
        if (alzadoDerecha && !inferior.EsCorte)
            return new List<VistaPlan>
            {
                new(Planta, false, "vista principal: cara con los taladros (§6)", new[] { Lado.Derecha }),
                new(Alzado, false, "vista lateral A LA DERECHA de la planta: permite mayor escala (§73–74)", new[] { Lado.Izquierda }),
            };
        return new List<VistaPlan>
        {
            new(Planta, false, "vista principal: cara con los taladros (§6)", new[] { Lado.Abajo }),
            inferior,
        };
    }
}
