using InventorDrawingAutomation.Core.DocMining;
using InventorDrawingAutomation.Core.Knowledge;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del PDME (PLAN_PDME, fases puras): semántica de memoria técnica, Professional Score
/// y minado documental → políticas con procedencia. Puro y determinista.
/// </summary>
internal static class ProfessionalDocMiningTests
{
    public static void Run()
    {
        SemanticaDeMemoria();
        ScoreProfesional();
        MinadoDocumental();
        AnalisisVectorialDePlano();
        CrawlerYPreScore();
        ConocimientoDeFormacion();
        Console.WriteLine("Pruebas del Documentation Mining (PDME + PCTKE): OK");
    }

    // ── PCTKE F2/F4/F5/F6: reglas desde texto docente, consolidación y contradicción ──
    private static void ConocimientoDeFormacion()
    {
        if (TrainingDocumentClassifier.Classify("Manual de Inventor", "capítulo drawing") !=
            TrainingDocumentType.Manual ||
            TrainingDocumentClassifier.Classify("UNE-EN ISO 129", "norma de acotación") !=
            TrainingDocumentType.Normativa)
            throw new Exception("El clasificador de documentos de formación falló.");

        // El ejemplo del plan: «las cotas funcionales deben colocarse primero» → regla estructurada.
        var libroA = TrainingKnowledgeExtractor.Extract("Engineering Drawing Handbook",
            "Según ISO 129, las cotas funcionales deben colocarse primero. " +
            "En los planos de conjunto se recomienda utilizar la vista isométrica. " +
            "Nunca se debe acotar sobre líneas ocultas.");
        if (libroA.Count != 3)
            throw new Exception($"3 reglas esperadas del libro A: {libroA.Count}: " +
                string.Join(" | ", libroA.Select(r => r.Summary())));
        var prioridad = libroA.Single(r => r.Category == "prioridad-cotas");
        if (prioridad.Decision != "funcional-primero" || !prioridad.Standards.Contains("ISO 129"))
            throw new Exception($"La regla del plan debía citar ISO 129: {prioridad.Summary()}");

        // Consolidación: 2 fuentes coinciden en iso para montaje → confianza 0,90; una contradice
        // la prioridad → CONFLICTO marcado en ambas (nunca se borra).
        var libroB = TrainingKnowledgeExtractor.Extract("Apuntes FP Delineación",
            "En el ensamblaje conviene añadir la vista isométrica.");
        var contrario = new[] { new TrainingRule(Knowledge.PolicyDomain.Drafting,
            "prioridad-cotas", "envolvente-primero", "Libro C", Array.Empty<string>(), "frase") };
        var consolidadas = TrainingPatternBuilder.Consolidate(
            libroA.Concat(libroB).Concat(contrario).ToList());
        var iso = consolidadas.Single(r => r.Category == "uso-isometrica");
        if (iso.Sources.Count != 2 || Math.Abs(iso.Confidence - 0.90) > 0.001 || iso.Conflicted)
            throw new Exception($"La iso debía consolidar 2 fuentes sin conflicto: {iso.Summary()}");
        if (consolidadas.Where(r => r.Category == "prioridad-cotas").Any(r => !r.Conflicted))
            throw new Exception("Las dos decisiones de prioridad-cotas debían marcarse en conflicto.");

        // Conversión a políticas: las conflictivas quedan FUERA del canon; el resto, con Origin/Source.
        var repo = TrainingPatternBuilder.ToPolicies(consolidadas, "FormacionCAD");
        if (repo.Policies.Any(p => p.Conditions == "prioridad-cotas"))
            throw new Exception("Una regla en conflicto no debía volverse política.");
        var isoPol = repo.Policies.Single(p => p.Conditions == "uso-isometrica");
        if (isoPol.Origin != "formacion" || isoPol.Source != "FormacionCAD" ||
            isoPol.State != Knowledge.PolicyState.Active)
            throw new Exception($"La política de formación debía ser Active con su procedencia: {isoPol.Summary()}");
    }

