namespace SyntheticGen;

/// <summary>
/// Intenciones de ejes, bridas, casquillos y escuadras (migración, etapa 1). Qué se acota, con qué prioridad, en qué
/// vistas y en qué serie se deciden aquí, ANTES de crear nada; el builder de cada familia solo crea las cotas cuya
/// intención está aceptada y las liga a ella. La colocación geométrica (lado/fila) de estas familias todavía la calcula
/// su builder (etapa 2 pendiente: trasladarla al Colocador, como en las placas). Las anclas no se describen aquí porque
/// el builder las resuelve con su propia lógica de ModelToSheetSpace.
/// </summary>
public static class IntencionesFamilias
{
    const string N129 = "UNE-EN ISO 129-1";

    static DimensionIntent I(string id, TipoCota tipo, double v, string feature, string regla, string norma, string vista,
        string? grupo = null, Orientacion o = Orientacion.Libre, string? vistaAlt = null, string? ajusteEje = null, string? ajusteAgujero = null, double? ra = null,
        Lado? lado = null)
    {
        var vistas = new List<string> { vista };
        if (vistaAlt != null) vistas.Add(vistaAlt);
        return new DimensionIntent
        {
            Id = id, Tipo = tipo, ValorMm = v, Feature = feature, Regla = regla, Norma = norma, Grupo = grupo, Orientacion = o,
            Prioridad = Clasificacion.Prioridad(feature, regla),
            FuenteRegla = Clasificacion.UsaTabla(norma, regla, tipo == TipoCota.Nota ? "nota" : "", feature) ? Fuentes.Tabla : Fuentes.Heuristica,
            VistasPermitidas = vistas, AjusteEje = ajusteEje, AjusteAgujero = ajusteAgujero, Ra = ra, LadoPreferido = lado,
        };
    }

    /// <summary>Etapa 2 de la migración en los ejes (D1, E-047): en el alzado, el lado de abajo queda para las cotas locales
    /// (ranura y chavetero) y el corte A-A, así que la serie de longitudes va arriba con cualquier perfil; el perfil fija
    /// sus filas.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyCollection<Lado>> OcupadosEje =
        new Dictionary<string, IReadOnlyCollection<Lado>> { ["alzado"] = new[] { Lado.Abajo } };

    static DimensionIntent RugosidadGeneral() =>
        I("RG", TipoCota.Rugosidad, 3.2, "resto de superficies", "R-G1 rugosidad general del plano (símbolo mayoritario)", "UNE-EN ISO 1302", "general", ra: 3.2);

