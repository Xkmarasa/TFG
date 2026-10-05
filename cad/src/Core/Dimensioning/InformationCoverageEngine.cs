using InventorDrawingAutomation.Core.Features;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Estado de cobertura de una característica fabricable (20ª entrega — la matriz).</summary>
public enum CoverageStatus
{
    /// <summary>Existe cota cuyo valor empareja la característica (heurística de VALOR — se
    /// declara como tal, jamás como asociación demostrada; la asociación real es F5).</summary>
    Covered,
    /// <summary>Parte de la información existe (p. ej. el Ø sí, la posición no).</summary>
    Partial,
    /// <summary>La característica está detectada y ninguna cota la expresa.</summary>
    Missing,
    /// <summary>No hay señal suficiente para afirmar nada (D7: no se inventa).</summary>
    NoSignal,
}

/// <summary>Una fila de la MATRIZ DE COBERTURA (20ª entrega): característica fabricable →
/// vista necesaria → cota necesaria → referencia → ¿cubierta? — con la EVIDENCIA de por qué se
/// afirma. Es la entrada del DimensionPlan: antes de generar o quitar nada, saber QUÉ falta y
/// QUÉ sobra deja de ser opinión.</summary>
public sealed record CoverageRow(
    string Feature,
    string RequiredView,
    string RequiredDims,
    string Reference,
    CoverageStatus Status,
    string Evidence,
    /// <summary>Las vistas que PUEDEN mostrar esta información (21ª iteración, tras la
    /// refutación de la Lateral): null = cualquiera; una lista = solo esas — y si en la
    /// composición solo queda una de ellas, esa vista queda PROTEGIDA por dato. Es lo que el
    /// veredicto visual del usuario sabía y el modelo no: el espesor no vive en cualquier
    /// vista, vive en las que muestran su eje.</summary>
    IReadOnlyList<string>? AllowedViews = null,
    /// <summary>El valor característico (cm) para el emparejamiento cota↔característica de la
    /// reasignación (21ª-bis). null = sin valor emparejable.</summary>
    double? ValueCm = null);

/// <summary>La matriz completa de un plano, con el resumen para el log `[Cobertura]`.</summary>
public sealed record CoverageMatrix(IReadOnlyList<CoverageRow> Rows)
{
    public int CoveredCount => Rows.Count(r => r.Status == CoverageStatus.Covered);
    public int MissingCount => Rows.Count(r => r.Status == CoverageStatus.Missing);
    public int PartialCount => Rows.Count(r => r.Status == CoverageStatus.Partial);

    public string Summary() =>
        Rows.Count == 0
            ? "sin características con señal — nada que afirmar"
            : $"caracteristicas={Rows.Count} · cubiertas={CoveredCount} · " +
              $"parciales={PartialCount} · sin_cubrir={MissingCount}" +
              (MissingCount > 0
                  ? $" [{string.Join(" · ", Rows.Where(r => r.Status == CoverageStatus.Missing).Select(r => r.Feature))}]"
                  : "");
}

/// <summary>
/// 🧮 MATRIZ DE COBERTURA DE INFORMACIÓN (20ª entrega — el paso 9 del orden único): para cada
/// característica FABRICABLE con señal real (agujeros · espesor · envolvente), qué vista debe
/// documentarla, qué cota necesita, desde qué referencia, y si el plano actual la CUBRE.
///
/// **El porqué (la secuencia de la 20ª)**: la Frontal no se puede «apagar» — sus cotas tienen
/// que ir a algún sitio, y eso es decisión de DimensionPlan, no de vistas. Esta matriz es la
/// herramienta que convierte «quitar una vista» en una DEMOSTRACIÓN: *todas las cotas
/// necesarias de Frontal pueden representarse equivalente-o-mejor en Lateral/Superior* se
/// comprueba fila a fila, no a ojo.
///
/// **v1 HONESTA — sus límites declarados**: la única asociación cota↔característica disponible
/// hoy es el EMPAREJAMIENTO POR VALOR (con tolerancia): se declara en la evidencia de cada fila
/// («valor emparejado», estilo N3) y JAMÁS se presenta como asociación demostrada — la
/// asociación real cota↔feature es exactamente el bloqueo de F5/PENDIENTES. Sin señal de una
/// característica, su fila dice NoSignal: no se inventa (D7). Puro, determinista, sin COM;
/// el consumo que cambie salida queda gated a corrida (disciplina de la casa).
/// </summary>
public static class InformationCoverageEngine
{
    /// <summary>Tolerancia relativa del emparejamiento por valor (1 % — el redondeo de texto de
    /// cota habitual). Es EL parámetro de la heurística: si se afina, se afina aquí.</summary>
    public const double ValueMatchTolerance = 0.01;

