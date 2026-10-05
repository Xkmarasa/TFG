namespace InventorDrawingAutomation.Core.Learning;

// ─────────────────────────────────────────────────────────────────────────────
//  PLS-4a / Profesor P1-P2 (PLAN_PROFESSIONAL_LEARNING_SYSTEM.md +
//  PLAN_PROFESOR_DELINEANTE.md, 90ª): el CASO formal — la unidad del CBR.
//  ENTRADA = la «clase» de la pieza (ficha P1); SALIDA = el plan de acotación
//  reconstruido (P2). Todo desde señal EXISTENTE (decisiones + firmas); la ficha
//  COMPLETA (features 3D/material/bbox del delineante) llega con PLS-3 (F24/F10)
//  — los campos opcionales quedan null hasta entonces, jamás se inventan.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// FICHA DE CLASE de la pieza (Profesor P1, v1): lo que describe a la pieza ANTES de comparar
/// cotas. v1 honesta = familia + extensión del modelo + contexto observable del plano (mismo
/// criterio que <c>ReferenceLibrary.ContextMetrics</c>: estructura, nunca presentación). La
/// geometría 3D (features/simetría/complejidad) entra cuando PLS-3 exista.
/// </summary>
public sealed record PieceClass(
    string Family,              // familia de la biblioteca/clasificador ("" = desconocida)
    string? ModelExtension,     // ".ipt" pieza / ".iam" conjunto-montaje / null = sin señal (F25)
    int DimensionCount,
    int ViewCount,
    int DetailCount,
    int SectionCount,           // real desde C2/E7
    int IsoCount);

/// <summary>Esquema de referencias del plano, deducido de la firma (cadenas vs baseline).</summary>
public enum AcotationScheme { None, Chain, Baseline, Mixed }

/// <summary>
/// PLAN DE ACOTACIÓN reconstruido (Profesor P2, v1): el «plan mental» del delineante — no las
/// cotas. Incluye las señales NEGATIVAS (qué vistas estándar NO usó), que hasta ahora no se
/// registraban. <see cref="UnusedStandardViews"/> es HEURÍSTICO (catálogo estándar del generador
/// contra nombres normalizados): señal débil a propósito, nunca se promociona sola a política.
/// </summary>
public sealed record AcotationPlan(
    string? MainViewName,                      // proxy: la vista que concentra la acotación
    IReadOnlyList<string> UsedViewNames,       // orden = nº de decisiones desc
    IReadOnlyList<string> UnusedStandardViews, // heurístico (ver doc)
    bool UsesIso,
    bool UsesSection,
    bool UsesDetail,
    string? PrimaryDatum,                      // moda de ReferenceGeometry (cara-*) — datum v1
    string? SecondaryDatum,                    // segunda moda
    AcotationScheme Scheme,
    double DetailDimensionPct);

/// <summary>UN caso de la biblioteca CBR: clase (entrada) → plan (salida).</summary>
public sealed record DrawingCase(string Id, PieceClass Class, AcotationPlan Plan);
