namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// MOTOR DE NORMAS v1 (plan_evolucion4, FASE 9): el punto único donde vive la normativa de
/// delineación aplicable — hasta hoy repartida en constantes de los planners. v1 centraliza lo
/// que ya estaba normado en el código (escalas estándar de ampliación de detalle ISO 5455 y la
/// identidad de la norma de acotación de referencia) con SELECCIÓN por proyecto: cambiar de
/// norma = asignar <see cref="Current"/> (disciplina de interruptores — el único escritor
/// legítimo además del inicializador es la configuración de proyecto/calibración; el default
/// reproduce el comportamiento vigente EXACTO). Ampliar la norma = añadir campos aquí y
/// consumirlos desde los planners, nunca al revés.
///
/// AMPLIACIÓN 85ª (D7): la norma gana TIPOGRAFÍA y ESCALAS DE HOJA con defaults ISO. HOY solo
/// DECLARADOS — los planners siguen con sus constantes (`DrawingLayoutHelpers.OuterMarginCm=1.0`
/// coincide con <see cref="DraftingStandard.OuterMarginMm"/>; `MinDimensionTextSpacingCm=1.3` es
/// separación de TEXTOS, otra magnitud que la de líneas de cota). CONSUMIRLOS desde los planners
/// es la migración gated a corrida IDÉNTICAS. Sin consumo = sin regresión posible.
/// </summary>
public sealed record DraftingStandard(
    /// <summary>Identidad legible ("UNE 1-039-94 / ISO 129 / ISO 5455").</summary>
    string Name,
    /// <summary>Escalas ESTÁNDAR de ampliación de una vista de detalle, de mayor a menor
    /// preferencia (consumidas por <c>DetailFencePlanner</c>).</summary>
    IReadOnlyList<double> DetailScales,
    /// <summary>Altura del texto de COTA en mm (serie normalizada ISO 3098: 2,5/3,5/5/7/10).
    /// Declarado, aún sin consumidor (85ª).</summary>
    double DimensionTextHeightMm,
    /// <summary>Altura del texto de NOTAS/rótulos en mm (un escalón por encima de la cota en la
    /// serie ISO 3098). Declarado, aún sin consumidor (85ª).</summary>
    double NoteTextHeightMm,
    /// <summary>Separación mínima entre líneas de cota PARALELAS en mm (ISO 129-1).
    /// Declarado, aún sin consumidor (85ª).</summary>
    double MinDimensionSpacingMm,
    /// <summary>Margen exterior del área útil de la hoja en mm. Coincide con el vigente
    /// `OuterMarginCm=1.0`. Declarado, aún sin consumidor (85ª).</summary>
    double OuterMarginMm,
    /// <summary>Escalas normalizadas de HOJA (serie principal ISO 5455), de mayor a menor;
    /// incluye SIEMPRE 1:1. Declarado, aún sin consumidor (85ª).</summary>
    IReadOnlyList<double> SheetScales,
    /// <summary>93ª-septies (E8, consumo real) — las escalas que el LAYOUT usa de verdad al elegir
    /// hoja y escala, de más alejada a más cercana. **No son la serie ISO 5455 pura**: incluyen
    /// 0,005 (1:200) y 0,04 (1:25), que el motor necesita para estructuras grandes. Se declaran
    /// aquí para que la norma sea el ÚNICO sitio donde viven, sin cambiar ni un valor —
    /// `DrawingLayoutHelpers` las consume. Migrar el layout a `SheetScales` (ISO puro) SÍ cambiaría
    /// la elección de escala ⇒ es una A/B aparte, no una migración.</summary>
    IReadOnlyList<double> LayoutScales);

public static class DraftingStandards
{
    /// <summary>La norma del proyecto: UNE 1-039-94 (acotación) + ISO 129 + escalas ISO 5455
    /// {5:1, 3:1, 2:1, 1:1} — exactamente los valores vigentes del código — + tipografía ISO 3098
    /// (cota 3,5 mm, notas 5 mm), separación de líneas de cota 7 mm (ISO 129-1), margen 10 mm y
    /// serie principal de escalas de hoja ISO 5455 (85ª, declarados sin consumidor).</summary>
    public static readonly DraftingStandard Une = new(
        "UNE 1-039-94 / ISO 129 / ISO 5455",
        DetailScales: new[] { 5.0, 3.0, 2.0, 1.0 },
        DimensionTextHeightMm: 3.5,
        NoteTextHeightMm: 5.0,
        MinDimensionSpacingMm: 7.0,
        OuterMarginMm: 10.0,
        SheetScales: new[] { 10.0, 5.0, 2.0, 1.0, 0.5, 0.2, 0.1, 0.05, 0.02, 0.01 },
        // Los 12 valores VIGENTES del layout, copiados tal cual (incluye 0,005 y 0,04, fuera de
        // ISO 5455): el consumo es idéntico por construcción.
        LayoutScales: new[] { 0.005, 0.01, 0.02, 0.04, 0.05, 0.1, 0.2, 0.5, 1.0, 2.0, 5.0, 10.0 });

    /// <summary>Norma ACTIVA. MUTABLE con la disciplina de los interruptores: default = UNE
    /// (comportamiento vigente); una configuración por proyecto/cliente la sustituiría entera.</summary>
    public static DraftingStandard Current = Une;
}
