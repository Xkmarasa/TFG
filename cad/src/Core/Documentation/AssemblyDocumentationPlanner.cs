using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Semantics;

namespace InventorDrawingAutomation.Core.Documentation;

/// <summary>Qué debe COMUNICAR el plano (evolucion_documental.md Paso 1).</summary>
public enum DocumentationGoalKind
{
    OverallDimensions, ComponentPosition, MountingInterface, Transmission, WeldedJoints, StructuralLayout,
}

/// <summary>Prioridad documental de un objetivo (Paso 3: motor/célula → muy alta; perfil → media…).</summary>
public enum DocumentationPriority { Baja, Media, Alta, MuyAlta }

/// <summary>Objetivo documental: la UNIDAD de razonamiento del ADP. <see cref="HiddenFromOutside"/>
/// (Paso 2): la información NO se ve desde el exterior → exige sección/corte/detalle.</summary>
public sealed record DocumentationGoal(
    string Id,
    DocumentationGoalKind Kind,
    string Description,
    DocumentationPriority Priority,
    bool HiddenFromOutside,
    int? ComponentReference = null);

/// <summary>Tipo de vista planificada.</summary>
public enum PlannedViewKind { Exterior, Section, Detail }

/// <summary>Vista PLANIFICADA: existe porque cubre objetivos (Filosofía: "las vistas aparecen como
/// consecuencia") y lleva su ESTRATEGIA de acotación (Paso 6 — qué acotar, nunca cotas sueltas).</summary>
public sealed record PlannedViewSpec(
    string Name,
    PlannedViewKind Kind,
    IReadOnlyList<string> CoveredGoalIds,
    IReadOnlyList<string> DimensionStrategy);

/// <summary>
/// PLAN DOCUMENTAL del ensamblaje (evolucion_documental.md "Nuevo objeto"): propósito, objetivos,
/// vistas justificadas, estrategias, notas y metas de QA + las dos métricas nuevas
/// (<see cref="CoverageScorePct"/> "Documentation Coverage Score" y
/// <see cref="InformationEfficiency"/> "Information Efficiency Score").
/// NOMBRE: `AssemblyDocumentPlan` y no `DocumentPlan` — ese nombre YA lo ocupa el plan POR PLANO
/// de `Core/Layout/DocumentPlanner.cs` (colisión detectada en la auditoría IDES; criterio
/// "Adaptar": renombrar el concepto nuevo, nunca pisar el tipo real).
/// </summary>
public sealed record AssemblyDocumentPlan(
    string Purpose,
    IReadOnlyList<DocumentationGoal> Goals,
    IReadOnlyList<PlannedViewSpec> Views,
    IReadOnlyList<string> InspectionStrategy,
    IReadOnlyList<string> Notes,
    IReadOnlyList<string> QaGoals)
{
    public IReadOnlyList<DocumentationGoal> UncoveredGoals =>
        Goals.Where(g => !Views.Any(v => v.CoveredGoalIds.Contains(g.Id))).ToList();

    /// <summary>Documentation Coverage Score: % de objetivos cubiertos por alguna vista.</summary>
    public double CoverageScorePct =>
        Goals.Count == 0 ? 100.0 : 100.0 * (Goals.Count - UncoveredGoals.Count) / Goals.Count;

    /// <summary>Information Efficiency Score: objetivos cubiertos / nº de vistas (más información
    /// con menos vistas = mejor).</summary>
    public double InformationEfficiency =>
        Views.Count == 0 ? 0.0 : (double)(Goals.Count - UncoveredGoals.Count) / Views.Count;

    public string Summary() =>
        $"propósito {Purpose}; {Goals.Count} objetivo(s), {Views.Count} vista(s) " +
        $"({Views.Count(v => v.Kind == PlannedViewKind.Section)} sección/es, " +
        $"{Views.Count(v => v.Kind == PlannedViewKind.Detail)} detalle(s)); " +
        $"cobertura {CoverageScorePct:0.#} %, eficiencia {InformationEfficiency:0.##} obj/vista";
}

