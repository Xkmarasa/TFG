namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE v2 (revisión del usuario, 92ª — PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR §v2):
//  más contexto (ContextBuilder), catálogo ampliado por grupos (A-O), multi-pasada,
//  debate entre modelos (solo consenso), trazabilidad completa y el «porqué» (WhyChain).
//  §v4/E1 (92ª-octies): los niveles quedan en TRES — Observation → Inference → Validated.
//  Todo PURO — la ejecución LLM en volumen sigue gated a la decisión B (API/coste).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// v4/E1 (92ª-octies) — los TRES niveles de conocimiento, y no ocho. Habían aparecido
/// Observation · Inference · Hypothesis · Principle · Consensus · Candidate · Policy ·
/// Behaviour mezclados; la revisión del usuario los colapsa a la única escalera real:
/// <code>Observation → Inference → Validated</code>
/// <list type="bullet">
/// <item><b>Observation</b>: verificable contra el digest/modelo (no lleva opinión).</item>
/// <item><b>Inference</b>: lleva confianza; con <c>Speculative</c> es la antigua Hypothesis
/// (se almacena y audita, jamás mina).</item>
/// <item><b>Validated</b>: JAMÁS nace de un hecho del LLM — sale del validador + la minería
/// (<c>FactPattern.Statement()</c>). Por eso <see cref="LlmFact.IsValid"/> lo rechaza.</item>
/// </list>
/// Lo demás dejó de ser un nivel: Consensus = procedencia (<c>Source</c>), Candidate = estado
/// de la minería (<c>candidatos-pke.json</c>), Policy = estado del canon (F15), Behaviour =
/// medida (corrida/banco).
/// </summary>
public enum KnowledgeLevel { Observation, Inference, Validated }

/// <summary>v4/E1 — lectura RETRO-COMPATIBLE del nivel: los JSON escritos con el catálogo v2/v3
/// traen `Hypothesis` y `Principle`, que ya no son niveles. Se traducen en vez de reventar
/// (`Hypothesis` → Inference — el matiz especulativo vive ahora en <c>LlmFact.Speculative</c>,
/// que el propio JSON puede traer; `Principle` → Validated, que el contrato rechaza como hecho:
/// exactamente la salvaguarda de antes). Escribe siempre el nombre nuevo.</summary>
public sealed class KnowledgeLevelJsonConverter : System.Text.Json.Serialization.JsonConverter<KnowledgeLevel>
{
    public override KnowledgeLevel Read(
        ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert,
        System.Text.Json.JsonSerializerOptions options) =>
        (reader.TokenType == System.Text.Json.JsonTokenType.String ? reader.GetString() : null)
            ?.Trim().ToLowerInvariant() switch
        {
            "observation" => KnowledgeLevel.Observation,
            "validated" or "principle" => KnowledgeLevel.Validated,
            _ => KnowledgeLevel.Inference,   // inference, hypothesis y cualquier nombre futuro
        };

    public override void Write(
        System.Text.Json.Utf8JsonWriter writer, KnowledgeLevel value,
        System.Text.Json.JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}

/// <summary>Opciones JSON del PKE: el converter de niveles va DELANTE del de enums genérico
/// (en System.Text.Json gana el primero de la lista, no el atributo del tipo).</summary>
public static class PkeJson
{
    public static System.Text.Json.JsonSerializerOptions Options() => new()
    {
        Converters =
        {
            new KnowledgeLevelJsonConverter(),
            new System.Text.Json.Serialization.JsonStringEnumConverter(),
        },
    };
}

/// <summary>D1 (v3) — vocabulario canónico de OBJETIVOS: el «para qué» de cada decisión, más
/// reutilizable que la acción misma (generaliza a familias nuevas).</summary>
public static class ObjectiveVocabulary
{
    public static readonly IReadOnlyList<string> Canonical = new[]
    {
        "minimizar-tolerancias",   // referencia en la cara funcional/mecanizada
        "mostrar-operaciones",     // vista elegida porque enseña el mecanizado
        "legibilidad",             // detalle/escala porque la principal no deja leer
        "identificacion",          // plano-plantilla: solo identifica la pieza
        "reutilizacion-plantilla", // mismo esquema entre gemelas/variantes
        "facilitar-montaje",       // posiciones/interfaz para el montador
        "facilitar-inspeccion",    // cotas verificables para el verificador
        "economia-de-cotas",       // espejo/simetría: acotar una vez
    };
}

/// <summary>C3 — las seis pasadas del análisis. Cada una emite hechos con su pasada en la
/// traza; la minería puede cruzar pasadas (una crítica repetida en decenas de planos es
/// candidata a knob).</summary>
public static class AnalysisPass
{
    public const string Describe = "describe";        // observación pura, sin interpretar
    public const string Explica = "explica";          // por qué está así
    public const string Critica = "critica";          // qué está mal / sobra / falta
    public const string Alternativas = "alternativas";// cómo lo haría distinto
    public const string Iso = "iso";                  // contraste con ISO 129 / oficio
    public const string Experto = "experto";          // qué haría un delineante senior