    /// <summary>Proporción mínima entre la dimensión mediana y la mínima de la envolvente para
    /// que una pieza NO-chapa cuente como PLACA (y su espesor exija vista). 4:1 = una placa de
    /// 80×80×20 aún no lo es; una de 80×80×8 sí. Parámetro declarado de la heurística.</summary>
    public const double PlateAspectRatio = 4.0;

    // ── Qué vistas canónicas MUESTRAN cada eje del modelo (la proyección de siempre):
    // Frontal/Trasera → X-Z · Lateral → Y-Z · Superior → X-Y.
    private static readonly string[] VistasEjeX = { "Frontal", "Trasera", "Superior" };
    private static readonly string[] VistasEjeY = { "Lateral", "Superior" };
    private static readonly string[] VistasEjeZ = { "Frontal", "Trasera", "Lateral" };

    private static string[] VistasDeEje(string eje) => eje switch
    {
        "X" => VistasEjeX,
        "Y" => VistasEjeY,
        _ => VistasEjeZ,
    };

    /// <param name="holes">Agujeros reconocidos (señal 3D real).</param>
    /// <param name="holeRoundViewName">Vista donde los taladros se ven redondos (la decisión de
    /// `HoleViewSelector` traducida a nombre de vista) — null si no la hay.</param>
    /// <param name="envelopeCm">Envolvente (X·Y·Z) en cm — el tamaño total que la acotación
    /// general debe expresar; null sin señal.</param>
    /// <param name="thicknessMm">Espesor de chapa (mm); null si no es chapa o sin señal.</param>
    /// <param name="keptDimensionValuesCm">Valores de las cotas CONSERVADAS del plano (cm,
    /// espacio de modelo). null = sin lectura de cotas ⇒ todo queda NoSignal.</param>
    public static CoverageMatrix Build(
        IReadOnlyList<HoleFeature>? holes,
        string? holeRoundViewName,
        (double X, double Y, double Z)? envelopeCm,
        double? thicknessMm,
        IReadOnlyList<double>? keptDimensionValuesCm)
    {
        var rows = new List<CoverageRow>();
        var sinCotas = keptDimensionValuesCm == null;

        // ── AGUJEROS: Ø + posición, en la vista donde se ven redondos (la regla del oficio,
        // validada por el humano de Fijacion 80). Agrupados por diámetro (un patrón de 4×Ø12 es
        // UNA característica con multiplicidad, no cuatro filas).
        foreach (var grupo in (holes ?? Array.Empty<HoleFeature>())
                 .GroupBy(h => Math.Round(h.DiameterCm, 3)).OrderByDescending(g => g.Key))
        {
            var etiqueta = $"agujero Ø{grupo.Key * 10:0.#} mm" + (grupo.Count() > 1 ? $" (×{grupo.Count()})" : "");
            var vista = holeRoundViewName ?? "(vista de eje del taladro)";
            var vistasAgujero = holeRoundViewName != null ? new[] { holeRoundViewName } : null;
            if (sinCotas)
            {
                rows.Add(new CoverageRow(etiqueta, vista, "Ø + posición", "centro/patrón",
                    CoverageStatus.NoSignal, "sin lectura de cotas — no se afirma", vistasAgujero, grupo.Key));
                continue;
            }
            // Ø directo o RADIO (la mitad): la primera lectura real (P100, 04-08) enseñó que el
            // anillo se acota como R y el emparejamiento solo-Ø daba un falso «sin cubrir»
            // mientras el QA real (`cobertura_agujeros_pct`) decía 100.
            var comoDiametro = keptDimensionValuesCm!.Any(v => Matches(v, grupo.Key));
            var comoRadio = !comoDiametro && keptDimensionValuesCm!.Any(v => Matches(v, grupo.Key / 2.0));
            rows.Add(new CoverageRow(etiqueta, vista, "Ø + posición", "centro/patrón",
                comoDiametro || comoRadio ? CoverageStatus.Partial : CoverageStatus.Missing,
                comoDiametro || comoRadio
                    ? $"Ø: valor emparejado ({grupo.Key * 10:0.#} mm{(comoRadio ? ", como RADIO" : "")}, heurística de valor) · posición: sin asociación disponible (F5)"
                    : $"ninguna cota conservada empareja Ø{grupo.Key * 10:0.#} mm (ni como radio)",
                vistasAgujero, grupo.Key));
        }

        // ── ESPESOR (chapa): la información de la vista Lateral del veredicto de la 19ª. El
        // nombre de vista es CANÓNICO (tiene que casar con la composición); el matiz
        // «perpendicular a la cara» vive en la referencia.
        if (thicknessMm is { } espesor && espesor > 0)
        {
            if (sinCotas)
                rows.Add(new CoverageRow($"espesor {espesor:0.#} mm", "Lateral",
                    "espesor", "cara de apoyo (perpendicular)", CoverageStatus.NoSignal,
                    "sin lectura de cotas — no se afirma", new[] { "Lateral" }, espesor / 10.0));
            else
            {
                var cubierto = keptDimensionValuesCm!.Any(v => Matches(v, espesor / 10.0));
                rows.Add(new CoverageRow($"espesor {espesor:0.#} mm", "Lateral",
                    "espesor", "cara de apoyo (perpendicular)",
                    cubierto ? CoverageStatus.Covered : CoverageStatus.Missing,
                    cubierto ? "valor emparejado (heurística de valor)"
                             : "ninguna cota conservada empareja el espesor — o vive solo en la nota de chapa",
                    new[] { "Lateral" }, espesor / 10.0));
            }
        }

        // ── 🆕 ESPESOR DE PLACA no-chapa (21ª iteración — la refutación de la Lateral hecha
        // característica): una pieza cuya dimensión mínima es ≥4× menor que la mediana ES una
        // placa, y su espesor EXIGE una vista que muestre ese eje. Es lo que el humano de
        // Fijacion 80 sabía (conserva la Lateral) y la matriz v1 no modelaba — por eso el
        // veredicto «Lateral suprimible» salió mal. Con `AllowedViews` por eje, la ÚLTIMA vista
        // compuesta que muestre el espesor queda protegida POR DATO.
        if (thicknessMm is null && envelopeCm is { } envPlaca)
        {
            var ejes = new[] { (envPlaca.X, "X"), (envPlaca.Y, "Y"), (envPlaca.Z, "Z") }
                .Where(e => e.Item1 > 0).OrderBy(e => e.Item1).ToList();
            if (ejes.Count == 3 && ejes[1].Item1 / ejes[0].Item1 >= PlateAspectRatio)
            {
                var (grosor, ejeGrosor) = ejes[0];
                var vistasGrosor = VistasDeEje(ejeGrosor);
                var vistaTxt = $"vista que muestre el eje {ejeGrosor}";
                if (sinCotas)
                    rows.Add(new CoverageRow($"espesor de placa {grosor * 10:0.#} mm", vistaTxt,
                        "espesor", "cara de apoyo", CoverageStatus.NoSignal,
                        "sin lectura de cotas — no se afirma", vistasGrosor, grosor));
                else
                {
                    var cubierto = keptDimensionValuesCm!.Any(v => Matches(v, grosor));
                    rows.Add(new CoverageRow($"espesor de placa {grosor * 10:0.#} mm", vistaTxt,
                        "espesor", "cara de apoyo",
                        cubierto ? CoverageStatus.Covered : CoverageStatus.Missing,
                        (cubierto ? "valor emparejado (heurística de valor)"
                                  : "el espesor de la placa no aparece en ninguna cota conservada") +
                        $" · placa por proporción {ejes[1].Item1 / ejes[0].Item1:0.#}:1 (≥{PlateAspectRatio})",
                        vistasGrosor, grosor));
                }
            }
        }

        // ── ENVOLVENTE: los tres ejes del tamaño total (la señal que E9 aprendió a la mala —
        // con una sola orientación el tercer eje no se puede acotar).
        if (envelopeCm is { } env)
        {
            foreach (var (valor, eje) in new[] { (env.X, "X"), (env.Y, "Y"), (env.Z, "Z") })
            {
                if (valor <= 0) continue;
                var vistasEje = VistasDeEje(eje);
                if (sinCotas)
                {
                    rows.Add(new CoverageRow($"envolvente {eje} ({valor * 10:0.#} mm)",
                        $"cualquier vista que muestre el eje {eje}", "longitud total", "cara extrema",
                        CoverageStatus.NoSignal, "sin lectura de cotas — no se afirma", vistasEje, valor));
                    continue;
                }
                var cubierto = keptDimensionValuesCm!.Any(v => Matches(v, valor));
                rows.Add(new CoverageRow($"envolvente {eje} ({valor * 10:0.#} mm)",
                    $"cualquier vista que muestre el eje {eje}", "longitud total", "cara extrema",
                    cubierto ? CoverageStatus.Covered : CoverageStatus.Missing,
                    cubierto ? "valor emparejado (heurística de valor)"
                             : "el tamaño total de este eje no aparece en ninguna cota conservada",
                    vistasEje, valor));
            }
        }

        return new CoverageMatrix(rows);
    }

    private static bool Matches(double dimValueCm, double featureValueCm) =>
        featureValueCm > 0 &&
        Math.Abs(dimValueCm - featureValueCm) <= featureValueCm * ValueMatchTolerance;
}
