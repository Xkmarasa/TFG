using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Qué vista muestra el PERFIL de los plegados (los ángulos visibles), y con qué respaldo.</summary>
/// <param name="Required">Orientación que debe estar presente; null = no hay motivo para exigir ninguna.</param>
/// <param name="BendFaceCount">Caras de pliegue que ese eje agrupa (las que votaron por él).</param>
/// <param name="GroupCount">Grupos de eje principal con voto (X/Y/Z distintos) — &gt;1 significa
/// pliegues en ejes perpendiculares, que en v1 se DECLARAN sin exigir segunda vista.</param>
/// <param name="Reason">Explicación legible — va al log y al informe: nada se exige en silencio.</param>
public sealed record BendViewDecision(
    PlannedViewOrientation? Required,
    int BendFaceCount,
    int GroupCount,
    string Reason);

/// <summary>
/// 🧭 SELECTOR DE VISTA POR EJE DE PLEGADO (B3 del frente de chapa plegada, PENDIENTES §1.7-bis;
/// 30ª entrega). El hueco medido en la 28ª: el motor da a una chapa `Bent` UNA sola ortogonal
/// acotable (el Desarrollo) donde el delineante usa 3-4 — le falta la vista de la pieza PLEGADA.
///
/// **La regla de oficio** (espejo exacto de <see cref="HoleViewSelector"/>): el ÁNGULO de un
/// pliegue se ve mirando A LO LARGO de su eje — ahí el plegado es un perfil (la L, la U, el arco)
/// y el ángulo/radio se puede acotar; mirado de frente, el pliegue es solo una arista y el plano
/// mentiría. Una ROLADA (360°) es el mismo caso, no una rama especial: mirando a lo largo del eje
/// del rodillo se ve la CURVA completa (la circunferencia).
///
/// **La señal — el eje en espacio de MODELO** (la observación de la 29ª demostró que el eje del
/// desarrollo NO basta: `FlatBendResults` da todas las direcciones en coordenadas del flat
/// pattern, todas `(0,1,0)`): cada pliegue del cuerpo PLEGADO es una cara CILÍNDRICA cuyo eje ES
/// el eje del pliegue en modelo — y ese cuerpo ya lo lee `InventorFeatureReader` en producción
/// para toda pieza (chapa incluida) desde la 83ª. La rolada es su caso extremo: el cilindro es
/// casi todo el cuerpo.
///
/// **El discriminador pliegue/punzonado** (`HoleRecognitionEngine` reconocería como «agujero»
/// también la cara interior de un pliegue — cilíndrica interna las dos): la EXTENSIÓN a lo largo
/// del eje. Un taladro punzonado en chapa nunca es más profundo que el ESPESOR; una cara de
/// pliegue se extiende a lo largo de la LÍNEA de pliegue, siempre mucho mayor. El umbral es un
/// ratio en espacio de MODELO (extensión &gt; 1,5×espesor) — inmune a la escala del papel, la
/// lección del umbral de anclas (ARQUITECTURA §22.5).
///
/// **El recuento como cross-check declarado** (hallazgo de la 29ª: `FlatBendResults` da 2
/// resultados por pliegue — las dos caras): un pliegue aporta cara interior + exterior, así que
/// lo esperable son ≈2 caras cilíndricas por pliegue. Si no casa, se DECLARA en el motivo — es
/// dato para leer en corrida, nunca una suposición que tumbe la decisión.
///
/// **Qué hace**: filtra punzonados, agrupa las caras de pliegue por eje principal (sin signo: el
/// perfil se ve igual desde los dos extremos del eje), toma el grupo MAYORITARIO y devuelve la
/// vista estándar que mira a lo largo de él. **No decide el plano entero**: solo dice «esta vista
/// tiene que estar», y el llamador la emite como `Required` al `ViewAuthorityEngine` — la vía de
/// los taladros, donde un Required jamás desaparece en silencio.
///
/// **Convención de ejes** (la del modelo de Inventor, la misma de `HoleViewSelector`): eje **Z**
/// → el perfil se ve desde **Top** · eje **Y** → desde **Front** · eje **X** → desde **Right**.
/// Un eje oblicuo NO se fuerza: ninguna vista estándar muestra su perfil (haría falta una
/// auxiliar, que es otro frente) y se declara.
///
/// **Puro**: sin COM, sin estado, determinista. Decide; no dibuja.
/// </summary>
public static class BendViewSelector
{
    /// <summary>Tolerancia angular para considerar un eje alineado con un eje principal —
    /// el MISMO criterio que los taladros (cos 20° ≈ 0,94): más allá, el perfil sale sesgado.</summary>
    public const double AxisAlignmentCos = 0.94;

    /// <summary>Extensión mínima de una cara cilíndrica a lo largo de su eje, en múltiplos del
    /// ESPESOR, para contarla como pliegue y no como taladro punzonado. Un punzonado no puede
    /// ser más profundo que el espesor (1,0×); el margen a 1,5× absorbe la imprecisión del
    /// lector sin acercarse a una línea de pliegue real (siempre ≫ espesor).</summary>
    public const double BendExtentThicknessFactor = 1.5;

