using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Qué vista muestra los taladros REDONDOS, y con qué respaldo.</summary>
/// <param name="Required">Orientación que debe estar presente; null = no hay motivo para exigir ninguna.</param>
/// <param name="HoleCount">Taladros que ese eje agrupa (los que se verían redondos ahí).</param>
/// <param name="TotalHoles">Taladros reconocidos en total.</param>
/// <param name="Reason">Explicación legible — va al log y al informe: nada se exige en silencio.</param>
public sealed record HoleViewDecision(
    PlannedViewOrientation? Required,
    int HoleCount,
    int TotalHoles,
    string Reason);

/// <summary>
/// SELECTOR DE VISTA POR TALADROS (petición del usuario, 96ª): *«en los planos de fabricación, si
/// existen agujeros, una de las vistas seleccionadas debe ser aquella en la que aparecen visibles»*.
///
/// **La regla de oficio**: un taladro se acota donde se ve **REDONDO** — es decir, en la vista cuya
/// dirección de mirada es PARALELA a su eje. Visto de perfil, un taladro es un par de líneas ocultas
/// y su diámetro no se puede acotar ahí sin que el plano mienta sobre lo que mide.
///
/// **Qué hace**: agrupa los taladros por su eje (sin signo: un pasante mirado desde arriba o desde
/// abajo se ve redondo igual), toma el grupo MAYORITARIO y devuelve la vista estándar que lo mira de
/// frente. **No decide el plano entero**: solo dice «esta vista tiene que estar», y el llamador la
/// compone con la receta, la política de nº de vistas y la rejilla.
///
/// **Convención de ejes** (la del modelo de Inventor, que es la que usan `HoleFeature.Axis` y
/// `PlannedViewOrientation`): eje **Z** → se ve redondo desde **Top** · eje **Y** → desde **Front** ·
/// eje **X** → desde **Right**. Un eje oblicuo NO se fuerza: ninguna vista estándar lo muestra
/// redondo, y prometerlo sería peor que callar (haría falta una vista auxiliar, que es otro frente).
///
/// **Puro**: sin COM, sin estado, determinista. Decide; no dibuja.
/// </summary>
public static class HoleViewSelector
{
    /// <summary>Tolerancia angular para considerar un eje alineado con un eje principal.
    /// cos(20°) ≈ 0,94: por debajo, el taladro no se ve «redondo» sino claramente elíptico.</summary>
    public const double AxisAlignmentCos = 0.94;

    /// <summary>
    /// Decide qué vista debe estar presente para que los taladros se vean redondos.
    /// Sin taladros —o con todos oblicuos— devuelve `Required = null` **con su motivo**: la ausencia
    /// de exigencia también se explica.
    /// </summary>
    public static HoleViewDecision Decide(IReadOnlyList<HoleFeature> holes)
    {
        if (holes == null || holes.Count == 0)
            return new HoleViewDecision(null, 0, 0, "sin taladros reconocidos: no se exige vista");

        // Voto por eje principal. Sin signo (|componente|): un pasante se ve redondo desde los dos
        // lados, y exigir «Top» o «Bottom» por el sentido del eje sería una distinción sin diferencia.
        int votosX = 0, votosY = 0, votosZ = 0, oblicuos = 0;
        foreach (var h in holes)
        {
            var a = Normalize(h.Axis);
            var ax = Math.Abs(a.X);
            var ay = Math.Abs(a.Y);
            var az = Math.Abs(a.Z);

            if (az >= AxisAlignmentCos)      votosZ++;
            else if (ay >= AxisAlignmentCos) votosY++;
            else if (ax >= AxisAlignmentCos) votosX++;
            else                             oblicuos++;
        }

        var mejor = Math.Max(votosZ, Math.Max(votosY, votosX));
        if (mejor == 0)
            return new HoleViewDecision(null, 0, holes.Count,
                $"{holes.Count} taladro(s), todos con eje OBLICUO (>20° de los ejes principales): " +
                "ninguna vista estándar los muestra redondos ⇒ no se exige ninguna (haría falta auxiliar)");

        // Desempate por orden Z > Y > X (Top primero): es el orden en que el delineante mira una
        // pieza de fabricación, y sobre todo es DETERMINISTA — dos corridas iguales deben decidir
        // igual, que es requisito para que cualquier A/B signifique algo.
        var (orientacion, cuenta) =
            votosZ == mejor ? (PlannedViewOrientation.Top,   votosZ) :
            votosY == mejor ? (PlannedViewOrientation.Front, votosY) :
                              (PlannedViewOrientation.Right, votosX);

        var nota = oblicuos > 0 ? $"; {oblicuos} oblicuo(s) sin vista estándar" : "";
        return new HoleViewDecision(orientacion, cuenta, holes.Count,
            $"{cuenta} de {holes.Count} taladro(s) se ven REDONDOS en '{orientacion}' " +
            $"(eje alineado){nota} ⇒ esa vista debe estar");
    }

    private static Vec3 Normalize(Vec3 v)
    {
        var len = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return len < 1e-9 ? new Vec3(0, 0, 0) : new Vec3(v.X / len, v.Y / len, v.Z / len);
    }
}