    // ── F5/F7 (F17): el plano PDF vectorial revela cajetín, vistas, escala y sección ──
    private static void AnalisisVectorialDePlano()
    {
        var lines = new List<PdfLineItem>();
        // Cajetín: 10 líneas en la esquina inferior derecha (x≥60 %, y≤25 % de 100×100).
        for (var i = 0; i < 10; i++) lines.Add(new PdfLineItem(65 + i, 5, 95, 5 + i));
        // Una VISTA: cluster denso arriba-izquierda (≥12 extremos en una celda de la rejilla 8×8).
        for (var i = 0; i < 10; i++) lines.Add(new PdfLineItem(10 + i * 0.2, 80, 11 + i * 0.2, 81));
        var page = new PdfPageContent(100, 100,
            new[] { new PdfTextItem("ESCALA", 70, 10), new PdfTextItem("1:2", 78, 10),
                    new PdfTextItem("SECCIÓN A-A", 30, 60), new PdfTextItem("ISO 2768", 70, 8) },
            lines);
        var info = PdfDrawingAnalyzer.Analyze(new[] { page });
        if (info.SheetCount != 1 || !info.HasTitleBlock)
            throw new Exception($"Debía detectar hoja y cajetín: {info.Summary()}");
        if (!info.Scales.Contains("1:2")) throw new Exception($"Escala 1:2 esperada: {info.Summary()}");
        if (!info.SectionLabels.Contains("A-A")) throw new Exception($"Sección A-A esperada: {info.Summary()}");
        if (info.ViewClusterCount < 1) throw new Exception($"Al menos una vista: {info.Summary()}");
        if (!info.Standards.Contains("ISO 2768")) throw new Exception($"Norma esperada: {info.Summary()}");
    }

    // ── F1/F2 (F16): el parser DSpace + pre-score deciden qué merece descarga ──
    private static void CrawlerYPreScore()
    {
        var (score, verdict, _) = DocumentationCrawler.PreScore(
            "Diseño de una estructura industrial para empresa", "Incluye planos de fabricación");
        if (verdict != "Candidato" || score < 60)
            throw new Exception($"El TFG industrial debía ser Candidato: {score}/{verdict}");
        var (s2, v2, _) = DocumentationCrawler.PreScore("Tutorial de la asignatura", null);
        if (v2 != "Descartar") throw new Exception($"El tutorial debía descartarse: {s2}/{v2}");

        const string json = """
            {"_embedded":{"searchResult":{"_embedded":{"objects":[
              {"_embedded":{"indexableObject":{"name":"Diseño de máquina industrial","uuid":"abc-123",
                "metadata":{"dc.date.issued":[{"value":"2024"}],
                            "dc.description.abstract":[{"value":"planos de fabricación para empresa"}]}}}},
              {"_embedded":{"indexableObject":{"name":"Tutorial CAD","uuid":"def-456","metadata":{}}}}
            ]}}}}
            """;
        var found = DocumentationCrawler.ParseDSpaceSearch(json, "RIUNET", "https://riunet.upv.es");
        if (found.Count != 2) throw new Exception($"2 ítems esperados: {found.Count}");
        var top = found.Single(f => f.Title.Contains("máquina"));
        if (top.Verdict != "Candidato" || top.Year != "2024" || !top.ItemUrl.EndsWith("abc-123"))
            throw new Exception($"El parseo del ítem industrial falló: {top.Title} {top.Verdict} {top.ItemUrl}");
        if (found.Single(f => f.Title.Contains("Tutorial")).Verdict != "Descartar")
            throw new Exception("El tutorial parseado debía descartarse.");
    }

    private const string MemoriaIndustrial = @"
        Proyecto realizado en convenio con la empresa colaboradora ACME S.L.
        La estructura se fabrica en acero S275 mediante corte láser y soldadura,
        siguiendo la normativa ISO 2768 y UNE 1039 para la acotación.
        La secuencia de montaje se detalla con uniones por atornillado.";