    /// <summary>
    /// Decide qué vista debe estar presente para que los PLIEGUES muestren su perfil. Sin señal
    /// —sin caras cilíndricas, todas punzonado, o ejes oblicuos— devuelve `Required = null`
    /// **con su motivo**: la ausencia de exigencia también se explica (D7).
    /// </summary>
    /// <param name="cylindricalFaces">Caras del cuerpo PLEGADO (basta pasar todas: aquí se
    /// filtran las cilíndricas). Ejes en espacio de MODELO.</param>
    /// <param name="thicknessCm">Espesor de la chapa en cm de modelo; ≤0 = no declarado
    /// (el filtro de punzonados no se aplica y se dice).</param>
    /// <param name="bendCount">Pliegues según <c>smd.Bends.Count</c> — el recuento REAL
    /// (los resultados del flat pattern van por pares de caras, 29ª).</param>
    public static BendViewDecision Decide(
        IReadOnlyList<Face3D> cylindricalFaces, double thicknessCm, int bendCount)
    {
        if (bendCount <= 0)
            return new BendViewDecision(null, 0, 0, "sin pliegues declarados (Bends=0): no se exige vista");

        // B3.1 (30ª): las CÓNICAS también son caras de pliegue — el eje de un cono rolado ES el
        // eje de la rolada (el Cono de la tolva caía como «sin señal» por la omisión del lector).
        // Solo llegan con `EnableBendFaceReading`; sin él, esta línea ve lo mismo de siempre.
        var cilindros = (cylindricalFaces ?? Array.Empty<Face3D>())
            .Where(f => (f.Kind == FaceKind.Cylindrical || f.Kind == FaceKind.Conical) && f.RadiusCm > 0)
            .ToList();
        if (cilindros.Count == 0)
            return new BendViewDecision(null, 0, 0,
                $"{bendCount} pliegue(s) declarados pero el cuerpo no expone caras cilíndricas/cónicas: " +
                "sin eje en espacio de MODELO — no se exige vista (se declara, no se inventa)");

        // ── Filtro de PUNZONADOS: extensión ≤ 1,5×espesor = taladro (vota en HoleViewSelector,
        // no aquí). Sin espesor declarado no se filtra nada, y se dice.
        List<Face3D> candidatas;
        string notaFiltro;
        if (thicknessCm > 0)
        {
            candidatas = cilindros.Where(f => f.ExtentCm > BendExtentThicknessFactor * thicknessCm).ToList();
            var descartadas = cilindros.Count - candidatas.Count;
            notaFiltro = descartadas > 0
                ? $"; {descartadas} cilíndrica(s) descartadas como taladro (extensión ≤ {BendExtentThicknessFactor:0.0}×espesor)"
                : "";
        }
        else
        {
            candidatas = cilindros;
            notaFiltro = "; ⚠️ espesor no declarado: sin filtro de punzonado";
        }

        if (candidatas.Count == 0)
            return new BendViewDecision(null, 0, 0,
                $"{bendCount} pliegue(s) declarados pero las {cilindros.Count} cilíndrica(s) del cuerpo " +
                "son punzonados (extensión ≤ espesor): sin cara de pliegue legible — no se exige vista");

        // ── Voto por eje principal, sin signo: el perfil del plegado se ve igual desde los dos
        // extremos del eje (como el pasante de los taladros).
        int votosX = 0, votosY = 0, votosZ = 0, oblicuas = 0;
        foreach (var f in candidatas)
        {
            var a = f.Direction.Normalized();
            var ax = Math.Abs(a.X);
            var ay = Math.Abs(a.Y);
            var az = Math.Abs(a.Z);

            if (az >= AxisAlignmentCos)      votosZ++;
            else if (ay >= AxisAlignmentCos) votosY++;
            else if (ax >= AxisAlignmentCos) votosX++;
            else                             oblicuas++;
        }

        var grupos = (votosX > 0 ? 1 : 0) + (votosY > 0 ? 1 : 0) + (votosZ > 0 ? 1 : 0);

        // ── Cross-check del recuento (29ª: dos caras por pliegue), SIEMPRE declarado.
        var esperadas = 2 * bendCount;
        var cruce = candidatas.Count == esperadas
            ? $"{candidatas.Count} caras = 2/pliegue (casa con los pares de FlatBendResults)"
            : $"{candidatas.Count} cara(s) para {bendCount} pliegue(s) (≠{esperadas}: se declara)";

        var mejor = Math.Max(votosZ, Math.Max(votosY, votosX));
        if (mejor == 0)
            return new BendViewDecision(null, 0, 0,
                $"{candidatas.Count} cara(s) de pliegue, todas con eje OBLICUO (>20° de los ejes " +
                "principales): ninguna vista estándar muestra su perfil ⇒ no se exige ninguna " +
                $"(haría falta auxiliar){notaFiltro} · recuento: {cruce}");

        // Desempate Z > Y > X — el mismo orden determinista de los taladros: dos corridas
        // iguales deben decidir igual, requisito de cualquier A/B.
        var (orientacion, cuenta, eje) =
            votosZ == mejor ? (PlannedViewOrientation.Top,   votosZ, "Z") :
            votosY == mejor ? (PlannedViewOrientation.Front, votosY, "Y") :
                              (PlannedViewOrientation.Right, votosX, "X");

        var notaOblicuas = oblicuas > 0 ? $"; {oblicuas} oblicua(s) sin vista estándar" : "";
        var notaGrupos = grupos > 1
            ? $"; ⚠️ {grupos - 1} grupo(s) de eje perpendiculares SIN vista exigida (v1: solo el mayoritario)"
            : "";
        return new BendViewDecision(orientacion, cuenta, grupos,
            $"{cuenta} de {candidatas.Count} cara(s) de pliegue con eje {eje} ⇒ el perfil del plegado " +
            $"se ve en '{orientacion}' (mirando a lo largo del eje)" +
            $"{notaOblicuas}{notaGrupos}{notaFiltro} · recuento: {cruce}");
    }
}
