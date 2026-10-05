namespace InventorDrawingAutomation.Core.Layout;

// ─────────────────────────────────────────────────────────────────────────────
//  PERF-4 (93ª) — SALTO DE PELDAÑOS EN LA ESCALADA DE HOJA.
//
//  El caso medido (Inkjet 29-07): una pieza patológica repite el pipeline COMPLETO
//  (retrieve → dedup → radiales → detalles, todo COM × cotas) una vez por tamaño de hoja,
//  A3→A2→A1→A0 — 5 vueltas donde las intermedias estaban condenadas de antemano: con el área
//  de anotaciones medida en la vuelta actual se puede PREDECIR qué tamaños seguirán saturados
//  y saltar directamente al primero que promete.
//
//  Es un ESTIMADOR, no un oráculo — por eso:
//   · La predicción usa el criterio de saturación del delineante que ya existe
//     (AnnotationDensity.DenseThreshold): nada de números nuevos inventados (D7).
//   · Es CONSERVADOR por construcción: el área ocupada por vistas se asume constante (en la
//     hoja mayor la figura puede reescalarse al alza → el área libre real será MENOR que la
//     estimada → la densidad predicha aquí es un SUELO → si ni siquiera este optimismo salva
//     un tamaño, ese tamaño está condenado con más razón).
//   · Devuelve 1 (= el peldaño siguiente, comportamiento actual EXACTO) ante cualquier entrada
//     degenerada.
//  Cambia la elección de hoja → va tras interruptor y su activación exige corrida A/B.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Un tamaño de hoja candidato por encima del actual: su área útil (borde menos
/// márgenes) y la altura de texto de cota que le corresponde.</summary>
public readonly record struct SheetCandidate(double InnerAreaCm2, double TextHeightCm);

