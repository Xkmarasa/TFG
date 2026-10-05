using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// PERF-4 (93ª): salto de peldaños en la escalada de hoja. El estimador predice qué tamaños
/// intermedios seguirán saturados (densidad = área de anotaciones escalada por el texto nuevo /
/// área libre) y devuelve cuántos peldaños subir. 1 = comportamiento actual.
/// </summary>
internal static class SheetEscalationPlannerTests
{
    // Escalera realista A3→A0: área útil nominal (margen 1 cm/lado) y altura de texto por tamaño.
    private static readonly SheetCandidate A2 = new((59.4 - 2) * (42.0 - 2), 0.50);
    private static readonly SheetCandidate A1 = new((84.1 - 2) * (59.4 - 2), 0.70);
    private static readonly SheetCandidate A0 = new((118.9 - 2) * (84.1 - 2), 1.00);
    private static readonly SheetCandidate[] FromA3 = { A2, A1, A0 };
    private const double A3TextCm = 0.35;

    public static void Run()
    {
        // Caso sano: pocas anotaciones — el siguiente tamaño ya promete → 1 peldaño (= hoy).
        // A2 libre = 2296−200 = 2096 cm²; 100 cm² × (0,5/0,35)² ≈ 204 → densidad ≈ 0,10 < 0,35.
        if (SheetEscalationPlanner.PlanRungs(100, 200, A3TextCm, FromA3) != 1)
            throw new Exception("Con densidad predicha sana, debía subir UN peldaño (comportamiento actual).");

        // Caso patológico (el Inkjet): cientos de cotas — A2 y A1 condenadas, directo a A0.
        // 900 cm²: A2 → 1837/1896 ≈ 0,97; A1 → 3600/4313 ≈ 0,83; A0 → 7347/9197 ≈ 0,80.
        // Ninguna promete → al mayor (3 peldaños) sin pagar los intermedios.
        if (SheetEscalationPlanner.PlanRungs(900, 400, A3TextCm, FromA3) != 3)
            throw new Exception("Con todos los tamaños condenados, debía saltar directo al mayor.");

        // Caso intermedio: A2 condenada pero A1 promete → 2 peldaños (salta solo A2).
        // 250 cm², ocupada 1500: A2 → 510/796 ≈ 0,64 (condenada); A1 → 1000/3213 ≈ 0,31 < 0,35 ✓.
        if (SheetEscalationPlanner.PlanRungs(250, 1500, A3TextCm, FromA3) != 2)
            throw new Exception("Con el primer tamaño condenado y el segundo prometedor, debía saltar un peldaño intermedio.");

        // Entradas degeneradas → siempre 1 (nunca romper la escalada por el estimador).
        if (SheetEscalationPlanner.PlanRungs(0, 100, A3TextCm, FromA3) != 1)
            throw new Exception("Sin área de anotaciones debía devolver 1.");
        if (SheetEscalationPlanner.PlanRungs(100, 100, 0, FromA3) != 1)
            throw new Exception("Sin altura de texto debía devolver 1.");
        if (SheetEscalationPlanner.PlanRungs(100, 100, A3TextCm, Array.Empty<SheetCandidate>()) != 1)
            throw new Exception("Sin candidatos debía devolver 1.");

        // La ocupación puede superar el área de una candidata (papel que ni llega): se salta.
        if (SheetEscalationPlanner.PlanRungs(100, 2200, A3TextCm, FromA3) < 2)
            throw new Exception("Una candidata sin área libre no puede ser la elegida.");

        // ── S1.1 (29ª): ¿el crecimiento de hoja COMPRA ESCALA? (ruido vs información) ────────
        // Peldaños de la norma (subconjunto realista de LayoutScales, de lejos a cerca).
        var rungs = new[] { 0.05, 0.1, 0.2, 0.5, 1.0, 2.0 };
        var sqrt2 = Math.Sqrt(2.0); // razón de lado A(n)→A(n−1)

        // El caso REAL Placa Riostra (S0/29ª), con las escalas ASENTADAS del repeat de S1
        // (medidas en la 3ª corrida de la A/B): dos ortogonales a 0,2 con bruta 0,512 — la
        // hoja mayor da 0,5 ⇒ el crecimiento que S1 evitó COMPRA escala (el patrón E03).
        if (!SheetEscalationPlanner.GrowthBuysScale(
                new[] { 0.2, 0.2 }, 0.512, sqrt2, rungs, out var eff, out var predicted)
            || Math.Abs(eff - 0.2) > 1e-9 || Math.Abs(predicted - 0.5) > 1e-9)
            throw new Exception("Placa Riostra asentada (0,2·0,2, bruta 0,512): crecer debía comprar escala 0,5.");

        // Y el estado REAL de la 4ª corrida (una vista sana a 0,5 y la PEOR comprimida a
        // 0,315): la moda empataba y escondía a la dañada — el criterio mira la PEOR vista.
        // 0,5 ≥ 0,315×√2 (=0,445) ⇒ crecer paga su paso ⇒ dispara.
        if (!SheetEscalationPlanner.GrowthBuysScale(
                new[] { 0.315, 0.5 }, 0.512, sqrt2, rungs, out eff, out predicted)
            || Math.Abs(eff - 0.2) > 1e-9 || Math.Abs(predicted - 0.5) > 1e-9)
            throw new Exception("Placa Riostra (0,315·0,5, bruta 0,512): la peor vista debía disparar el crecimiento.");

        // El caso E03 (nominal que sube de peldaño): vistas a la nominal 0,05 (1:20), bruta
        // 0,085 — ×√2 cruza a 0,12 ⇒ peldaño 0,1 (1:10) > 0,05 ⇒ información.
        if (!SheetEscalationPlanner.GrowthBuysScale(
                new[] { 0.05, 0.05, 0.05 }, 0.085, sqrt2, rungs, out _, out predicted)
            || Math.Abs(predicted - 0.1) > 1e-9)
            throw new Exception("Bruta que cruza peldaño al crecer (E03): debía comprar escala 1:10.");

        // RUIDO: vistas a la nominal (0,5; una con recorte del 4 % que NO debe bajar peldaño)
        // y bruta 0,55 — ×√2 = 0,78, mismo peldaño 0,5 ⇒ crecer solo engordaría el texto.
        if (SheetEscalationPlanner.GrowthBuysScale(
                new[] { 0.5, 0.48, 0.5 }, 0.55, sqrt2, rungs, out eff, out _) ||
            Math.Abs(eff - 0.5) > 1e-9)
            throw new Exception("Mismo peldaño en la hoja mayor: el crecimiento es ruido, no debía cederse.");

        // Cruce MARGINAL de peldaño (falso positivo cazado en la 4ª corrida): plano a 1:25 con
        // la hoja mayor a 1:20 — 0,05 < 0,04×√2 (=0,0566) ⇒ el crecimiento no paga su paso.
        if (SheetEscalationPlanner.GrowthBuysScale(
                new[] { 0.04, 0.04 }, 0.049, sqrt2, new[] { 0.02, 0.04, 0.05, 0.1, 0.2, 0.5 }, out _, out _))
            throw new Exception("Cruce marginal 1:25→1:20: el crecimiento no rinde su paso, no debía ceder.");

        // Entradas degeneradas ⇒ false (sin señal, el comportamiento en producción no cambia).
        if (SheetEscalationPlanner.GrowthBuysScale(new[] { 0.0, -1.0 }, 0.5, sqrt2, rungs, out _, out _) ||
            SheetEscalationPlanner.GrowthBuysScale(new[] { 0.2 }, 0, sqrt2, rungs, out _, out _) ||
            SheetEscalationPlanner.GrowthBuysScale(new[] { 0.2 }, 0.5, 1.0, rungs, out _, out _) ||
            SheetEscalationPlanner.GrowthBuysScale(new[] { 0.2 }, 0.5, sqrt2, Array.Empty<double>(), out _, out _))
            throw new Exception("Entrada degenerada: GrowthBuysScale debía devolver false.");

        // Por debajo del peldaño mínimo, todo cae al mínimo ⇒ nunca hay ganancia falsa.
        if (SheetEscalationPlanner.GrowthBuysScale(new[] { 0.01 }, 0.02, sqrt2, rungs, out _, out _))
            throw new Exception("Bruta bajo el peldaño mínimo: no hay peldaño superior que ganar.");

        // ── S3 (30ª): el criterio de PARADA — «crecer solo si ALIVIA A LA COTA CULPABLE».
        // Los casos son los NÚMEROS REALES que midió la traza [S2]/[S3] en las corridas
        // `20260806_122838` y `_124659` (dry-run), no ejemplos inventados.
        //
        // P008, cota '266,9mm' fuera de hoja: al crecer A3→A2 su coste SUBE (15764 → 23146) ⇒
        // crecer otra vez no la va a arreglar: STOP en el PRIMER salto inútil.
        if (SheetEscalationPlanner.GrowthRelievedPressure(15764, 23146))
            throw new Exception("P008 A3→A2: la culpable empeora ⇒ debía parar ya en A2.");
        // ⚠️ El caso que obligó a seguir a LA COTA y no al agregado: en ese mismo salto el
        // RECUENTO bajaba (2→1, se resolvió un solape) y con el criterio agregado el veredicto
        // era «alivió» — se paraba solo en A0, con ahorro CERO. La culpable manda.
        //
        // El plano de las '1800mm': 12188 → 11603 alivia (sigue) · 11603 → 16773 NO (para).
        if (!SheetEscalationPlanner.GrowthRelievedPressure(12188, 11603))
            throw new Exception("Coste de la culpable a la baja ⇒ alivió, no se para.");
        if (SheetEscalationPlanner.GrowthRelievedPressure(11603, 16773))
            throw new Exception("Coste de la culpable al alza ⇒ STOP.");
        // La culpable DESAPARECIÓ de las presiones ⇒ el crecimiento la resolvió (la estructura
        // del canario: su peor cota de 171 ya no figura tras crecer) ⇒ sigue.
        if (!SheetEscalationPlanner.GrowthRelievedPressure(171, null))
            throw new Exception("Si la culpable ya no figura, el crecimiento la resolvió.");
        // Mismo coste EXACTO ⇒ no alivió (no hay ganancia que justifique otra hoja).
        if (SheetEscalationPlanner.GrowthRelievedPressure(4000, 4000))
            throw new Exception("Coste idéntico ⇒ no alivió.");
        // Sin medida previa no se juzga: comportamiento de siempre (seguir).
        if (!SheetEscalationPlanner.GrowthRelievedPressure(0, 9999))
            throw new Exception("Sin medida previa no se puede parar: se sigue como siempre.");

        Console.WriteLine("Pruebas del planificador de escalada de hoja (PERF-4, 93ª + S1.1, 29ª + S3, 30ª): OK");
    }
}