    public static readonly IReadOnlyList<string> Todas =
        new[] { Describe, Explica, Critica, Alternativas, Iso, Experto };
}

/// <summary>C5 — trazabilidad completa: con esto, cada hecho es REGENERABLE dentro de un año
/// (otro modelo, mismo contrato) y comparable. Fecha como texto ISO — la asigna el runner.</summary>
public sealed record AnalysisTrace(
    string QuestionId,
    string QuestionSetVersion,
    string Pass,                          // una de AnalysisPass
    string Model,                         // p.ej. "claude-fable-5", "gpt-5"
    IReadOnlyList<string> FragmentsUsed,  // qué partes del contexto sustentaron la respuesta
    string DateIso,
    int CostTokens);

/// <summary>C2 — un grupo del catálogo v2 (A-K).</summary>
public sealed record QuestionGroup(string Key, string Name);

/// <summary>C2 — catálogo v2: ~55 preguntas pequeñas en 11 grupos; cada una devuelve un JSON
/// corto (respuesta canónica + confianza + evidencia). El grupo K es la petición explícita
/// del usuario: delta sistema-vs-humano aterrizado en knobs y métricas.</summary>
public static class AnalysisQuestionSetV2
{
    public const string Version = "pke-v2";

    public static readonly IReadOnlyList<QuestionGroup> Groups = new QuestionGroup[]
    {
        new("a", "Referencias"), new("b", "Orden y secuencia"), new("c", "Función"),
        new("d", "Fabricación"), new("e", "Inspección"), new("f", "Layout"),
        new("g", "Normativa"), new("h", "Detalles y secciones"), new("i", "Vistas"),
        new("j", "Errores y omisiones"), new("k", "Delta sistema-vs-humano"),
        new("l", "Objetivo e intención"), new("m", "Oficio: complejidad y lectura"),
        new("n", "Selección de vistas por nivel"), new("o", "Tablas de información"),
    };

    private static AnalysisQuestion Q(string id, string text, string format) => new(id, text, format);