/// <summary>
/// ASSEMBLY DOCUMENTATION PLANNER (evolucion_documental.md): el motor que DECIDE cómo debe
/// documentarse un ensamblaje — no dibuja, no acota, no toca Inventor. Compone la comprensión ya
/// construida (ontología/vocabulario → prioridad del componente; Product Graph + Assembly Grammar
/// → interfaces/transmisiones; gramática documental → convenciones) en objetivos (Paso 1),
/// resuelve visible/oculto (Paso 2), prioriza (Paso 3), elige el conjunto MÍNIMO de vistas que
/// cubre los objetivos descartando las que no aportan (Pasos 4/7), propone detalles por
/// COMPLEJIDAD de uniones (Paso 5) y emite estrategias de acotación por vista (Paso 6).
///
/// v1 HONESTO: sin geometría de visibilidad real, el reparto objetivo→vista usa las convenciones
/// del oficio (frontal = alzado principal, superior = planta) — la vista Lateral solo nace si
/// algún objetivo la pide (hoy ninguno: eliminación de redundancia ACTIVA por construcción).
/// CONSUMIRLO en la generación (que ViewPlanner/DimensionPlanner ejecuten este plan) es la Fase 4,
/// gated a corrida de validación: hoy el plan se SURFACEA (log/Estadística), no dibuja.
/// </summary>
public static class AssemblyDocumentationPlanner
{
    /// <summary>Nº de uniones atornilladas de un mismo componente a partir del cual la zona es
    /// COMPLEJA y merece detalle propio (Paso 5, umbral configurable).</summary>
    public static int DetailJointComplexityThreshold = 3;

    public static AssemblyDocumentPlan Plan(
        IReadOnlyList<InventorComponentInfo> components,
        ProductGraph graph,
        IReadOnlyList<AssemblyPattern> patterns,
        string purpose = "Montaje")
    {
        // ── Paso 1+3: objetivos con prioridad ──────────────────────────────────
        var goals = new List<DocumentationGoal>();
        goals.Add(new DocumentationGoal("G-DIM", DocumentationGoalKind.OverallDimensions,
            "Dimensiones exteriores del conjunto", DocumentationPriority.MuyAlta, HiddenFromOutside: false));

        foreach (var c in components)
        {
            var profile = EngineeringOntology.Profile(SemanticVocabularyEngine.Classify(c).Category);
            // Paso 3: solo las INTERFACES CRÍTICAS de la ontología (motor, célula, rodamiento…)
            // generan objetivo PROPIO (muy alta); los estructurales van AGRUPADOS en G-EST y el
            // resto queda cubierto por la disposición general (perfil→media, tornillo→baja).
            if (!profile.CriticalInterface) continue;
            goals.Add(new DocumentationGoal($"G-POS-{c.ReferenceNumber}", DocumentationGoalKind.ComponentPosition,
                $"Posición de {c.FileName}", DocumentationPriority.MuyAlta, HiddenFromOutside: false, c.ReferenceNumber));
        }

        if (components.Any(c => ComponentFunctionEngine.Describe(c).Function == ComponentFunction.Estructura))
            goals.Add(new DocumentationGoal("G-EST", DocumentationGoalKind.StructuralLayout,
                "Posición de perfiles estructurales", DocumentationPriority.Media, HiddenFromOutside: false));

        var jointCount = 0;
        foreach (var p in patterns)
        {
            switch (p.Kind)
            {
                case AssemblyPatternKind.BoltedJoint:
                    goals.Add(new DocumentationGoal($"G-INT-{++jointCount}", DocumentationGoalKind.MountingInterface,
                        p.Description, DocumentationPriority.Alta, HiddenFromOutside: false,
                        p.References.Count > 0 ? p.References[0] : null));
                    break;
                case AssemblyPatternKind.Transmission:
                    // Paso 2: un eje dentro de su alojamiento NO se ve desde fuera → sección.
                    goals.Add(new DocumentationGoal($"G-TRA-{p.References[0]}", DocumentationGoalKind.Transmission,
                        p.Description, DocumentationPriority.MuyAlta, HiddenFromOutside: true, p.References[0]));
                    break;
            }
        }

        if (components.Any(c => c.IsWeldment))
            goals.Add(new DocumentationGoal("G-SOL", DocumentationGoalKind.WeldedJoints,
                "Uniones soldadas del conjunto", DocumentationPriority.Alta, HiddenFromOutside: false));

        // ── Paso 5: complejidad por uniones → detalles propuestos ──────────────
        var jointsPerComponent = new Dictionary<int, int>();
        foreach (var p in patterns.Where(p => p.Kind == AssemblyPatternKind.BoltedJoint))
            foreach (var reference in p.References)
                jointsPerComponent[reference] = jointsPerComponent.GetValueOrDefault(reference) + 1;
        var complexComponents = jointsPerComponent
            .Where(kv => kv.Value >= DetailJointComplexityThreshold)
            .Select(kv => kv.Key)
            .OrderBy(r => r)
            .ToList();

        // ── Pasos 2+4+6+7: vistas como CONSECUENCIA de los objetivos ───────────
        var views = new List<PlannedViewSpec>();

        var frontalGoals = goals
            .Where(g => !g.HiddenFromOutside &&
                        g.Kind is DocumentationGoalKind.OverallDimensions or DocumentationGoalKind.ComponentPosition
                            or DocumentationGoalKind.WeldedJoints)
            .Select(g => g.Id).ToList();
        if (frontalGoals.Count > 0)
            views.Add(new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, frontalGoals,
                new[] { "ancho total", "altura total", "centros de interfaces", "posiciones de componentes críticos" }));

