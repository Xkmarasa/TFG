using InventorDrawingAutomation.Core.BehaviourQA;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del GATE DE COMPORTAMIENTO (R1 de la auditoría 94ª, hallazgo F-01).
///
/// ⭐ Los casos 1-3 NO son inventados: son las **tres corridas reales** de Soportación que están en
/// `output/`, con sus ejes medidos con `--comparar-decisiones`. Son literalmente el criterio de
/// aceptación de R1 — «el gate debe rechazar las dos A/B ya revertidas y aceptar la referencia» — así
/// que si alguien afloja el gate, este bloque se pone rojo con los datos que lo motivaron.
/// </summary>
internal static class BehaviourBaselineTests
{
    // Línea base = la corrida de REFERENCIA de Soportación (20260730_102224).
    private static readonly BehaviourScore Referencia = new(DocumentPct: 77, DraftingPct: 85, LayoutPct: 88);

    public static void Run()
    {
        var toleranciaOriginal = BehaviourBaseline.TolerancePoints;
        try
        {
            BehaviourBaseline.TolerancePoints = 1.0;

            // ── Caso 1: la REFERENCIA contra sí misma PASA (un gate que no acepta lo que ya hay
            // no es un gate, es un bloqueo).
            var r1 = BehaviourBaseline.Compare("Soportacion", Referencia, Referencia);
            if (!r1.Passed)
                throw new Exception($"La referencia contra sí misma debía PASAR: {r1.ToText()}");

            // ── Caso 2: `EnableRecipeBudget` (20260730_122449) — score NEUTRO-MEJOR (96,0→96,2) y
            // Document 77→71, Layout 88→84. El banco la habría aprobado; el gate NO.
            var recipeBudget = new BehaviourScore(DocumentPct: 71, DraftingPct: 86, LayoutPct: 84);
            var r2 = BehaviourBaseline.Compare("Soportacion", Referencia, recipeBudget);
            if (r2.Passed)
                throw new Exception("La A/B del presupuesto por receta debía ser RECHAZADA (Document 77→71).");
            if (r2.Regressions.Count != 2)
                throw new Exception($"Debían regresar los DOS ejes gateantes (Document y Layout): {r2.Regressions.Count}.");
            // Y Drafting SUBIÓ (85→86): jamás debe contar como regresión.
            var drafting = r2.Axes.First(a => a.Axis == "Drafting");
            if (drafting.IsRegression(BehaviourBaseline.TolerancePoints))
                throw new Exception("Drafting subió de 85 a 86: no puede contar como regresión.");

            // ── Caso 3: E9 (20260730_142851) — score MEJOR (96,05→96,45) y Document 77→74,
            // Layout 88→73. Es el caso que da nombre al hallazgo: subir el score alejándose.
            var e9 = new BehaviourScore(DocumentPct: 74, DraftingPct: 84, LayoutPct: 73);
            var r3 = BehaviourBaseline.Compare("Soportacion", Referencia, e9);
            if (r3.Passed)
                throw new Exception("La A/B de E9 debía ser RECHAZADA (Layout 88→73).");
            var layout = r3.Axes.First(a => a.Axis == "Layout");
            if (layout.Drop is not double dl || Math.Abs(dl - 15) > 0.01)
                throw new Exception($"La caída de Layout debía ser 15 puntos: {layout.Drop}.");

            // ── Caso 4: la TOLERANCIA se respeta — una caída de 1 punto NO es regresión (es el
            // ruido conocido del arreglo del eje `semántica`), 2 puntos SÍ.
            var justoEnElBorde = new BehaviourScore(DocumentPct: 76, DraftingPct: 85, LayoutPct: 87);
            if (!BehaviourBaseline.Compare("Soportacion", Referencia, justoEnElBorde).Passed)
                throw new Exception("Una caída de 1 punto está dentro de la tolerancia: debía PASAR.");
            var pasado = new BehaviourScore(DocumentPct: 75, DraftingPct: 85, LayoutPct: 88);
            if (BehaviourBaseline.Compare("Soportacion", Referencia, pasado).Passed)
                throw new Exception("Una caída de 2 puntos supera la tolerancia: debía FALLAR.");

            // ── Caso 5: MEJORAR nunca es regresión.
            var mejor = new BehaviourScore(DocumentPct: 90, DraftingPct: 90, LayoutPct: 95);
            if (!BehaviourBaseline.Compare("Soportacion", Referencia, mejor).Passed)
                throw new Exception("Un plano que mejora en todos los ejes debía PASAR.");

            // ── Caso 6: SIN medida no hay regresión (null ≠ 0). Es la misma doctrina con que el
            // juez omite el eje `semántica` cuando ningún lado tiene señal; si un eje ausente
            // contase como 0, cualquier corrida sin esa medida saldría en rojo por método.
            var sinLayout = new BehaviourScore(DocumentPct: 77, DraftingPct: 85, LayoutPct: null);
            var r6 = BehaviourBaseline.Compare("Soportacion", Referencia, sinLayout);
            if (!r6.Passed)
                throw new Exception("Un eje SIN medida no puede contar como regresión (null ≠ 0).");

            // ── Caso 7: sin línea base no se gatea nada (una corrida de un proyecto nuevo no puede
            // fallar por no tener historia).
            var r7 = BehaviourBaseline.Compare("ProyectoNuevo", null, e9);
            if (!r7.Passed)
                throw new Exception("Sin línea base no se puede gatear: debía PASAR.");

            // ── Caso 8: ida y vuelta del CSV, con el eje ausente conservado como AUSENTE.
            var csv = BehaviourBaseline.BuildCsv(new[]
            {
                ("Soportacion", Referencia),
                ("SinLayout", sinLayout),
            });
            var leido = BehaviourBaseline.ParseCsv(csv);
            if (leido.Count != 2) throw new Exception($"El CSV debía traer 2 ámbitos: {leido.Count}.");
            if (leido["Soportacion"].DocumentPct is not double doc || Math.Abs(doc - 77) > 0.01)
                throw new Exception("Ida y vuelta del CSV: Document debía ser 77.");
            if (leido["SinLayout"].LayoutPct is not null)
                throw new Exception("Una celda vacía debe leerse como AUSENTE (null), nunca como 0.");

            Console.WriteLine("Pruebas del gate de comportamiento (R1 / F-01, con las 3 corridas reales): OK");
        }
        finally
        {
            BehaviourBaseline.TolerancePoints = toleranciaOriginal;
        }
    }
}
