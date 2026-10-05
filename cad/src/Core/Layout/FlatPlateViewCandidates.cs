namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Geometría de una chapa PLANA con forma de placa y las vistas de CANTO que admite.
/// **Declara candidatos; NO elige** — y esa contención es el resultado de una medida, no
/// prudencia decorativa (ver «Por qué no decide»).
/// </summary>
/// <param name="FaceAxis">Eje FINO: la vista de cara mira a lo largo de él (`"X"`/`"Y"`/`"Z"`).</param>
/// <param name="ShortEdgeAxis">Eje en-plano de MENOR extensión.</param>
/// <param name="LongEdgeAxis">Eje en-plano de MAYOR extensión.</param>
/// <param name="Slenderness">Proporción `min(en-plano) / espesor` — cuán placa es la placa.</param>
public sealed record FlatPlateShape(
    string FaceAxis,
    string ShortEdgeAxis,
    string LongEdgeAxis,
    double Slenderness);

/// <summary>
/// 🪞 **LA CHAPA PLANA Y SU VISTA DE CANTO** (31ª, PLAN_COBERTURA_VISTAS_100 §8).
///
/// **El hueco que lo motiva, medido**: en las chapas con par humano el motor da a la `Flat`
/// **exactamente UNA** ortogonal y el delineante usa **2,25 de media — 4 de 4 por encima**. Y la
/// causa está localizada: `techo = 1` gobierna solo las `AdditionProposals`, la `Bent` llega a 2
/// porque su Plegada entra como `Required` (que el engine nunca veta) y **la plana no tiene
/// ningún productor de `Required`** ⇒ se queda en una vista **por construcción**.
///
/// **Lo que esta clase aporta**: reconocer la PLACA por su geometría —el criterio «espesor de
/// placa» (proporción ≥ 4) que la 21ª estableció por dato y que vive en la matriz de cobertura
/// **sin productor**— y declarar los DOS ejes de canto que admite, con su extensión.
///
/// ⛔ **POR QUÉ NO DECIDE CUÁL (y es la parte importante)**. Se contrastaron las tres hipótesis
/// razonables contra **19 placas humanas del corpus / 24 vistas añadidas**:
/// | hipótesis | aciertos |
/// |---|---|
/// | mira por el eje en-plano **CORTO** (enseñar el canto largo) | 14/24 = **58 %** |
/// | mira por el eje en-plano **LARGO** | 10/24 = **42 %** |
/// | es **siempre Y** (o sea: convención de modelado, no oficio) | 13/24 = **54 %** |
/// **58/42 es una moneda al aire**: no hay regla geométrica que sostenga la elección, y el 54 %
/// descarta también la explicación de convención. Elegir aquí sería INVENTAR (D7). La pista que
/// queda por explorar es que el delineante escoja por CONTENIDO —el canto donde hay algo que
/// enseñar— y eso es señal de features, no de envolvente: `EjesDominantes` del plan.
///
/// ⇒ Mientras la elección no tenga dato, esto es **observación pura y sin consumidor**. Nadie
/// emite `Required` desde aquí.
/// </summary>
public static class FlatPlateViewCandidates
{
    /// <summary>
    /// Proporción mínima entre el menor lado en-plano y el espesor para llamarlo PLACA.
    /// **4** es el umbral «espesor de placa» de la 21ª, ya validado como exigencia de vista.
    /// </summary>
    public const double PlateSlendernessMin = 4.0;

    /// <summary>
    /// Describe la placa a partir de su envolvente, o `null` si no tiene forma de placa (y
    /// entonces no se afirma nada: ni candidatos ni exigencia).
    /// </summary>
    public static FlatPlateShape? TryDescribe(double lengthMmX, double widthMmY, double heightMmZ)
    {
        if (lengthMmX <= 0 || widthMmY <= 0 || heightMmZ <= 0) return null;

        var ejes = new[] { ("X", lengthMmX), ("Y", widthMmY), ("Z", heightMmZ) };
        var ordenados = ejes.OrderBy(e => e.Item2).ToArray();
        var (fino, espesor) = ordenados[0];
        var (corto, extCorta) = ordenados[1];
        var (largo, _) = ordenados[2];

        // Placa = el eje fino es MUCHO menor que el menor de los otros dos. Sin eso no hay
        // «canto» que enseñar y la pieza no es asunto de esta regla.
        var esbeltez = extCorta / espesor;
        if (esbeltez < PlateSlendernessMin) return null;

        return new FlatPlateShape(fino, corto, largo, esbeltez);
    }
}