public static class SheetEscalationPlanner
{
    /// <summary>
    /// Cuántos peldaños subir en la escalada: 1 = el siguiente tamaño (comportamiento actual);
    /// &gt;1 salta los tamaños cuya densidad de anotaciones PREDICHA sigue saturada.
    /// </summary>
    /// <param name="annotationAreaCm2">Área total de las cajas de texto medidas en la hoja actual.</param>
    /// <param name="occupiedAreaCm2">Área ocupada por vistas y tablas en la hoja actual (se asume
    /// constante en las mayores — conservador, ver cabecera).</param>
    /// <param name="currentTextHeightCm">Altura de texto de cota de la hoja actual (el texto crece
    /// con la hoja: las cajas crecen con el cuadrado de la razón de alturas).</param>
    /// <param name="largerSizes">Tamaños por encima del actual, en orden ascendente.</param>
    /// <param name="targetDensity">Densidad a partir de la cual un tamaño se considera aún
    /// saturado (default: el umbral del delineante, <see cref="AnnotationDensity.DenseThreshold"/>).</param>
    public static int PlanRungs(
        double annotationAreaCm2, double occupiedAreaCm2, double currentTextHeightCm,
        IReadOnlyList<SheetCandidate> largerSizes,
        double targetDensity = AnnotationDensity.DenseThreshold)
    {
        if (largerSizes.Count == 0 || annotationAreaCm2 <= 0 || currentTextHeightCm <= 0 ||
            targetDensity <= 0)
            return 1;

        for (var i = 0; i < largerSizes.Count; i++)
        {
            var c = largerSizes[i];
            var free = c.InnerAreaCm2 - occupiedAreaCm2;
            if (free <= 0) continue; // ni el papel llega: este tamaño no promete

            var textScale = c.TextHeightCm <= 0 ? 1.0 : c.TextHeightCm / currentTextHeightCm;
            var predictedAnnotationArea = annotationAreaCm2 * textScale * textScale;
            if (predictedAnnotationArea / free <= targetDensity)
                return i + 1; // primer tamaño que promete: se salta directo a él
        }

        // Ninguno promete: directo al mayor (hoy la escalada acabaría allí igual, tras pagar
        // el pipeline completo en cada peldaño intermedio condenado).
        return largerSizes.Count;
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  S1.1 (29ª) — ¿EL CRECIMIENTO DE HOJA COMPRA ESCALA? (ruido vs información)
    //
    //  El hallazgo que lo exige (S0, 29ª): S1 evitó el crecimiento de `Placa Riostra` (A2→A3)
    //  y el plano quedó a 1:5 donde la hoja mayor lo dibujaba a 1:2 — el patrón E03 otra vez
    //  (allí, evitar crecer dejó la estructura a 1:23 donde crecer daba 1:12; Document 90→85).
    //  Y el matiz que cambió el diseño: el DISPARADOR del crecimiento («0 conflictos · 1 cota
    //  al borde») era indistinguible del caso hipersensible de S2 — ruido e información no se
    //  separan por el disparador, se separan por el RESULTADO: ¿re-escala el dibujo al crecer?
    //
    //  Dos vías de ganancia, y las dos pasan por aquí:
    //   · La NOMINAL sube de peldaño en la hoja mayor (E03: bruta×lado cruza 1:20→1:10).
    //   · La EFECTIVA recupera la nominal (Placa Riostra: las vistas iban REDUCIDAS por celda
    //     a 0,2 con nominal 0,5 — la nominal del bucle miente justo en el caso que importa;
    //     por eso la entrada es la escala efectiva de las vistas, no la del bucle).
    //  El listón es el PASO DE HOJA (≈√2 lineal, ISO 216) sobre la PEOR vista — nada de
    //  umbrales inventados (D7): un crecimiento que rinde menos que su propio paso es ruido.
    //  Conservador por construcción: entrada degenerada o sin señal ⇒ false (S1 actúa como
    //  hoy, que es el comportamiento en producción).
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// S1.1: ¿crecer de hoja re-escalaría el dibujo lo bastante como para pagar el crecimiento?
    /// UN solo criterio, con ancla NO inventada (D7): dispara si el peldaño normalizado que la
    /// hoja mayor puede dibujar da a la PEOR vista al menos la ganancia lineal de UN PASO DE
    /// HOJA (predicha ≥ peor × razón-de-lado; la razón A(n)→A(n−1) es ≈√2 por ISO 216). Un
    /// crecimiento que rinde menos que su propio paso es ruido: solo engorda hoja y texto.
    /// Cubre las dos vías reales medidas en la 29ª:
    ///  · vista COMPRIMIDA por celda que la hoja mayor restaura (Placa Riostra: peor 0,315 con
    ///    predicha 0,5 → 0,5 ≥ 0,315×1,44 ⇒ dispara);
    ///  · bruta que CRUZA peldaño con margen (el patrón E03: peor 0,05, predicha 0,1 ⇒ dispara).
    /// Y rechaza los dos falsos positivos que las corridas de la A/B destaparon:
    ///  · cruce MARGINAL de peldaño (plano a 1:25 con predicha 1:20 → 0,05 &lt; 0,04×1,43 ⇒ NO);
    ///  · recorte leve por celda (peor 0,48 con predicha 0,5 ⇒ NO).
    /// La MODA no interviene: escondía a la vista dañada tras las sanas (el mismo error del eje
    /// agregado, a escala de plano, y el empate 0,315/0,5 caía en el punto medio geométrico
    /// entre peldaños) — la señal es la PEOR vista, que es la que el juez acaba viendo.
    /// </summary>
    /// <param name="effectiveViewScales">Escalas EFECTIVAS de las vistas ortogonales tal y
    /// como están en la hoja (post-reducción por celda), no la nominal del bucle.</param>
    /// <param name="rawOrthoScale">Escala BRUTA que la hoja actual permite (border real).</param>
    /// <param name="linearGrowthRatio">Razón de LADO entre la hoja mayor y la actual
    /// (√(área mayor/área actual); A3→A2 ≈ √2).</param>
    /// <param name="standardScales">Peldaños normalizados de la norma (LayoutScales).</param>
    /// <param name="effectiveRung">Peldaño más cercano a la PEOR vista (0 si no hay señal).</param>
    /// <param name="predictedRung">Peldaño alcanzable en la hoja mayor (0 si no hay señal).</param>
    public static bool GrowthBuysScale(
        IReadOnlyList<double> effectiveViewScales, double rawOrthoScale, double linearGrowthRatio,
        IReadOnlyList<double> standardScales, out double effectiveRung, out double predictedRung)
    {
        effectiveRung = predictedRung = 0;
        if (effectiveViewScales == null || rawOrthoScale <= 0 || linearGrowthRatio <= 1.0 ||
            standardScales == null || standardScales.Count == 0)
            return false;

        var worst = 0.0;
        foreach (var s in effectiveViewScales)
            if (s > 0 && (worst == 0 || s < worst))
                worst = s;
        if (worst <= 0) return false;

        // Peldaño ALCANZABLE en la hoja mayor: el mayor estándar ≤ bruta×razón. Sin ninguno
        // por debajo no hay peldaño demostrable que ganar (un fallback al mínimo MENTIRÍA:
        // prometería una escala que la hoja mayor no puede dibujar).
        var reachable = rawOrthoScale * linearGrowthRatio;
        foreach (var rung in standardScales)
            if (rung > 0 && rung <= reachable && rung > predictedRung)
                predictedRung = rung;
        if (predictedRung <= 0) return false;

        effectiveRung = NearestRung(worst, standardScales);
        // El crecimiento debe rendir al menos su propio paso sobre la peor vista.
        return predictedRung >= worst * linearGrowthRatio * (1 - 1e-9);
    }

    /// <summary>
    /// 🛑 **S3 (30ª): el criterio de PARADA de la escalada — «crecer solo si ALIVIA».**
    ///
    /// **De dónde sale (dato, no intuición)**: la traza `[S2]` midió 18 crecimientos en dos
    /// proyectos y destapó que en los casos caros **crecer NO reduce la presión que lo motivó**
    /// — P008 (cota `266,9 mm` fuera de hoja) va **15764 → 23146 → 19923** por A2→A1→A0 (¡el
    /// primer salto la EMPEORA!) y el plano de las `1800 mm` va 12037 → 11603 → 16283. Son
    /// pipelines completos gastados contra un problema que la hoja no puede arreglar: una cota
    /// cuya GEOMETRÍA dibujada no cabe no se mete en hoja por agrandar la hoja.
    ///
    /// **El criterio, sin knobs** (formulación del usuario, 30ª): se mide la presión ANTES de
    /// crecer y DESPUÉS; si no BAJA, se detiene la escalada. Dos señales, y basta con que UNA
    /// mejore para seguir (conservador a propósito: la duda favorece al comportamiento actual):
    ///  · el **coste máximo** de la presión (la cota que peor lo pasa — la señal que P008 hace
    ///    subir), y
    ///  · el **recuento** de presión (`SpacePressure`), por si el pico se reparte entre varias.
    ///
    /// **Qué NO es**: no es un umbral (no hay número que elegir), no juzga el DISPARADOR sino
    /// el RESULTADO —la regla de S0— y **no toca la vía de S1.1**: aquel permite crecer cuando
    /// el crecimiento compra ESCALA (información), y esa rama se evalúa antes y aparte. S3 solo
    /// frena la escalada que ya demostró no aliviar nada.
    /// </summary>
    /// **La unidad de juicio es LA COTA, no el agregado — y está medido por qué** (dry-run del
    /// canario, 30ª): con el agregado (máximo global + recuento) el criterio disparaba TARDE —
    /// en P008 solo al llegar a A0, cuando ya no quedan hojas y el ahorro es cero, porque el
    /// recuento bajaba (2→1: se resolvió un solape) mientras la cota culpable EMPEORABA
    /// (15764→23146). Siguiendo a la cota, se para en el primer salto que no la arregla.
    /// </summary>
    /// <param name="beforeWorstCost">Coste de la cota que MOTIVÓ el crecimiento (la peor).</param>
    /// <param name="afterCostOfSameDim">Coste de ESA MISMA cota tras crecer, o null si ya no
    /// figura entre las presiones (desapareció ⇒ el crecimiento la resolvió).</param>
    /// <returns>true si el crecimiento ALIVIÓ a la cota culpable ⇒ la escalada puede seguir;
    /// false ⇒ crecer otra vez no la va a arreglar: STOP.</returns>
    public static bool GrowthRelievedPressure(double beforeWorstCost, double? afterCostOfSameDim)
    {
        // Sin medida previa no se puede juzgar: se sigue como siempre (conservador).
        if (beforeWorstCost <= 0) return true;
        // La culpable ya no figura entre las presiones: el crecimiento la resolvió.
        if (afterCostOfSameDim is not { } after) return true;
        // Sigue ahí: solo cuenta como alivio si su coste BAJÓ de verdad.
        return after < beforeWorstCost * (1 - 1e-9);
    }

    /// <summary>Peldaño estándar más cercano en distancia GEOMÉTRICA (|ln(s/peldaño)|);
    /// empate → el mayor. Solo informativo (trazas): el disparo no depende de él.</summary>
    private static double NearestRung(double scale, IReadOnlyList<double> standardScales)
    {
        var best = standardScales[0];
        var bestDist = double.MaxValue;
        foreach (var rung in standardScales)
        {
            if (rung <= 0) continue;
            var dist = Math.Abs(Math.Log(scale / rung));
            if (dist < bestDist - 1e-12 || (Math.Abs(dist - bestDist) <= 1e-12 && rung > best))
            {
                best = rung;
                bestDist = dist;
            }
        }
        return best;
    }

}
