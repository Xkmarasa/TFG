namespace InventorDrawingAutomation.Core.Calibration;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE-P3 (92ª-nonies) — ¿QUÉ FAMILIA DE CALIBRACIÓN le toca a un PLANO?
//
//  El pendiente decía «mapear familia-plano → familia-calibración». Al medirlo,
//  el mapeo NO EXISTE, y esa es la respuesta: son dos ejes distintos.
//
//    · familia de PLANO     = el PROYECTO   (Estructuras · Tolvas · Depósitos…)
//    · familia de CALIBRACIÓN = la GEOMETRÍA (Placa · Eje · Chapa · Soporte…)
//
//  La carpeta «Estructuras» contiene 54 planos de PIEZA (.ipt) — chapas, placas,
//  ejes…: darles a todos el perfil `Estructura` por el nombre de la carpeta sería
//  el hack singular/plural que el plan prohíbe expresamente, y calibraría 54
//  piezas con los knobs de un ensamblaje.
//
//  Así que aquí se resuelve lo que TIENE señal y se declara lo que falta. Con eso,
//  `DeltaReady` deja de ser un «no» sin explicación: dice qué habría que leer.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Veredicto del resolutor: la familia si hay señal, la SEÑAL que la determinó y —
/// cuando no la hay— qué señal concreta falta comprar. Nunca adivina.</summary>
public sealed record CalibrationFamilyVerdict(
    PartFamily? Family, string Signal, string? MissingSignal = null)
{
    public bool Resolved => Family.HasValue;
}

/// <summary>
/// Resuelve la familia de CALIBRACIÓN de un plano desde lo observable sin abrir Inventor.
/// Reutiliza el vocabulario de <see cref="PartFamilyClassifier"/> (no inventa uno nuevo) y sus
/// mismas reglas de cabecera: ensamblaje soldado → Estructura, ensamblaje → Conjunto, chapa →
/// Chapa. Lo que aquí no se puede decidir es exactamente lo que aquel clasificador decide por
/// GEOMETRÍA — y la caja envolvente de la pieza no viaja en un `.idw`.
/// </summary>
public static class CalibrationFamilyResolver
{
    /// <summary>
    /// <paramref name="modelExtension"/> ".ipt"/".iam"/null (F25). <paramref name="isWeldment"/> y
    /// <paramref name="isSheetMetal"/> son null mientras nadie lea el modelo — con ellos, la
    /// resolución de los .iam y de las chapas es exacta.
    /// </summary>
    public static CalibrationFamilyVerdict FromDrawing(
        string? modelExtension, bool? isWeldment = null, bool? isSheetMetal = null)
    {
        var ext = modelExtension?.Trim().ToLowerInvariant();

        if (ext == ".iam")
        {
            if (isWeldment == true) return new(PartFamily.Estructura, "modelo:.iam+weldment");
            if (isWeldment == false) return new(PartFamily.Conjunto, "modelo:.iam+no-weldment");
            // Desde el plano, un conjunto soldado y uno atornillado se ven igual. Y la diferencia
            // importa: `Estructura` tiene perfil calibrado propio y `Conjunto` no.
            return new(null, "modelo:.iam",
                "iProperties de SOLDADURA del .iam (Estructura vs Conjunto no se distinguen en el plano)");
        }

        if (ext == ".ipt")
        {
            if (isSheetMetal == true) return new(PartFamily.Chapa, "modelo:.ipt+chapa");
            // Placa/Eje/Brida/Soporte salen de PROPORCIONES de la caja (a/b, b/c, a/c) — y la caja
            // no está en el .idw. Es una lectura barata del modelo, del mismo tipo que D7/D7b.
            return new(null, "modelo:.ipt",
                "caja envolvente del .ipt (Placa/Eje/Brida/Soporte se deciden por proporciones)");
        }

        return new(null, "sin-modelo", "modelo emparejado con el plano (F25: 25 de los 176 no lo tienen)");
    }

    /// <summary>
    /// P3b (93ª-sexies): con la FICHA DEL MODELO leída (<see cref="ModelCard"/>), la familia se
    /// resuelve de verdad — es exactamente la señal que <see cref="FromDrawing"/> declaraba como
    /// faltante. NO hay reglas nuevas: delega en <see cref="PartFamilyClassifier"/>, el mismo
    /// clasificador que usa el generador, para que un plano y su pieza nunca se clasifiquen con
    /// criterios distintos. Sin ficha (null) cae a <see cref="FromDrawing"/> — comportamiento previo.
    /// </summary>
    public static CalibrationFamilyVerdict FromModelCard(ModelCard? card, string? modelExtension = null)
    {
        if (card == null) return FromDrawing(modelExtension);

        // Ensamblaje: la soldadura decide… si el corpus la usa.
        // ⚠️ HALLAZGO 93ª-sexies (medido sobre los 180 .iam de `proyectos3d`): **CERO** llevan el
        // subtipo WELDMENT de Inventor, ni por `ComponentDefinition` ni por `SubType`, ni hay una
        // sola detección en todo el histórico de corridas. El delineante NO modela sus estructuras
        // como ensamblajes soldados de Inventor. Es decir: la señal que este resolutor declaraba
        // como «la que falta» NO EXISTE en este corpus, y Estructura vs Conjunto necesita otro
        // discriminante (candidatos: la carpeta del proyecto, o la presencia de piezas soldadas).
        // Se sigue declarando el hueco — pero ahora se sabe que no se compra leyendo el modelo.
        if (card.IsAssembly && card.IsWeldment == null)
            return new(null, "modelo:.iam", "iProperties de SOLDADURA del .iam (no legible en este modelo)");

        // Pieza: sin caja no hay proporciones, y sin proporciones el clasificador no decide.
        if (!card.IsAssembly && card.IsSheetMetal != true && !card.HasBox)
            return new(null, "modelo:.ipt", "caja envolvente del .ipt (no legible en este modelo)");

        var (family, reason) = PartFamilyClassifier.ClassifyWithReason(card.ToFacts());
        return family == PartFamily.Desconocida
            ? new(null, $"ficha:{reason}", "geometría suficiente para clasificar (la ficha existe pero no decide)")
            : new(family, $"ficha:{reason}");
    }

    /// <summary>¿Existe perfil CALIBRADO para esa familia? (los vigentes son Chapa/Eje/Estructura/
    /// Placa/Soporte: `Conjunto` y `Brida` no tienen fila, así que un plano de conjunto no tiene
    /// knobs con los que compararse aunque su familia se resuelva).</summary>
    public static bool HasProfile(PartFamily family, IReadOnlyCollection<string> profileFamilies) =>
        profileFamilies.Any(f => string.Equals(f.Trim(), family.ToString(), StringComparison.OrdinalIgnoreCase));
}