    public static List<DimensionIntent> Eje(EjeParams p)
    {
        var l = new List<DimensionIntent>();
        // R-E3: situaciones en paralelo desde la cara izquierda (hombros, ranura y longitud total).
        var targets = Enumerable.Range(1, p.Tramos.Count).Select(i => p.X0(i)).ToList();
        if (p.Ranura is { } rg) targets = targets.Append(rg.X).OrderBy(x => x).ToList();
        for (var i = 0; i < targets.Count; i++)
        {
            var xt = targets[i];
            var f = i == targets.Count - 1 ? "longitud total" : p.Ranura != null && Math.Abs(xt - p.Ranura.X) < 1e-6 ? "ranura DIN 471 (situación)" : $"hombro en x={xt}";
            l.Add(I($"L{i + 1}", TipoCota.Lineal, xt, f, "R-E3 cotas en paralelo desde la cara de referencia izquierda", N129, "alzado", "serie-x", Orientacion.Horizontal));
        }
        // R-E2 / R-E2b / R-E8: Ø de cada tramo (el del chavetero, en el corte, donde es circunferencia).
        for (var i = 0; i < p.Tramos.Count; i++)
        {
            var t = p.Tramos[i];
            var ajuste = i == p.TramoAjuste ? "h6" : null;
            if (p.Chavetero?.Tramo == i)
                l.Add(I($"D{i + 1}", TipoCota.Diametro, t.D, $"tramo {i + 1} (cilindro Ø{t.D}, con chavetero)",
                    "R-E2b Ø del tramo con chavetero en el corte A-A (vista circular)", N129, "corte A-A", ajusteEje: ajuste));
            else if (p.Rosca != null && i == p.Tramos.Count - 1)
                l.Add(I($"D{i + 1}", TipoCota.Lineal, t.D, $"tramo {i + 1} roscado {p.Rosca}", "R-E8 rosca exterior designada por su métrica", "UNE-EN ISO 6410-1", "alzado", o: Orientacion.Vertical, lado: Lado.Interior));
            else
                l.Add(I($"D{i + 1}", TipoCota.Lineal, t.D, $"tramo {i + 1} (cilindro Ø{t.D})", "R-E2 diámetro en vista longitudinal con símbolo Ø", N129, "alzado", o: Orientacion.Vertical, ajusteEje: ajuste, lado: Lado.Interior));
            if (i == p.TramoAjuste)
                l.Add(p.Chavetero?.Tramo == i
                    ? I($"S{i + 1}", TipoCota.Rugosidad, 0.8, $"asiento h6 del tramo {i + 1}", "R-G2 Ra 0,8 en superficies de ajuste de eje (rectificado), indicada en el corte", "UNE-EN ISO 1302", "corte A-A", ra: 0.8)
                    : I($"S{i + 1}", TipoCota.Rugosidad, 0.8, $"asiento h6 del tramo {i + 1}", "R-G2 Ra 0,8 en superficies de ajuste de eje (rectificado)", "UNE-EN ISO 1302", "alzado", ra: 0.8));
        }
        // R-E4 chaflanes y R-E5 radios de acuerdo.
        // En los ejes leídos de un modelo puede faltar el chaflán de un extremo o no haber redondeos (E-051).
        if (p.Chaflan > 0 && !p.SinChaflanIzq) l.Add(I("C1", TipoCota.Nota, p.Chaflan, "chaflán extremo izquierdo", "R-E4 chaflán por nota c×45°", N129, "alzado"));
        if (p.Chaflan > 0 && !p.SinChaflanDer) l.Add(I("C2", TipoCota.Nota, p.Chaflan, "chaflán extremo derecho", "R-E4 chaflán por nota c×45°", N129, "alzado"));
        if (p.Redondeo > 0)
        for (var i = 0; i < p.Tramos.Count - 1; i++)
            l.Add(I($"R{i + 1}", TipoCota.Radio, p.Redondeo, $"redondeo del escalón {i + 1}", "R-E5 radio de acuerdo con R", N129, "alzado"));
        // R-E9 ranura DIN 471.
        if (p.Ranura is { } rn)
        {
            l.Add(I("G1", TipoCota.Lineal, rn.M, "ranura DIN 471 (ancho m)", "R-E9 ranura para anillo: ancho", "DIN 471", "alzado", o: Orientacion.Horizontal, lado: Lado.Abajo));
            l.Add(I("G2", TipoCota.Lineal, rn.D2, "ranura DIN 471 (Ø de fondo d2)", "R-E9 ranura para anillo: Ø de fondo", "DIN 471", "alzado", o: Orientacion.Vertical, lado: Lado.Interior));
        }
        // R-E6 chavetero: largo y situación en alzado (serie bajo la vista); ancho y d − t1 en el corte.
        if (p.Chavetero is { } ch)
        {
            var r = p.Tramos[ch.Tramo].D / 2; var xc = p.CentroChavetero(ch);
            l.Add(I("K1", TipoCota.Lineal, ch.Largo, "chavetero (longitud)", "R-E6 chavetero: longitud en la vista principal", N129, "alzado", "serie-chavetero", Orientacion.Horizontal, lado: Lado.Abajo));
            l.Add(I("K2", TipoCota.Lineal, xc - ch.Largo / 2, "chavetero (situación)", "R-E6 situación desde la cara de referencia", N129, "alzado", "serie-chavetero", Orientacion.Horizontal, lado: Lado.Abajo));
            l.Add(I("K3", TipoCota.Lineal, ch.B, $"chavetero (ancho, chaveta {ch.B}×{ch.T1})", "R-E6 ancho del chavetero en el corte", "DIN 6885-1 / UNE 17102-1", "corte A-A", o: Orientacion.Horizontal));
            l.Add(I("K4", TipoCota.Lineal, 2 * r - ch.T1, $"chavetero (profundidad: d − t1, t1 = {ch.T1})", "R-E6 profundidad del chavetero como d − t1 en el corte", "DIN 6885-1 / UNE 17102-1", "corte A-A", o: Orientacion.Vertical));
        }
        l.Add(RugosidadGeneral());
        return l;
    }