    public static readonly IReadOnlyList<AnalysisQuestion> V2 = new[]
    {
        // A — Referencias (el vocabulario canónico r del K3 v1 sigue vigente)
        Q("a1-referencia-primaria", "¿Qué referencia (datum) principal usa el plano?",
          "cara-izquierda|cara-derecha|cara-superior|cara-inferior|eje-central|sin-señal"),
        Q("a2-referencia-secundaria", "¿Qué segunda referencia usa, si la hay?",
          "misma lista que a1 | ninguna"),
        Q("a3-referencia-funcional", "¿La referencia elegida es la superficie funcional/mecanizada?",
          "si|no|sin-señal (+ por qué en WhyChain)"),
        Q("a4-datums-coherentes", "¿Los datums son coherentes entre vistas?", "si|no|parcial"),
        Q("a5-referencia-tolerancias", "¿La referencia reduce la acumulación de tolerancias?",
          "si|no|indiferente (+ cadena de motivos)"),
        // B — Orden y secuencia (vocabulario e del K3 v1)
        Q("b1-estrategia-acotacion", "¿Qué estrategia de acotación sigue?",
          "directa-minima|directa|chain-parcial|chain|mixta|baseline|sin-cotas"),
        Q("b2-que-acota-primero", "¿Qué acota primero el delineante?",
          "envolvente|criticas|patrones|posiciones"),
        Q("b3-secuencia-plano", "¿Qué secuencia siguió para crear el plano?",
          "vocabulario s del catálogo v1 (principal-*|multivista-*|vista-unica-directa)"),
        Q("b4-grupos-por-operacion", "¿Las cotas se agrupan por operación de fabricación?",
          "si|no|parcial"),
        Q("b5-cadenas", "¿Las cadenas de cotas son abiertas o cerradas?", "abiertas|cerradas|mixtas|no-hay"),
        // C — Función
        Q("c1-cotas-funcionales", "¿Qué cotas son funcionales (interfaz/montaje/tolerancia)?",
          "vocabulario f del catálogo v1 (envolvente-*|patron-*|posiciones-*|criticas-*|…)"),
        Q("c2-que-comunica", "¿Qué intenta comunicar el plano primero?",
          "forma|posiciones|proceso|interfaz|patron"),
        Q("c3-interfaz-montaje", "¿La interfaz de montaje está acotada explícitamente?", "si|no|parcial"),
        Q("c4-interfaz-vs-interno", "¿Separa cotas de interfaz de las internas?", "si|no|sin-señal"),
        Q("c5-cota-critica-montaje", "¿Qué cota rompería el montaje si cambiara?",
          "valor + vista (evidencia obligatoria)"),
        // D — Fabricación
        Q("d1-proceso-implicito", "¿Qué proceso de fabricación está implícito?",
          "corte-laser|plegado|soldadura|mecanizado|caldereria|montaje|mixto"),
        Q("d2-cotas-alineadas-proceso", "¿Las cotas están alineadas con ese proceso?", "si|no|parcial"),
        Q("d3-espesor-material", "¿El espesor/material queda señalizado?", "si|no|en-cajetin"),
        Q("d4-cotas-eliminables", "¿Qué cotas podrían eliminarse sin perder fabricación?",
          "repetidas-espejo|repetidas-parciales|derivables|ninguna"),
        Q("d5-listo-para-maquina", "¿El plano da lo que la máquina necesita (desarrollo/plantilla)?",
          "si|no|plantilla-externa (los suelos sin-cotas son plantilla-externa)"),
        // E — Inspección
        Q("e1-criticas-verificables", "¿Las cotas críticas son verificables tal como están?", "si|no|parcial"),
        Q("e2-primera-medida", "¿Qué mediría un verificador primero?", "valor + razón"),
        Q("e3-tolerancias", "¿Tolerancias explícitas o generales de cajetín?", "explicitas|generales|mixtas"),
        Q("e4-datums-inspeccion", "¿Los datums de inspección coinciden con los de diseño?", "si|no|sin-señal"),
        Q("e5-faltan-inspeccion", "¿Falta alguna cota de inspección?", "lista corta | ninguna"),
        // F — Layout
        Q("f1-vista-dominante", "¿La vista principal domina el área (%)?", "main% del digest + si|no"),
        Q("f2-cruces", "¿La colocación de cotas evita cruces/solapes?", "si|no|parcial"),
        Q("f3-escala", "¿La escala es adecuada al contenido?", "si|no (+ escala del digest)"),
        Q("f4-legibilidad", "¿Espaciado y legibilidad correctos?", "si|no|denso"),
        Q("f5-por-que-disposicion", "¿Por qué esta disposición de vistas y no otra?",
          "razón corta (WhyChain esperada)"),
        // G — Normativa
        Q("g1-patron-iso", "¿Qué patrón ISO 129/oficio aplica la disposición?", "nombre + dónde"),
        Q("g2-desviaciones-iso", "¿Qué desviaciones de ISO se observan?", "lista corta | ninguna"),
        Q("g3-simbolos", "¿Los símbolos normalizados son correctos?", "si|no|sin-señal"),
        Q("g4-cajetin-formato", "¿Rotulación y formato de hoja según norma de la casa?", "si|no|sin-señal"),
        Q("g5-error-u-oficio", "¿La desviación es error o oficio deliberado?", "error|oficio|dudoso"),
        // H — Detalles y secciones
        Q("h1-cuando-detalle", "¿Qué disparó cada vista de detalle?",
          "zona-densa|patron|geometria-pequena|no-hay"),
        Q("h2-cuando-seccion", "¿Qué disparó cada sección?", "interior|espesores|soldadura|no-hay"),
        Q("h3-descarga-en-detalle", "¿Qué % de cotas se descarga en detalles?", "det% del digest + valoración"),
        Q("h4-escalas-detalle", "¿Las escalas de los detalles son coherentes?", "si|no|no-hay"),
        Q("h5-detalle-falta-sobra", "¿Qué detalle falta o sobra?", "falta:<zona>|sobra:<vista>|ninguno"),
        // I — Vistas
        Q("i1-esquema-vistas", "¿Qué esquema de vistas usa?",
          "vocabulario s del catálogo v1"),
        Q("i2-por-que-n-ortogonales", "¿Por qué ese número de ortogonales?", "razón corta"),
        Q("i3-iso-para-que", "¿Hay isométrica y para qué sirve?", "orientacion|montaje|no-hay"),
        Q("i4-vista-sin-cotas", "¿Alguna vista es puramente referencial (sin cotas)?", "si|no"),
        Q("i5-vista-falta-sobra", "¿Qué vista falta o sobra?", "falta:<cara>|sobra:<vista>|ninguna"),
        // J — Errores y omisiones
        Q("j1-duplicadas", "¿Hay cotas duplicadas?", "si|no (+ rep% del digest)"),
        Q("j2-huerfanas", "¿Hay cotas huérfanas sin referencia clara?", "si|no|sin-señal"),
        Q("j3-falta-para-fabricar", "¿Falta información para fabricar?", "lista corta | nada"),
        Q("j4-inconsistencias", "¿Inconsistencias entre vistas?", "lista corta | ninguna"),
        Q("j5-primera-correccion", "¿Qué corregiría un revisor senior primero?", "una frase"),
        // K — Delta sistema-vs-humano (la pieza pedida por el usuario: conocimiento → knobs)
        Q("k1-delta-decision", "¿En qué difiere la decisión del motor (decisions.json) de la del humano?",
          "lista corta de diferencias | ninguna"),
        Q("k2-knob-que-acerca", "¿Qué knob del perfil (layout.*/pipeline.*) acercaría el motor al humano?",
          "knob=valor propuesto | ninguno"),
        Q("k3-metrica-captura", "¿Qué métrica del vector captura (o no) esta diferencia?",
          "métrica | ninguna-la-captura (candidata a métrica nueva)"),
        Q("k4-knob-inexpresable", "¿El humano hace algo que ningún knob actual puede expresar?",
          "si:<qué> (candidato a knob nuevo)|no"),
        Q("k5-mejora-u-oficio", "¿La diferencia humano-motor es mejora objetiva u oficio discutible?",
          "mejora|oficio|discutible"),
        // L — Objetivo e intención (v3/D1: el «para qué», más reutilizable que la acción)
        Q("l1-objetivo-referencia", "¿Qué intenta CONSEGUIR con la referencia elegida?",
          "ObjectiveVocabulary (p.ej. minimizar-tolerancias) + WhyChain"),
        Q("l2-objetivo-vista-principal", "¿Qué intenta conseguir con la vista principal elegida?",
          "ObjectiveVocabulary (p.ej. mostrar-operaciones)"),
        Q("l3-objetivo-detalle", "¿Qué intenta conseguir con cada detalle/sección?",
          "ObjectiveVocabulary (p.ej. legibilidad) | no-hay"),
        Q("l4-objetivo-estrategia", "¿Qué intenta conseguir con la estrategia de acotación?",
          "ObjectiveVocabulary (p.ej. economia-de-cotas|facilitar-inspeccion)"),
        Q("l5-objetivo-dominante", "¿Cuál es el objetivo DOMINANTE del plano entero?",
          "ObjectiveVocabulary (uno solo) + confianza"),
        // M — Oficio: complejidad y lectura (v3/D3; lo computable va al digest, esto es JUICIO)
        Q("m1-por-que-complejidad", "¿Por qué este plano necesita N vistas y otro similar una sola?",
          "razón corta citando la geometría (WhyChain esperada)"),
        Q("m2-densidad-adecuada", "¿La densidad de cotas es adecuada al tamaño de la hoja?",
          "baja|adecuada|excesiva (+ n y escala del digest)"),
        Q("m3-espacio-libre", "¿Cómo administra el espacio libre (respiración del plano)?",
          "holgado|equilibrado|saturado"),
        Q("m4-rompe-simetria", "¿Cuándo decide ROMPER la simetría (acotar ambos lados)?",
          "nunca|interfaz|tolerancia-distinta|sin-señal (+ evidencia)"),
        Q("m5-flujo-lectura", "¿En qué orden natural se leen las cotas del plano?",
          "envolvente-primero|patron-primero|proceso|sin-orden-claro"),
        // N — Selección de vistas POR NIVEL (v3/D6): fabricación · conjunto · montaje son tres
        // criterios distintos; esto es lo que el generador debe replicar vista a vista.
        Q("n1-nivel-plano", "¿Qué NIVEL de plano es: fabricación, conjunto o montaje?",
          "fabricacion|conjunto|montaje (+ la señal que lo delata)"),
        Q("n2-por-que-cada-vista", "¿Qué justifica CADA vista elegida (una razón por vista)?",
          "lista vista→razón (principal|cara-oculta|interior|patron|zona-densa|orientacion)"),
        Q("n3-vista-principal-por-que", "¿Por qué ESA vista es la principal en este nivel?",
          "mas-operaciones|mayor-envolvente|cara-de-montaje|desarrollo|unica-posible"),
        Q("n4-minimo-viable", "¿Cuál sería el conjunto MÍNIMO de vistas sin perder información?",
          "fórmula oN+iN+sN+dN + qué se pierde al quitar el resto"),
        Q("n5-diferencia-por-nivel", "¿En qué se diferencia esta selección de la del MISMO conjunto en otro nivel?",
          "razón corta (p.ej. el montaje añade iso y quita secciones)"),
        // O — Tablas de información (v3/D7): aparición, colocación respecto a las figuras y
        // con qué información están detalladas. Referencia: los 227 del delineante.
        Q("o1-que-tablas", "¿Qué tablas lleva el plano?",
          "partslist|revision|hole|bend|custom|ninguna (lista)"),
        Q("o2-donde-colocada", "¿Dónde se coloca cada tabla respecto a las figuras y al cajetín?",
          "zona (sup/med/inf × izq/centro/der) + pisa-vistas si|no + sobre-cajetin si|no"),
        Q("o3-que-informacion", "¿Con qué información (columnas) está detallada cada tabla?",
          "lista de títulos de columna"),
        Q("o4-por-que-esa-tabla", "¿Por qué esa tabla en este nivel de plano?",
          "identificar-piezas|trazabilidad|fabricacion-taladros|plegado|contrato-cliente"),
        Q("o5-tabla-falta-sobra", "¿Falta o sobra alguna tabla/columna respecto al oficio de la casa?",
          "falta:<cuál>|sobra:<cuál>|ninguna"),
    };

