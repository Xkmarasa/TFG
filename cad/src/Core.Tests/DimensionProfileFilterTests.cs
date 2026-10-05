using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

internal static class Program
{
    private static int Main()
    {
        var dims = new[]
        {
            new DimensionMetadata("longitud", DimensionClassification.Manufacturing),
            new DimensionMetadata("control", DimensionClassification.Inspection),
            new DimensionMetadata("montaje", DimensionClassification.Assembly),
            new DimensionMetadata("(derivada)", DimensionClassification.Reference),
            new DimensionMetadata("auxiliar", DimensionClassification.Auxiliary),
        };

        var manufacturingKept = DimensionProfileFilter.ApplyProfile(dims, PlaneProfile.Manufacturing).ToList();
        var inspectionKept = DimensionProfileFilter.ApplyProfile(dims, PlaneProfile.Inspection).ToList();

        if (manufacturingKept.Count != 1) throw new Exception($"Se esperaba 1 cota para fabricación, pero quedaron {manufacturingKept.Count}.");
        if (inspectionKept.Count != 2) throw new Exception($"Se esperaban 2 cotas para inspección, pero quedaron {inspectionKept.Count}.");
        if (!manufacturingKept.Any(d => d.Name == "longitud")) throw new Exception("Falta la cota de fabricación.");
        if (!inspectionKept.Any(d => d.Name == "longitud")) throw new Exception("Falta la cota de fabricación en inspección.");
        if (!inspectionKept.Any(d => d.Name == "control")) throw new Exception("Falta la cota de inspección.");
        if (manufacturingKept.Any(d => d.Name is "montaje" or "(derivada)" or "auxiliar" or "control")) throw new Exception("Se permitió una cota fuera del perfil de fabricación.");
        if (inspectionKept.Any(d => d.Name is "montaje" or "(derivada)" or "auxiliar")) throw new Exception("Se permitió una cota fuera del perfil de inspección.");

        DimensionLayoutOptimizerTests.Run();
        PartSignatureTests.Run();
        PartGroupingEngineTests.Run();
        PartNumbererTests.Run();
        UnionCoverageTests.Run();
        DimensionPriorityTests.Run();
        RadialFanPlannerTests.Run();
        LeaderPlannerTests.Run();
        DimensionTextAlignerTests.Run();
        AnnotationDensityTests.Run();
        SheetEscalationPlannerTests.Run();
        ViewOrientationVocabularyTests.Run();
        FlatPlateViewCandidatesTests.Run();
        FlatPlateEdgeContentTests.Run();
        CriterioDelineanteTests.Run();
        AlignmentTests.Run();
        DetailMigrationPlannerTests.Run();
        SheetSnapshotTests.Run();
        DetailFencePlannerTests.Run();
        PartInfoTablePlannerTests.Run();
        ViewLayoutPlannersTests.Run();
        DimensionPlannersTests.Run();
        DimensionClassificationEngineTests.Run();
        QualityRunSummaryTests.Run();
        StructurePlannersTests.Run();
        LayoutMultiStartTests.Run();
        SheetOccupancyGridTests.Run();
        LayoutFreeRegionTests.Run();
        QualityBaselineTests.Run();
        BehaviourBaselineTests.Run();
        HoleViewSelectorTests.Run();
        BendViewSelectorTests.Run();
        PartGridNViewsTests.Run();
        StandardGridNViewsTests.Run();
        RowContractTests.Run();
        DetailPlacementPlannerTests.Run();
        ViewAssignmentHoleRuleTests.Run();
        ViewPlannerTests.Run();
        CompositionPlanTests.Run();
        ViewAuthorityEngineTests.Run();
        InformationCoverageTests.Run();
        DimensionPlannerTests.Run();
        MuteViewPrunerTests.Run();
        LayoutMetricsTests.Run();
        PlaneProfileTests.Run();
        DimensionSemanticClassifierTests.Run();
        SemanticRelationshipEngineTests.Run();
        SemanticRecommendationEngineTests.Run();
        SemanticReportBridgeTests.Run();
        SemanticQualityRulesTests.Run();
        ProductSemanticEngineTests.Run();
        ProductRelationshipEngineTests.Run();
        DocumentationSemanticEngineTests.Run();
        EngineeringIntentEngineTests.Run();
        DocumentSetEngineTests.Run();
        DrawingPurposeAnalyzerTests.Run();
        DraftingStandardsTests.Run();
        BomPlannerTests.Run();
        ComponentFunctionEngineTests.Run();
        ProductGraphEngineTests.Run();
        EngineeringContextTests.Run();
        EvidenceAndExplainTests.Run();
        ProfessionalPlanTests.Run();
        KnowledgeInferenceTests.Run();
        KnowledgeFusionTests.Run();
        ProfessionalDocMiningTests.Run();
        FeatureRecognitionTests.Run();
        AssemblyGrammarTests.Run();
        AssemblyDocumentationPlannerTests.Run();
        DecisionMiningEngineTests.Run();
        DocumentationStrategyOptimizerTests.Run();
        DocumentationGrammarTests.Run();
        DocumentationGraphTests.Run();
        SemanticVocabularyEngineTests.Run();
        ComponentClassifierTests.Run();
        QualityDiagnosisEngineTests.Run();
        DecisionReportEngineTests.Run();
        ProfessionalDimensioningTests.Run();
        DraftsmanModelTests.Run();
        DraftingModelTests.Run();
        ExecutionConsumptionTests.Run();
        QualityMetricsFrameworkTests.Run();
        ValidationFrameworkTests.Run();
        SemanticBridgeTests.Run();
        ProfessionalRulesTests.Run();
        FeatureExtractorTests.Run();
        SimilarityEngineTests.Run();
        ParameterOptimizerTests.Run();
        FamilyParameterSearchTests.Run();
        MultiReferenceConsensusTests.Run();
        CalibrationProfilesTests.Run();
        PatternAdvisorTests.Run();
        ReferenceLibraryTests.Run();
        VisualPlanningTests.Run();
        KnowledgeBaseTests.Run();
        ExpertProfilesTests.Run();
        CaseLibraryTests.Run();
        MinimalViewPlannerTests.Run();
        HierarchicalScoresTests.Run();
        CalibrationRunAdapterTests.Run();
        PkeTests.Run();

        Console.WriteLine("Prueba de perfiles de plano: OK");
        return 0;
    }
}