    public static List<DimensionIntent> Brida(BridaParams p)
    {
        var l = new List<DimensionIntent>
        {
            // R-B2b: los Ø CONCÉNTRICOS (exterior, cubo) en el corte longitudinal, como cotas paralelas; en la vista circular
            // sus líneas de cota se cruzan en el centro (§16; detectado en 50/50 bridas). La vista circular queda como alternativa.
            I("D1", TipoCota.Lineal, p.D, "diámetro exterior", "R-B2b Ø concéntrico en el corte (en la vista circular se cruzarían)", N129, "corte A-A", o: Orientacion.Vertical, vistaAlt: "frontal"),
            // Agujero central: en el corte (con sus paredes y la rugosidad); si Inventor no permite el corte, en la frontal.
            I("D2", TipoCota.Lineal, p.DAgujero, "agujero central (ajuste)", "R-B3 agujero central con Ø y ajuste H7 en el corte", "UNE-EN ISO 286-1", "corte A-A", vistaAlt: "frontal", ajusteAgujero: "H7"),
        };
        if (p.DCubo is double dh)
            l.Add(I("D3", TipoCota.Lineal, dh, "diámetro del cubo", "R-B2b Ø concéntrico en el corte (en la vista circular se cruzarían)", N129, "corte A-A", o: Orientacion.Vertical, vistaAlt: "frontal"));
        l.Add(I("P1", TipoCota.Diametro, p.DPrimitivo, "circunferencia primitiva de taladros", "R-B4 Ø primitivo sobre línea de centros", N129, "frontal"));
        l.Add(p.DCajeado != null
            ? I("T1", TipoCota.Nota, p.DTaladro, $"taladros cajeados {p.N}×Ø{p.DTaladro}/Ø{p.DCajeado}", "R-B7 taladros cajeados por nota (Ø paso, Ø y profundidad de cajeado)", "DIN 974-1 / ISO 4762", "frontal")
            : I("T1", TipoCota.Nota, p.DTaladro, $"taladros pasantes {p.N}×Ø{p.DTaladro}", "R-B4 nota de taladros repetidos N× Ø", N129, "frontal"));
        l.Add(I("E1", TipoCota.Lineal, p.E, "espesor del disco", "R-B5 espesor en vista lateral", N129, "corte A-A", "serie-espesor", Orientacion.Horizontal));
        if (p.DCubo != null)
            l.Add(I("E2", TipoCota.Lineal, p.Altura, "altura total (disco + cubo)", "R-B5 altura total desde la misma cara de referencia", N129, "corte A-A", "serie-espesor", Orientacion.Horizontal));
        l.Add(I("S1", TipoCota.Rugosidad, 1.6, "agujero central H7", "R-G2 Ra 1,6 en agujeros con ajuste", "UNE-EN ISO 1302", "corte A-A", ra: 1.6));
        if (p.Chaflan > 0)   // las bridas leídas pueden no tener chaflán (E-059)
            l.Add(I("C1", TipoCota.Nota, p.Chaflan, "chaflán exterior", "R-B6 chaflán por nota c×45°", N129, "corte A-A"));
        if (p.ChaflanInterior > 0)
            l.Add(I("C2", TipoCota.Nota, p.ChaflanInterior, "chaflán del agujero", "R-B6 chaflán por nota c×45°", N129, "corte A-A"));
        l.Add(RugosidadGeneral());
        return l;
    }

    public static List<DimensionIntent> Casquillo(CasquilloParams p)
    {
        var l = new List<DimensionIntent>
        {
            I("C1", TipoCota.Lineal, p.L, "longitud total", "R-C3 longitud desde la cara de la valona", N129, "corte A-A", "serie-x", Orientacion.Horizontal),
            I("C2", TipoCota.Lineal, p.De, "diámetro exterior", "R-C2 Ø exterior en el corte", N129, "corte A-A", o: Orientacion.Vertical),
            p.SinAjuste
                ? I("C3", TipoCota.Lineal, p.Di, "agujero", "R-C2 Ø interior en el corte", N129, "corte A-A", o: Orientacion.Vertical)
                : I("C3", TipoCota.Lineal, p.Di, "agujero (ajuste)", "R-C2 Ø interior con ajuste H7", "UNE-EN ISO 286-1", "corte A-A", o: Orientacion.Vertical, ajusteAgujero: "H7"),
        };
        if (!p.SinAjuste)
            l.Add(I("S1", TipoCota.Rugosidad, 0.8, "agujero H7 (superficie de deslizamiento)", "R-G2 Ra 0,8 en el agujero de un casquillo", "UNE-EN ISO 1302", "corte A-A", ra: 0.8));
        if (p.Dv is double dv && p.Tv is double tv)
        {
            l.Add(I("C4", TipoCota.Lineal, dv, "diámetro de la valona", "R-C2 Ø de valona en el corte", N129, "corte A-A", o: Orientacion.Vertical));
            l.Add(I("C5", TipoCota.Lineal, tv, "espesor de la valona", "R-C3 espesor de valona desde la cara de referencia", N129, "corte A-A", "serie-x", Orientacion.Horizontal));
        }
        if (p.Chaflan > 0) l.Add(I("C6", TipoCota.Nota, p.Chaflan, "chaflanes", "R-C4 chaflanes por nota", N129, "corte A-A"));
        if (p.DEngrase is double de && p.XEngrase is double xe)
        {
            // §7: el taladro radial se acota donde se ve como circunferencia → exige la vista superior.
            l.Add(I("C7", TipoCota.Nota, de, "taladro de engrase (Ø)", "R-C5 Ø del taladro de engrase en la vista donde se ve como circunferencia (llamada)", N129, "superior"));
            l.Add(I("C8", TipoCota.Lineal, xe, "taladro de engrase (situación del eje)", "R-C5 situación del eje del taladro desde la cara de referencia", N129, "corte A-A", "serie-x", Orientacion.Horizontal));
        }
        l.Add(RugosidadGeneral());
        return l;
    }