    /// <summary>Las preguntas de un grupo (clave a-o): el runner las lanza en bloques pequeños.</summary>
    public static IReadOnlyList<AnalysisQuestion> ByGroup(string groupKey) =>
        V2.Where(q => q.Id.StartsWith(groupKey, StringComparison.OrdinalIgnoreCase) &&
                      q.Id.Length > 1 && char.IsDigit(q.Id[1])).ToList();

    /// <summary>
    /// v4/E5 (93ª) — las preguntas que producen CAUSAS, en orden de prioridad. La revisión del
    /// usuario lo señaló con números: de los 541 hechos del K3, **0 llevaban cadena causal**. Se
    /// había clasificado mucho y explicado poco, y el catálogo tenía la culpa: empezaba por las
    /// preguntas de etiqueta (a1 «¿qué referencia usa?») y dejaba el porqué para el final.
    /// <para>El catálogo NO se reordena físicamente —los grupos A-O son cómo navega el analista y
    /// los ids son lo que citan los 541 hechos ya minados—: lo que se ordena es **el orden en que
    /// se preguntan**. Regla del analista: <b>la respuesta canónica es el índice; el porqué es el
    /// contenido</b>.</para>
    /// </summary>
    public static readonly IReadOnlyList<string> CausalFirstIds = new[]
    {
        // El «para qué» (grupo L): lo más reutilizable — generaliza a familias nuevas.
        "l5-objetivo-dominante", "l1-objetivo-referencia", "l2-objetivo-vista-principal",
        "l4-objetivo-estrategia", "l3-objetivo-detalle",
        // El porqué de cada VISTA (grupo N): lo que alimenta directamente al generador.
        "n3-vista-principal-por-que", "n2-por-que-cada-vista", "n4-minimo-viable",
        // El porqué del OFICIO y del layout.
        "m1-por-que-complejidad", "f5-por-que-disposicion", "i2-por-que-n-ortogonales",
        // El porqué de la REFERENCIA (el datum es donde más se juega la tolerancia).
        "a3-referencia-funcional", "a5-referencia-tolerancias",
        // Porqué de la tabla y juicio error-vs-oficio.
        "o4-por-que-esa-tabla", "g5-error-u-oficio",
    };

