using Inventor;
using Planos.Geometria;

namespace SyntheticGen;

/// <summary>
/// Vista isométrica del perfil de estilo (V3, E-077). Se añade al final, con las cotas ya colocadas: va al hueco libre de la
/// hoja más cercano a la esquina del perfil, a <see cref="SeparacionCm"/> de las vistas, las cotas, las notas, los símbolos,
/// las tablas y el cajetín, y no mueve nada de lo que ya hay. Es una vista ilustrativa, sin cotas ni escala indicada, así
/// que su escala no tiene que ser de la serie normalizada: empieza por la del perfil (la de las vistas por la escala
/// relativa), subida si así no llega a <see cref="MinimoCm"/> y nunca mayor que la de las vistas, y se reduce un
/// <see cref="Paso"/> cada vez hasta que cabe. Si por debajo del mínimo sigue sin caber, no se pone y se dice.
/// Es estilo (nivel C): no añade ni quita cotas.
/// </summary>
public static class VistaIsometrica
{
    public const string Nombre = "Isométrica";
    /// <summary>Lado mayor mínimo de la isométrica en el papel: más pequeña no se lee.</summary>
    public const double MinimoCm = 4.0;
    /// <summary>Separación libre alrededor de la isométrica.</summary>
    public const double SeparacionCm = 1.0;
    /// <summary>Factor de reducción de la escala en cada intento.</summary>
    const double Paso = 0.85;

    public sealed record Resultado(bool Puesta, string? Escala, string Esquina, double[]? Caja, string? Motivo);

    static string Texto(double s) => s >= 1 ? $"{s:0.##}:1" : $"1:{1 / s:0.##}";

    public static Resultado Anadir(DrawingKit k, VistaIsometricaPerfil perfil, Action<string> log)
    {
        var hoja = k.Sheet;
        var esquina = perfil.Esquina.ToString();
        Resultado No(string motivo) { log($"    · isométrica: no se pone ({motivo})"); return new(false, null, esquina, null, motivo); }
        try { hoja.Update(); } catch { }

        DrawingView? principal = null; PartDocument? pieza = null;
        foreach (DrawingView v in hoja.DrawingViews)
            try { if (v.ReferencedDocumentDescriptor.ReferencedDocument is PartDocument p) { principal = v; pieza = p; break; } } catch { }
        if (principal == null || pieza == null) return No("el plano no tiene una vista de una pieza");

        var (cajas, tramos) = Ocupado(hoja);
        var borde = LectorHoja.BordeUtil(hoja);
        var estilo = perfil.Sombreada ? DrawingViewStyleEnum.kShadedDrawingViewStyle : DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle;
        var maxima = principal.Scale;
        var s0 = maxima * perfil.EscalaRelativa;
        DrawingView iso;
        try
        {
            iso = hoja.DrawingViews.AddBaseView((_Document)pieza, k.P(borde.Cx, borde.Cy), s0,
                ViewOrientationTypeEnum.kIsoTopRightViewOrientation, estilo);
        }
        catch (Exception ex) { return No("Inventor no la crea: " + ex.Message); }
        try { iso.Name = Nombre; } catch { }
        try { iso.ShowLabel = false; } catch { }
        // Tamaño por unidad de escala (la vista escala en proporción; se comprueba después con la caja real).
        double w1 = iso.Width / s0, h1 = iso.Height / s0;
        var minima = MinimoCm / Math.Max(w1, h1);
        var inicial = Math.Min(maxima, Math.Max(s0, minima));
        var donde = Enum.Parse<Esquina>(esquina);
        // Hueco para un rectángulo de w × h con su separación; la caja con la separación tiene que caber en el borde útil
        // crecido en esa separación, así la vista queda dentro.
        Caja? Buscar(double w, double h) =>
            Hueco.Buscar(borde.Ampliar(SeparacionCm), cajas, tramos, w + 2 * SeparacionCm, h + 2 * SeparacionCm, donde) is { } c ? c.Ampliar(-SeparacionCm) : null;
        // Comprobación con la caja real: media separación libre y dentro del borde útil (con 0,5 mm de redondeo).
        bool Libre(Caja r) => !cajas.Any(o => o.Toca(r.Ampliar(SeparacionCm * 0.5))) && !Geometria.Toca(tramos, r.Ampliar(SeparacionCm * 0.5)) && r.Dentro(borde.Ampliar(0.05));
        var intentos = new List<string>();
        for (var s = inicial; s >= minima * 0.999; s *= Paso)
        {
            intentos.Add($"{Texto(s)} ({w1 * s:0.#} × {h1 * s:0.#} cm)");
            if (Buscar(w1 * s, h1 * s) is not { } c) continue;
            try
            {
                if (Math.Abs(iso.Scale - s) > 1e-9) iso.Scale = s;
                iso.Position = k.P(c.Cx, c.Cy);
                try { hoja.Update(); } catch { }
                var real = LectorHoja.CajaVista(iso);
                // Si la vista real no mide lo previsto, otro intento con su tamaño real.
                if (!Libre(real) && Buscar(real.Ancho, real.Alto) is { } c2)
                {
                    iso.Position = k.P(c2.Cx + (iso.Position.X - real.Cx), c2.Cy + (iso.Position.Y - real.Cy));
                    try { hoja.Update(); } catch { }
                    real = LectorHoja.CajaVista(iso);
                }
                if (!Libre(real)) continue;
                var nota = s < inicial * 0.999 ? ", reducida para que quepa" : s > s0 * 1.001 ? ", aumentada hasta el mínimo legible" : "";
                log($"    · isométrica a {Texto(s)} ({esquina}{nota})");
                return new(true, Texto(s), esquina, new[] { Math.Round(real.X0, 3), Math.Round(real.X1, 3), Math.Round(real.Y0, 3), Math.Round(real.Y1, 3) }, null);
            }
            catch (Exception ex) { log($"    ✗ isométrica a {Texto(s)}: {ex.Message}"); }
        }
        try { iso.Delete(); } catch { }
        return No(intentos.Count == 0 ? $"a la escala de las vistas mide menos de {MinimoCm:0} cm"
                                      : $"no cabe con {MinimoCm:0} cm de lado o más; probadas {string.Join(", ", intentos)}");
    }