    public static List<DimensionIntent> Escuadra(EscuadraParams p)
    {
        var l = new List<DimensionIntent>
        {
            I("F1", TipoCota.Lineal, p.Lh, "longitud del ala horizontal", "R-L2 ala horizontal desde la cara exterior del ala vertical", N129, "perfil", o: Orientacion.Horizontal),
            I("F2", TipoCota.Lineal, p.Lv, "altura del ala vertical", "R-L2 ala vertical desde la cara inferior", N129, "perfil", o: Orientacion.Vertical),
            I("F3", TipoCota.Lineal, p.T, "espesor del ala horizontal", "R-L2 espesor", N129, "perfil", o: Orientacion.Vertical),
            I("F4", TipoCota.Lineal, p.T, "espesor del ala vertical", "R-L2 espesor", N129, "perfil", o: Orientacion.Horizontal),
        };
        if (p.Ri > 0) l.Add(I("F5", TipoCota.Radio, p.Ri, "radio interior", "R-L2 radio interior con R", N129, "perfil"));
        var zs = p.Zs.Distinct().OrderBy(z => z).ToList();
        var xs = p.XsHorizontal.Distinct().OrderBy(x => x).ToList();
        for (var i = 0; i < xs.Count; i++)
            l.Add(I($"H{i + 1}", TipoCota.Lineal, xs[i], "taladro ala horizontal (situación X)", "R-L3 situación desde la cara exterior del ala vertical", N129, "planta", "serie-x-planta", Orientacion.Horizontal));
        for (var j = 0; j < zs.Count; j++)
            l.Add(I($"Z{j + 1}", TipoCota.Lineal, zs[j], "taladros (situación Z)", "R-L3 situación desde el canto de referencia", N129, "planta", "serie-z-planta", Orientacion.Vertical));
        l.Add(I("B1", TipoCota.Lineal, p.B, "anchura de la escuadra", "R-L4 anchura una sola vez", N129, "planta", "serie-z-planta", Orientacion.Vertical));
        l.Add(I("T1", TipoCota.Nota, p.DTaladro, "taladros del ala horizontal", "R-L4 nota de taladros iguales", N129, "planta"));
        var ys = p.YsVertical.Distinct().OrderBy(y => y).ToList();
        for (var i = 0; i < ys.Count; i++)
            l.Add(I($"V{i + 1}", TipoCota.Lineal, ys[i], "taladro ala vertical (situación Y)", "R-L3 situación desde la cara inferior", N129, "lateral", "serie-y-lateral", Orientacion.Vertical));
        // Pendiente (análisis §3): la situación Z se repite en planta y lateral; se mantiene hasta decidir con referencias.
        for (var j = 0; j < zs.Count; j++)
            l.Add(I($"W{j + 1}", TipoCota.Lineal, zs[j], "taladros ala vertical (situación Z)", "R-L3 situación desde el canto de referencia", N129, "lateral", "serie-z-lateral", Orientacion.Horizontal));
        l.Add(I("T2", TipoCota.Nota, p.DTaladro, "taladros del ala vertical", "R-L4 nota de taladros iguales", N129, "lateral"));
        l.Add(RugosidadGeneral());
        return l;
    }

    /// <summary>Plan de vistas de las familias en etapa 1: los roles que exigen sus intenciones (primera vista admisible de
    /// cada una), en el orden en que aparecen. En casquillos, el taladro de engrase exige la vista superior (§7).</summary>
    public static List<VistaPlan> PlanVistas(IReadOnlyList<DimensionIntent> intents, string principal,
        IReadOnlyDictionary<string, IReadOnlyCollection<Lado>>? ocupados = null)
    {
        var roles = new List<string> { principal };
        foreach (var r in intents.Where(i => i.VistasPermitidas.Count > 0 && i.VistasPermitidas[0] != "general").Select(i => i.VistasPermitidas[0]))
            if (!roles.Contains(r)) roles.Add(r);
        return roles.Select(r => new VistaPlan(r, r.StartsWith("corte"), r == principal ? "vista principal de la familia (§6)" : "exigida por " +
            string.Join(", ", intents.Where(i => i.VistasPermitidas.FirstOrDefault() == r).Select(i => i.Id)),
            ocupados != null && ocupados.TryGetValue(r, out var o) ? o : Array.Empty<Lado>())).ToList();
    }
}