    /// <summary>El catálogo en el orden en que DEBE preguntarse (v4/E5): primero las causas,
    /// después el resto como soporte de evidencia. Determinista y sin perder ninguna pregunta.</summary>
    public static IReadOnlyList<AnalysisQuestion> ByCausalPriority()
    {
        var porId = V2.ToDictionary(q => q.Id, StringComparer.OrdinalIgnoreCase);
        var ordenadas = new List<AnalysisQuestion>(V2.Count);
        foreach (var id in CausalFirstIds)
            if (porId.TryGetValue(id, out var q)) ordenadas.Add(q);
        var yaPuestas = new HashSet<string>(ordenadas.Select(q => q.Id), StringComparer.OrdinalIgnoreCase);
        ordenadas.AddRange(V2.Where(q => !yaPuestas.Contains(q.Id)));
        return ordenadas;
    }
}

/// <summary>
/// C1 — el CONTEXTO COMPLETO de un plano (fase previa al análisis): el analista nunca deduce
/// lo que el sistema ya sabe. Extiende el <see cref="CaseBundle"/> con el estado del MOTOR:
/// cómo dibuja hoy (decisions + plano generado equivalente), con qué knobs (perfil de la
/// familia en calibracion-perfiles.csv) y contra qué métricas (vector/QA). Las rutas ausentes
/// van null y <see cref="MissingPieces"/> inventaría el hueco — misma filosofía que el bundle.
/// </summary>
public sealed record CaseContext(
    CaseBundle Bundle,
    string? GrammarJsonPath,        // assembly grammar / árbol del ensamblaje
    string? SemanticJsonPath,       // semántica / relaciones
    string? QaReportPath,           // QA del plano
    string? FichaFabricacionPath,   // información de fabricación
    string? PlanDocumentalPath,     // plan documental generado por el sistema
    string? GeneratedDrawingPath,   // el plano que el MOTOR generó para el mismo modelo (delta K)
    IReadOnlyDictionary<string, string>? KnobsProfile, // knobs vigentes de la familia
    string? MetricsSource)          // de dónde salen las métricas (banco/juez/corrida)
{
    public IReadOnlyList<string> MissingPieces()
    {
        var missing = new List<string>(Bundle.MissingPieces());
        if (GrammarJsonPath == null) missing.Add("grammar");
        if (SemanticJsonPath == null) missing.Add("semantica");
        if (QaReportPath == null) missing.Add("qa");
        if (FichaFabricacionPath == null) missing.Add("ficha-fabricacion");
        if (PlanDocumentalPath == null) missing.Add("plan-documental");
        if (GeneratedDrawingPath == null) missing.Add("plano-generado");
        if (KnobsProfile == null) missing.Add("knobs");
        if (MetricsSource == null) missing.Add("metricas");
        return missing;
    }

    /// <summary>Analizable en solo-datos (como el bundle). El grupo K exige además knobs y
    /// decisions del motor — sin ellos, el delta sistema-vs-humano no tiene sustancia.</summary>
    public bool DataReady => Bundle.DataReady;
    public bool DeltaReady => Bundle.DataReady && KnobsProfile != null;
}

/// <summary>C1 — construcción PURA del contexto (el descubrimiento de rutas vive en App).</summary>
public static class ContextBuilder
{
    /// <summary>Parsea el perfil de knobs de una familia desde el TEXTO de
    /// calibracion-perfiles.csv (`Familia;Coste;Evaluaciones;Actualizado;Parametros;Referencia`,
    /// parámetros `k=v` separados por `|`). Devuelve null si la familia no tiene perfil —
    /// el hueco se inventaría, no se inventa.</summary>
    public static IReadOnlyDictionary<string, string>? ParseKnobs(string csvText, string family)
    {
        foreach (var line in csvText.Split('\n').Skip(1))
        {
            var cols = line.TrimEnd('\r').Split(';');
            if (cols.Length < 5 || !cols[0].Trim().Equals(family.Trim(), StringComparison.OrdinalIgnoreCase))
                continue;
            var knobs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in cols[4].Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = kv.IndexOf('=');
                if (eq > 0) knobs[kv[..eq].Trim()] = kv[(eq + 1)..].Trim();
            }
            return knobs.Count > 0 ? knobs : null;
        }
        return null;
    }
}

