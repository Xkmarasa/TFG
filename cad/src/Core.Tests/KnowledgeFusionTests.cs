using InventorDrawingAutomation.Core.Knowledge;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la capa MULTI-FUENTE (ampliación PLAN_PIPELINE 2026-07-27): Quality Filter del
/// índice, procedencia (Source) en las políticas y Knowledge Fusion Engine (consenso entre corpus).
/// Puro y determinista.
/// </summary>
internal static class KnowledgeFusionTests
{
    public static void Run()
    {
        CalidadDeProyecto();
        ProcedenciaDePoliticas();
        FusionYConsenso();
        Console.WriteLine("Pruebas multi-fuente (Quality Filter + Source Manager + Knowledge Fusion): OK");
    }

    private static void CalidadDeProyecto()
    {
        var index = RepositoryIndexer.BuildIndex(@"C:\repo", new[]
        {
            // Proyecto completo: ensamblaje + pieza + plano + pdf → aprende de todo.
            @"Completo\a.iam", @"Completo\b.ipt", @"Completo\c.idw", @"Completo\d.pdf",
            // Solo un STEP: no hay nada que aprender de decisiones.
            @"SoloStep\pieza.step",
        });
        var completo = index.Projects.Single(p => p.Name == "Completo");
        if (completo.QualityScore < 90 || completo.QualityVerdict != "Aceptar")
            throw new Exception($"El proyecto completo debía aceptarse: {completo.Summary()}");
        var soloStep = index.Projects.Single(p => p.Name == "SoloStep");
        if (soloStep.QualityScore >= 30 || soloStep.QualityVerdict != "Descartar")
            throw new Exception($"Un STEP suelto debía descartarse: {soloStep.Summary()}");
    }

    private static Policy Mk(string id, string cond, string dec, double conf, int occ, string source) => new(
        id, PolicyDomain.Document, "d", "Familia=Placa", cond, dec,
        conf, conf, 50, "mining", new[] { "p1" }, occ, "1", PolicyState.Active, source);

    private static void ProcedenciaDePoliticas()
    {
        var repo = new PolicyRepository(new[]
        {
            Mk("a", "uso-isometrica", "iso=no", 0.95, 100, "DelineanteEmpresa"),
            Mk("b", "uso-isometrica", "iso=no", 0.92, 200, "EngineeringDL"),
        });
        if (repo.OfSource("EngineeringDL").Count != 1 || repo.OfSource("DelineanteEmpresa").Count != 1)
            throw new Exception("OfSource debía separar los corpus.");
        if (repo.Sources.Count != 2)
            throw new Exception($"2 fuentes esperadas: {string.Join(",", repo.Sources)}");
        // Compatibilidad: el default de Source es el corpus maestro.
        var legacy = Mk("c", "x", "y", 0.9, 5, "DelineanteEmpresa") with { };
        if (legacy.Source != "DelineanteEmpresa")
            throw new Exception("El Source por defecto debía ser DelineanteEmpresa.");
    }

    private static void FusionYConsenso()
    {
        var delineante = new PolicyRepository(new[]
        {
            Mk("d1", "estrategia", "baseline", 0.95, 100, "DelineanteEmpresa"),
            Mk("d2", "escala", "1:2", 0.9, 50, "DelineanteEmpresa"),          // solo en delineante
            Mk("d3", "uso-isometrica", "iso=no", 0.9, 100, "DelineanteEmpresa"),
        });
        var externo = new PolicyRepository(new[]
        {
            Mk("e1", "estrategia", "baseline", 0.92, 200, "EngineeringDL"),   // acuerdo → Alto
            Mk("e2", "uso-isometrica", "iso=si", 0.85, 40, "EngineeringDL"),  // desacuerdo
            Mk("e3", "numero-vistas", "vistas=3", 0.8, 30, "EngineeringDL"),  // solo externo
        });

        var fused = KnowledgeFusionEngine.Fuse(new[] { delineante, externo });

        // Acuerdo entre 2 fuentes → consenso Alto, soporte sumado, ambas fuentes citadas.
        var estrategia = fused.Single(f => f.Conditions == "estrategia");
        if (estrategia.Decision != "baseline" || estrategia.Consensus != "Alto" ||
            estrategia.TotalSupport != 300 || estrategia.Sources.Count != 2)
            throw new Exception($"La fusión de estrategia falló: {estrategia.Summary()}");
        // Confianza ponderada por soporte: (0,95·100 + 0,92·200) / 300 = 0,93.
        if (Math.Abs(estrategia.Confidence - 0.93) > 0.001)
            throw new Exception($"Confianza ponderada esperada 0,93: {estrategia.Confidence}");

        // Desacuerdo 100 vs 40 (71 % del soporte) → gana iso=no con consenso Medio + alternativa.
        var iso = fused.Single(f => f.Conditions == "uso-isometrica");
        if (iso.Decision != "iso=no" || iso.Consensus != "Medio" || iso.Alternatives.Count != 1)
            throw new Exception($"El desacuerdo debía ser Medio con alternativa: {iso.Summary()}");

        // Una sola fuente → ÚnicaFuente.
        if (fused.Single(f => f.Conditions == "numero-vistas").Consensus != "ÚnicaFuente")
            throw new Exception("Lo que solo aporta un corpus debía marcarse ÚnicaFuente.");

        // Diferencias entre corpus: qué hay en el externo que la empresa no tiene (y al revés).
        var soloExterno = KnowledgeFusionEngine.OnlyIn(externo, delineante);
        if (soloExterno.Count != 1 || soloExterno[0].Conditions != "numero-vistas")
            throw new Exception("OnlyIn debía encontrar numero-vistas solo en el externo.");
        if (KnowledgeFusionEngine.OnlyIn(delineante, externo).Single().Conditions != "escala")
            throw new Exception("OnlyIn inverso debía encontrar la escala solo en el delineante.");
    }
}