        var superiorGoals = goals
            .Where(g => !g.HiddenFromOutside &&
                        g.Kind is DocumentationGoalKind.OverallDimensions or DocumentationGoalKind.StructuralLayout)
            .Select(g => g.Id).ToList();
        if (superiorGoals.Count > 0)
            views.Add(new PlannedViewSpec("Superior", PlannedViewKind.Exterior, superiorGoals,
                new[] { "fondo total", "posiciones en planta", "reparto de perfiles" }));

        // Interfaces: al detalle si su componente es zona COMPLEJA; si no, a la frontal.
        var detailIndex = 0;
        foreach (var componentRef in complexComponents)
        {
            var covered = goals
                .Where(g => g.Kind == DocumentationGoalKind.MountingInterface &&
                            g.ComponentReference == componentRef)
                .Select(g => g.Id).ToList();
            if (covered.Count == 0) continue;
            views.Add(new PlannedViewSpec($"Detalle {(char)('A' + detailIndex++)}", PlannedViewKind.Detail, covered,
                new[] { "posición de agujeros", "distancias funcionales", "holguras" }));
        }
        var looseInterfaceGoals = goals
            .Where(g => g.Kind == DocumentationGoalKind.MountingInterface &&
                        !views.Any(v => v.CoveredGoalIds.Contains(g.Id)))
            .Select(g => g.Id).ToList();
        if (looseInterfaceGoals.Count > 0 && views.Count > 0 && views[0].Kind == PlannedViewKind.Exterior)
            views[0] = views[0] with { CoveredGoalIds = views[0].CoveredGoalIds.Concat(looseInterfaceGoals).ToList() };

        // Ocultos (Paso 2): cada objetivo de transmisión pide su sección.
        var sectionIndex = 0;
        foreach (var g in goals.Where(g => g.HiddenFromOutside))
        {
            var letter = (char)('A' + sectionIndex++);
            views.Add(new PlannedViewSpec($"Sección {letter}-{letter}", PlannedViewKind.Section,
                new[] { g.Id },
                new[] { "posición del eje", "ajustes eje-alojamiento", "profundidades ocultas" }));
        }

        // Paso 7 (por construcción): solo nacen vistas con objetivos — la Lateral de rigor no
        // existe si nada la pide; una candidata sin objetivos jamás entra en la lista.