/// <summary>C4 — la opinión de UN modelo sobre una pregunta (antes del consenso).</summary>
public sealed record ModelOpinion(string Model, string Answer, double Confidence, string Rationale);

/// <summary>
/// C4 — debate entre modelos: solo entra al almacén aquello en lo que AMBOS (todos) coinciden.
/// La discrepancia no se tira: se audita (una pregunta sistemáticamente discrepante está mal
/// formulada o es genuinamente ambigua — señal para la v3 del catálogo).
/// </summary>
public static class Consensus
{
    /// <summary>Consenso = ≥2 opiniones de MODELOS DISTINTOS y todas con la misma respuesta
    /// canónica (case-insensitive). Una sola opinión jamás es consenso — doctrina del plan.</summary>
    public static bool TryAgree(IReadOnlyList<ModelOpinion> opinions, out string agreedAnswer)
    {
        agreedAnswer = "";
        if (opinions.Count < 2) return false;
        if (opinions.Select(o => o.Model).Distinct(StringComparer.OrdinalIgnoreCase).Count() < 2)
            return false;
        var first = opinions[0].Answer;
        if (string.IsNullOrWhiteSpace(first)) return false;
        if (!opinions.All(o => string.Equals(o.Answer, first, StringComparison.OrdinalIgnoreCase)))
            return false;
        agreedAnswer = first;
        return true;
    }

