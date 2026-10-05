using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Contenido observado en cada canto de una placa. Describe; NO decide.</summary>
/// <param name="FaceAxis">Eje de la NORMAL de la cara grande (`"X"`/`"Y"`/`"Z"`), o null si la placa no se reconoce.</param>
/// <param name="FaceHoles">Taladros que atraviesan la CARA (eje ‖ normal): no distinguen cantos.</param>
/// <param name="EdgeHolesByAxis">Taladros de CANTO por eje: los que sí distinguirían un canto de otro.</param>
/// <param name="Unclassified">Taladros cuyo eje no se alinea con ningún eje principal (oblicuos): declarados, no repartidos.</param>
/// <param name="UnreadableReason">Por qué no se pudo leer, cuando `FaceAxis` es null. **Existe
/// porque el primer mensaje CONFUNDÍA DOS CAUSAS** (31ª): decía «sin cara plana alineada con un
/// eje» tanto cuando el lector no devuelve cuerpo —el `cuerpo null` que B3 ya cazó en P004— como
/// cuando sí hay caras pero la mayor está OBLICUA (P008, P018: 5 y 2 planos de apoyo leídos).
/// Son problemas distintos —uno es del LECTOR, el otro de la PIEZA— y atribuirlos igual dirige
/// mal el trabajo.</param>
public sealed record FlatPlateEdgeReading(
    string? FaceAxis,
    int FaceHoles,
    IReadOnlyDictionary<string, int> EdgeHolesByAxis,
    int Unclassified,
    string? UnreadableReason = null)
{
    /// <summary>¿Hay algo que permita DISTINGUIR un canto de otro? (la pregunta del experimento)</summary>
    public bool Discriminates => EdgeHolesByAxis.Values.Count(v => v > 0) == 1;

    /// <summary>El canto con contenido, si y solo si hay exactamente uno. Null = no discrimina.</summary>
    public string? ContentEdgeAxis =>
        Discriminates ? EdgeHolesByAxis.First(kv => kv.Value > 0).Key : null;
}

/// <summary>
/// 🔬 **EL EXPERIMENTO DEL CANTO CON CONTENIDO** (31ª, PLAN_COBERTURA §8.6 — orden del usuario).
///
/// **La pregunta que responde**: a la chapa `Flat` le falta una vista (medido: 4 de 4 pares · 19
/// placas humanas llevan cara + otra) y hay DOS cantos candidatos, pero **ninguna hipótesis de
/// envolvente elige entre ellos** — corto 58 % · largo 42 % · siempre-Y 54 %, una moneda al aire.
///
/// 🙋 **El diagnóstico del usuario**: *«el delineante no elige el canto por proporciones, lo elige
/// por CONTENIDO — el canto que contiene información funcional o de fabricación»*. Es decir: el
/// 58/42 no es ruido, **es falta de señal** (la envolvente no sabe dónde hay taladros, cortes,
/// nervios ni soldaduras).
///
/// **Y por qué se puede empezar HOY sin features nuevas**: `HoleFeature` ya lleva `Axis` y
/// `Position` y está en producción (`HoleRecognitionEngine`, consumido por `HoleViewSelector`).
/// Un taladro cuyo eje cae **EN el plano de la placa** es literalmente un **taladro de canto** —
/// solo que nadie le hacía esa pregunta. Esta clase la hace.
///
/// ⚠️ **Alcance HONESTO, declarado**: los taladros son **una parte** del contenido, no todo. Si
/// esta lectura no explica la elección del delineante, lo que queda demostrado es que hacen falta
/// las features que hoy NO se leen (cortes · pestañas · nervios · preparaciones de soldadura) y
/// el `Scope` feature→caras — el frente entero de §2 del plan. **Los dos resultados enseñan algo.**
///
/// **Observación pura: no decide, no emite `Required`, no cambia la salida.**
/// </summary>
public static class FlatPlateEdgeContent
{
    /// <summary>
    /// Coseno mínimo para afirmar que un eje está alineado con un eje principal. Es la MISMA
    /// constante que usan `HoleViewSelector` y `BendViewSelector` — un eje oblicuo no se fuerza.
    /// </summary>
    public const double AxisAlignmentCos = HoleViewSelector.AxisAlignmentCos;

    private static readonly string[] Ejes = { "X", "Y", "Z" };

    private static double Comp(Vec3 v, string eje) => eje switch
    {
        "X" => v.X, "Y" => v.Y, _ => v.Z,
    };