        // ── Estrategia de inspección, notas y metas de QA (Paso 9, descriptivo) ─
        var inspection = goals.Any(g => g.Kind == DocumentationGoalKind.Transmission)
            ? new[] { "verificar ajustes eje-alojamiento tras montaje" }
            : Array.Empty<string>();
        var notes = new List<string>();
        if (goals.Any(g => g.Kind == DocumentationGoalKind.WeldedJoints))
            notes.Add("indicar cordones de soldadura según norma del proyecto");
        var qaGoals = new[]
        {
            "todos los objetivos documentales cubiertos (cobertura 100 %)",
            "sin vistas redundantes (cada vista cubre objetivos propios)",
            "información crítica en la vista de mayor jerarquía",
        };

        return new AssemblyDocumentPlan(purpose, goals, views, inspection, notes, qaGoals);
    }
}

/// <summary>
/// DOCUMENTATION CRITIC v1 (evolucion_documental.md Paso 10): revisa el PLAN antes de dibujar —
/// objetivos sin cubrir ("falta mostrar…"), vistas redundantes (cubren exactamente lo que otra ya
/// cubre) y vistas de poco aporte (un solo objetivo no crítico). Puro: emite hallazgos, no
/// corrige; el bucle Planner←Critic automático es Fase 4/5 (gated a corrida/mining).
/// </summary>
public static class DocumentationPlanCritic
{
    /// <summary>Desviación de nº de detalles frente al típico del delineante que dispara aviso.</summary>
    public const double MinedDetailDeviation = 2.0;

    /// <summary>Tasa de uso de detalles del delineante a partir de la cual "sin detalles" es sospechoso.</summary>
    public const double HighDetailUsageRate = 0.8;

    public static IReadOnlyList<string> Critique(
        AssemblyDocumentPlan plan,
        Calibration.MinedDecisionProfile? minedReference = null)
    {
        var findings = new List<string>();

        // Decision Mining integrado (85ª, evolucion_documental Fase 5 primer paso): el plan se
        // contrasta con las decisiones TÍPICAS del delineante en la familia (minadas de sus .idw
        // de la biblioteca). Informa — no corrige solo.
        if (minedReference != null)
        {
            var planDetails = plan.Views.Count(v => v.Kind == PlannedViewKind.Detail);
            if (planDetails > minedReference.MedianDetailViews + MinedDetailDeviation)
                findings.Add($"El plan lleva {planDetails} detalle(s) y el delineante usa " +
                    $"{minedReference.MedianDetailViews:0.#} típicos en '{minedReference.Family}' — revisar si sobran.");
            if (planDetails == 0 && minedReference.DetailUsageRate >= HighDetailUsageRate)
                findings.Add($"El plan no lleva detalles y el delineante los usa en " +
                    $"{minedReference.DetailUsageRate:P0} de los planos de '{minedReference.Family}' — revisar si falta uno.");
        }

        foreach (var goal in plan.UncoveredGoals)
            findings.Add($"Falta cubrir el objetivo: {goal.Description} (prioridad {goal.Priority}).");

        for (var i = 0; i < plan.Views.Count; i++)
        {
            var view = plan.Views[i];
            var redundantWith = plan.Views.Take(i).FirstOrDefault(other =>
                view.CoveredGoalIds.Count > 0 &&
                view.CoveredGoalIds.All(other.CoveredGoalIds.Contains));
            if (redundantWith != null)
            {
                findings.Add($"La vista {view.Name} es redundante: todo lo que cubre ya lo cubre {redundantWith.Name}.");
                continue;
            }

            if (view.CoveredGoalIds.Count == 1)
            {
                var only = plan.Goals.FirstOrDefault(g => g.Id == view.CoveredGoalIds[0]);
                if (only != null && only.Priority is DocumentationPriority.Baja or DocumentationPriority.Media)
                    findings.Add($"La vista {view.Name} aporta poco: solo cubre '{only.Description}' (prioridad {only.Priority}).");
            }
        }

        return findings;
    }
}