    /// <summary>El hecho de consenso: fuente compuesta («consenso:m1+m2»), confianza = la MÍNIMA
    /// de las opiniones (el consenso nunca es más confiado que su miembro más escéptico).</summary>
    public static LlmFact? ToConsensusFact(
        string planoId, string family, string questionId,
        IReadOnlyList<ModelOpinion> opinions, IReadOnlyList<string> evidence,
        string? planoType = null, string questionSetVersion = AnalysisQuestionSetV2.Version)
    {
        if (!TryAgree(opinions, out var answer)) return null;
        var models = opinions.Select(o => o.Model.ToLowerInvariant())
            .Distinct().OrderBy(m => m, StringComparer.Ordinal);
        return new LlmFact(
            planoId, family, questionId, answer,
            string.Join(" | ", opinions.Select(o => $"{o.Model}: {o.Rationale}")),
            opinions.Min(o => o.Confidence), evidence,
            Source: "consenso:" + string.Join("+", models),
            QuestionSetVersion: questionSetVersion,
            PlanoType: planoType);
    }
}

/* v4/E1 (92ª-octies): aquí vivía el record `Principle`. Era un nivel de más — su único
   constructor legítimo ya era `FromPattern`, es decir: SIEMPRE fue el patrón minado con otra
   ropa. Lo sustituye `FactPattern.Statement()` en Core/DecisionMining, que dice la misma frase
   sin duplicar el tipo. Un concepto menos que mantener, cero información perdida. */