    /// <summary>Lo que ya ocupa la hoja: rectángulos de vistas, textos de cotas, notas, símbolos, tablas, etiquetas de corte y
    /// cajetín, y las líneas de las cotas (que pueden salir lejos de su texto).</summary>
    static (List<Caja> Cajas, List<Segmento> Tramos) Ocupado(Sheet hoja)
    {
        var cajas = new List<Caja>(); var tramos = new List<Segmento>();
        void Caja(Func<Box2d> f) { try { cajas.Add(LectorHoja.Caja(f())); } catch { } }
        foreach (DrawingView v in hoja.DrawingViews) try { cajas.Add(LectorHoja.CajaVista(v)); } catch { }
        foreach (LeaderNote n in hoja.DrawingNotes.LeaderNotes) Caja(() => n.RangeBox);
        foreach (GeneralNote n in hoja.DrawingNotes.GeneralNotes) Caja(() => n.RangeBox);
        try { foreach (dynamic n in hoja.DrawingNotes.HoleThreadNotes) Caja(() => (Box2d)n.RangeBox); } catch { }
        foreach (SurfaceTextureSymbol st in hoja.SurfaceTextureSymbols)
            try { var q = st.Position; cajas.Add(new Caja(q.X - 0.6, q.X + 1.6, q.Y - 0.2, q.Y + 0.8)); } catch { }
        foreach (CustomTable t in hoja.CustomTables) Caja(() => t.RangeBox);
        Caja(() => hoja.TitleBlock.RangeBox);
        cajas.AddRange(Pipeline.EtiquetasDeCorte(hoja));
        foreach (DrawingDimension d in hoja.DrawingDimensions)
        {
            if (d is not GeneralDimension g) continue;
            if (LectorHoja.Texto(g) is { } t) cajas.Add(t);
            tramos.AddRange(LectorHoja.Lineas(g));
        }
        return (cajas, tramos);
    }
}
