namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE — ProfessionalKnowledgeExtractor (PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR.md,
//  91ª): Claude como ANALISTA del conocimiento tácito de los 227 — preguntas
//  CONCRETAS sobre datos completos → HECHOS con confianza+evidencia (jamás
//  reglas) → minería con umbral DURO → promoción solo con medida (F15).
//  Este fichero es la infraestructura PURA (K1/K2/K4); la llamada al LLM en
//  volumen (K3) va en App, gated a la decisión B de API/coste.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>K2 — una pregunta de ANÁLISIS del catálogo (versionado: el contrato con el LLM).
/// Se pide análisis, no creatividad: cada pregunta fija el FORMATO de su respuesta.</summary>
public sealed record AnalysisQuestion(string Id, string Text, string AnswerFormat);

/// <summary>K2 — el catálogo v1: las 6 preguntas del plan. Versionado explícito — cambiar una
/// pregunta = versión nueva (los hechos guardan con qué versión se preguntó).</summary>
public static class AnalysisQuestionSet
{
    public const string Version = "pke-v1";

    public static readonly IReadOnlyList<AnalysisQuestion> V1 = new[]
    {
        new AnalysisQuestion("estrategia-acotacion",
            "¿Qué estrategia de acotación está siguiendo el delineante en este plano?",
            "baseline | chain | mixed (+ justificación corta)"),
        new AnalysisQuestion("referencias-principales",
            "Enumera las referencias (datums) principales que utiliza, en orden.",
            "lista ordenada de caras/ejes (p.ej. cara-izquierda, eje-central)"),
        new AnalysisQuestion("cotas-funcionales",
            "¿Qué cotas son FUNCIONALES (interfaz/montaje/tolerancia) y por qué?",
            "lista de valores de cota + razón"),
        new AnalysisQuestion("cotas-eliminables",
            "¿Qué cotas podrían eliminarse sin perder información de fabricación?",
            "lista de valores + razón (redundancia/cadena cerrada/derivable)"),
        new AnalysisQuestion("patron-normativo",
            "¿Qué patrón normativo (ISO 129 u oficio) se está aplicando en la disposición?",
            "nombre del patrón + dónde se ve"),
        new AnalysisQuestion("secuencia-delineante",
            "¿Qué secuencia seguiría un delineante para crear este plano?",
            "pasos ordenados (vista principal → referencias → grupos → detalle…)"),
    };
}

/// <summary>K1 — el BUNDLE autocontenido de un plano: todo lo que el analista recibe a la vez
/// (Nivel 2: «Claude ya no adivina — tiene datos»). Las rutas ausentes van null y el inventario
/// dice qué falta (el PDF exige exportación de los .idw — sesión COM aparte).</summary>
public sealed record CaseBundle(
    string PlanoId,
    string Family,
    string? IdwPath,
    string? PdfPath,
    string? ModelPath,
    string? DecisionsJsonPath,
    string? VectorCsvPath)
{
    public IReadOnlyList<string> MissingPieces()
    {
        var missing = new List<string>();
        if (IdwPath == null) missing.Add("idw");
        if (PdfPath == null) missing.Add("pdf");
        if (ModelPath == null) missing.Add("modelo");
        if (DecisionsJsonPath == null) missing.Add("decisions.json");
        if (VectorCsvPath == null) missing.Add("features.csv");
        return missing;
    }

    /// <summary>Analizable en modo SOLO-DATOS (piloto): con las señales del sistema basta para
    /// empezar; el PDF añade el ojo visual cuando exista.</summary>
    public bool DataReady => DecisionsJsonPath != null;
}

/// <summary>
/// K4 — UN HECHO del analista LLM. La SALVAGUARDA del plan es el propio contrato del tipo:
/// sin confianza en rango y sin evidencia CITADA, el hecho no es válido y el almacén lo
/// rechaza (<see cref="IsValid"/>). Procedencia siempre explícita — el conocimiento LLM jamás
/// se mezcla con el minado determinista.
/// </summary>
public sealed record LlmFact(
    string PlanoId,
    string Family,
    string QuestionId,
    string Answer,               // clave CANÓNICA corta (lo minable): "baseline", "cara-izquierda"…
    string Rationale,            // el porqué inferido (texto, no minable)
    double Confidence,           // [0,1]
    IReadOnlyList<string> Evidence, // qué geometría/cotas/disposición lo sustentan (CITADO)
    string Source = "ClaudeAnalista",
    string QuestionSetVersion = AnalysisQuestionSet.Version,
    // K3 (91ª-ter): TIPO DE PLANO — la partición F25 en el conocimiento LLM. "fabricacion"
    // (.ipt) / "conjunto-montaje" (.iam) / null = sin señal (JSON antiguos). El split fino
    // acotado-vs-despiece dentro de .iam llega con la señal de globos (F25-residual).
    string? PlanoType = null,
    // v2 (92ª, revisión del usuario) — opcionales para no romper los hechos v1:
    // nivel de conocimiento (C7/v4-E1; Validated jamás se guarda como hecho — nace de la
    // minería), la cadena de motivos (C6, el «porqué» del delineante) y la traza (C5).
    KnowledgeLevel Level = KnowledgeLevel.Inference,
    IReadOnlyList<string>? WhyChain = null,
    AnalysisTrace? Trace = null,
    // v3 (92ª-bis, D1) — el OBJETIVO: qué intenta CONSEGUIR el delineante con esta decisión
    // (vocabulario ObjectiveVocabulary). Más reutilizable que la acción; opcional.
    string? Objective = null,
    // v4 (92ª-octies, E1) — la Hypothesis dejó de ser un NIVEL y es lo que siempre fue: una
    // Inference marcada como especulativa. Se almacena y se audita; jamás entra a minar.
    bool Speculative = false)
{
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(PlanoId) && !string.IsNullOrWhiteSpace(QuestionId) &&
        !string.IsNullOrWhiteSpace(Answer) && Confidence is > 0 and <= 1 &&
        Evidence.Count > 0 && Evidence.All(e => !string.IsNullOrWhiteSpace(e)) &&
        // v4/E1: el conocimiento VALIDADO no es un hecho del LLM — sale del validador y de la
        // minería. Igual que antes con Principle, el contrato del tipo lo rechaza.
        Level != KnowledgeLevel.Validated;
}

/// <summary>
/// v4/E3 (92ª-octies) — la LÍNEA del digest de un plano, tipada, para poder COMPROBAR los
/// hechos contra ella (`KnowledgeValidator.ValidateFacts`). El digest lo produce y lo posee el
/// PKE; quien lo usa para validar es el núcleo — la dependencia va en esa dirección y no al
/// revés. Todo opcional: un digest viejo declara «sin señal», nunca cero (doctrina de la casa).
/// </summary>
public sealed record FactDigest(
    string PlanoId,
    string? Family = null,
    string? Level = null,
    int? DimensionCount = null,
    IReadOnlyList<int>? Views = null,                       // [total, orto, detalle, iso, sección]
    IReadOnlyList<string>? DimensionTokens = null,          // "L366,7:g0" — el token tal cual
    IReadOnlyDictionary<string, int>? Datums = null,        // "cara-inferior" → 5
    IReadOnlyDictionary<string, double>? Metrics = null,    // lin/cad/rep/det/tol/main…
    int? TableCount = null,
    IReadOnlyList<string>? TableSignatures = null)
{
    /// <summary>El digest recorta las cotas a 40 y añade «+Nmas»: cuando está recortado, que una
    /// cota NO aparezca no prueba que no exista — la evidencia queda «no verificable», jamás falsa.</summary>
    public bool DimensionsTruncated =>
        DimensionTokens?.Any(t => t.EndsWith("mas", StringComparison.OrdinalIgnoreCase)) ?? false;

    public int? ViewsAt(int index) => Views != null && index < Views.Count ? Views[index] : null;
    public int? SectionCount => ViewsAt(4);
    public int? IsoCount => ViewsAt(3);
    public int? DetailCount => ViewsAt(2);
}

/* ─────────────────────────────────────────────────────────────────────────────
   v4/E2 (92ª-octies) — LA FRONTERA. Aquí vivían `FactPattern`, `FactMiner` y
   `FactDistribution`: la minería de los hechos. La revisión del usuario la sacó
   del PKE («el PKE no decide, no mina y no promueve: entrega hechos trazables y
   se aparta») y ahora vive en el núcleo, junto al resto del minado determinista:

       Core/DecisionMining/FactMining.cs

   Movimiento sin cambio funcional. Lo que queda en Core/Pke es lo que le toca:
   contexto · catálogo de preguntas · hechos con evidencia/traza/porqué ·
   consenso · digest.
   ───────────────────────────────────────────────────────────────────────────── */