    private static void SemanticaDeMemoria()
    {
        var m = MemorySemanticEngine.Analyze(MemoriaIndustrial);
        if (!m.Standards.Contains("ISO 2768") || !m.Standards.Contains("UNE 1039"))
            throw new Exception($"Debía extraer ISO 2768 y UNE 1039: {string.Join(",", m.Standards)}");
        if (!m.ManufacturingSignals.Contains("soldadura") || !m.ManufacturingSignals.Contains("corte láser"))
            throw new Exception($"Debía detectar soldadura y corte láser: {string.Join(",", m.ManufacturingSignals)}");
        if (!m.AssemblySignals.Contains("atornillado"))
            throw new Exception("Debía detectar el atornillado.");
        if (!m.Materials.Contains("s275")) throw new Exception("Debía detectar el S275.");
        if (!m.MentionsCompany) throw new Exception("Debía detectar la empresa colaboradora.");
        if (m.LooksAcademicExercise) throw new Exception("No era un ejercicio docente.");
        if (MemorySemanticEngine.Analyze("").Standards.Count != 0)
            throw new Exception("Sin texto no se inventa nada.");
    }

    private static void ScoreProfesional()
    {
        var industrial = new DocumentationProjectInfo("Bastidor", "RIUNET", "Estructuras",
            new[] { "Memoria.pdf", "Planos.pdf", "Materiales.pdf" });
        var m = MemorySemanticEngine.Analyze(MemoriaIndustrial);
        var score = ProfessionalProjectScorer.Score(industrial, m);
        // empresa 40 + planos 20 + memoria 15 + materiales 10 + normativa 20 = 105 → Aceptar.
        if (score.Score != 105 || score.Verdict != DocumentationProjectVerdict.Aceptar)
            throw new Exception($"El ejemplo del plan debía puntuar 105/Aceptar: {score.Summary()}");

        // Ejercicio docente SIN planos → Descartar aunque tenga memoria.
        var docente = new DocumentationProjectInfo("Ejercicio", "RIUNET", "Estructuras",
            new[] { "Memoria.pdf" });
        var mDocente = MemorySemanticEngine.Analyze("Ejercicio de la asignatura de expresión gráfica.");
        var sDocente = ProfessionalProjectScorer.Score(docente, mDocente);
        if (sDocente.Verdict != DocumentationProjectVerdict.Descartar)
            throw new Exception($"Sin planos + docente debía descartarse: {sDocente.Summary()}");
    }

    private static void MinadoDocumental()
    {
        var m = MemorySemanticEngine.Analyze(MemoriaIndustrial);
        var snapshots = Enumerable.Range(0, 3).Select(i => new DocumentationDecisionSnapshot(
            new DocumentationProjectInfo($"proy-{i}", "RIUNET", "Estructuras",
                new[] { "Memoria.pdf", "Planos.pdf" }),
            m,
            ProfessionalProjectScorer.Score(
                new DocumentationProjectInfo($"proy-{i}", "RIUNET", "Estructuras",
                    new[] { "Memoria.pdf", "Planos.pdf" }), m))).ToList();

        var repo = DocumentationKnowledgeMiner.Mine(snapshots, "RIUNET");
        if (repo.Policies.Count == 0) throw new Exception("3 proyectos aceptados debían dar políticas.");
        var norma = repo.Policies.FirstOrDefault(p => p.Conditions == "normativa");
        if (norma == null || norma.Source != "RIUNET" || norma.Domain != PolicyDomain.Manufacturing)
            throw new Exception($"La política de normativa debía existir con fuente RIUNET: {repo.ToText()}");
        if (norma.Evidence.Count != 3 || Math.Abs(norma.Confidence - 1.0) > 0.001)
            throw new Exception($"Evidencia 3 proyectos y confianza 100%: {norma.Summary()}");
        // Es fusionable con el conocimiento Inventor (mismo modelo de política).
        var fused = KnowledgeFusionEngine.Fuse(new[] { repo, PolicyRepository.Empty });
        if (fused.Count != repo.Policies.Count)
            throw new Exception("Las políticas documentales debían entrar en la fusión.");
    }
}