    /// <summary>Eje principal con el que se alinea una dirección, o null si es oblicua.</summary>
    private static string? AlignedAxis(Vec3 dir)
    {
        var n = Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y + dir.Z * dir.Z);
        if (n <= 0) return null;
        foreach (var eje in Ejes)
            if (Math.Abs(Comp(dir, eje)) / n >= AxisAlignmentCos) return eje;
        return null;
    }

    /// <summary>
    /// Lee el contenido de los cantos. <paramref name="body"/> da la CARA de la placa (la normal
    /// de la cara plana de mayor área) y <paramref name="holes"/> el contenido a repartir.
    /// Devuelve una lectura con `FaceAxis = null` si la placa no se reconoce — y entonces no se
    /// afirma nada (D7).
    /// </summary>
    public static FlatPlateEdgeReading Read(Body3D? body, IReadOnlyList<HoleFeature>? holes)
    {
        var vacio = new Dictionary<string, int>(StringComparer.Ordinal);
        if (body == null)
            return new FlatPlateEdgeReading(null, 0, vacio, 0, "sin cuerpo 3D legible (límite del LECTOR)");

        // La CARA de la placa = la cara plana de mayor área; su normal marca el eje fino.
        var caraGrande = body.PlanarFaces
            .OrderByDescending(f => f.AreaCm2)
            .FirstOrDefault();
        // ⭐ 31ª — LA CAUSA MÁS FRECUENTE NO ES «CARA OBLICUA», ES «NO ES UNA PLACA».
        // Al mirar los planos de las tres piezas que salían «no reconocidas» se vio que **P004 es
        // un CONO** (desarrollo semicircular, plegada trapezoidal con Ø865 — la rolada cónica que
        // B3.1 arregló) y **P018 un TUBO ROLADO cortado en ángulo** (contorno ondulado, plegada
        // con Ø150). No son placas giradas: **son superficies de REVOLUCIÓN**, y preguntarle a un
        // lector de placas por su canto es un error de categoría. Distinguirlo importa: «oblicua»
        // sugiere un problema de MODELADO que alguien intentaría corregir enderezando la pieza;
        // «rolada» dice que la pregunta no aplica y que su vista la decide `BendViewSelector`.
        var revolucion = body.Faces.Count(f => f.Kind is FaceKind.Cylindrical or FaceKind.Conical);
        var planas = body.PlanarFaces.Count();
        if (caraGrande == null)
            return new FlatPlateEdgeReading(null, 0, vacio, 0,
                revolucion > 0
                    ? $"no es una PLACA: superficie de REVOLUCIÓN ({revolucion} cara(s) cilíndrica(s)/cónica(s), 0 planas) — su vista la decide BendViewSelector, no este lector"
                    : "el cuerpo no tiene NINGUNA cara plana");
        var ejeCara = AlignedAxis(caraGrande.Direction);
        if (ejeCara == null)
            return new FlatPlateEdgeReading(null, 0, vacio, 0,
                revolucion > planas
                    ? $"no es una PLACA: dominan las caras de REVOLUCIÓN ({revolucion} cilíndricas/cónicas contra {planas} planas) — rolada o cónica, la pregunta del canto no aplica"
                    : "la cara plana mayor está OBLICUA (pieza modelada girada respecto a los ejes): " +
                      "ninguna vista ortogonal la representa, así que inferir un canto no sería seguro");

        var porEje = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var eje in Ejes)
            if (eje != ejeCara) porEje[eje] = 0;

        int deCara = 0, oblicuos = 0;
        foreach (var h in holes ?? Array.Empty<HoleFeature>())
        {
            var eje = AlignedAxis(h.Axis);
            if (eje == null) { oblicuos++; continue; }
            if (eje == ejeCara) deCara++;
            else porEje[eje]++;
        }

        return new FlatPlateEdgeReading(ejeCara, deCara, porEje, oblicuos);
    }

    /// <summary>Una línea para la traza `[Canto]`: qué se ha visto y si DISTINGUE algo.</summary>
    public static string Describe(FlatPlateEdgeReading r)
    {
        if (r.FaceAxis == null)
            return $"placa no reconocida — {r.UnreadableReason ?? "causa no declarada"}";
        var cantos = string.Join(" · ", r.EdgeHolesByAxis.Select(kv => $"canto {kv.Key}: {kv.Value}"));
        var veredicto = r.ContentEdgeAxis is { } eje
            ? $"DISCRIMINA → canto {eje}"
            : r.EdgeHolesByAxis.Values.All(v => v == 0)
                ? "NO discrimina (ningún canto tiene taladros)"
                : "NO discrimina (los dos cantos tienen taladros)";
        return $"cara={r.FaceAxis} · taladros de cara={r.FaceHoles} · {cantos}" +
               (r.Unclassified > 0 ? $" · {r.Unclassified} oblicuo(s) declarado(s)" : "") +
               $" ⇒ {veredicto}";
    }
}
