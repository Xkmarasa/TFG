namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// Gravedad de una <see cref="QualityIssue"/>. <c>Error</c> = plano potencialmente incorrecto
/// (texto fuera de hoja, geometría sin acotar, discrepancia grave). <c>Warning</c> = plano válido
/// pero mejorable (redundancias, duplicados, pequeños solapes). <c>Info</c> = información
/// estadística, no un problema.
/// </summary>
public enum QualitySeverity { Info, Warning, Error }

/// <summary>Una incidencia detectada por <c>DrawingQualityAnalyzer</c> — nunca una acción.
/// <paramref name="Weight"/> (QA proporcional, 40ª tanda) gradúa CUÁNTO del defecto hay, en
/// [0,1]: la penalización de la categoría se multiplica por él al puntuar. 1 (el valor por
/// defecto, y el de todas las incidencias binarias "está/no está") = penalización completa —
/// comportamiento histórico intacto; hoy solo la cobertura de unión emite pesos fraccionales
/// (fracción de tramos faltantes por eje), para que una cobertura PARCIAL puntúe mejor que una
/// nula en vez de igual (lección de la 39ª: el todo-o-nada castigaba el progreso).</summary>
public sealed record QualityIssue(QualitySeverity Severity, string Category, string Message, double Weight = 1.0);

/// <summary>
/// Qué comprobaciones aplican según el tipo de plano — configuración, no condiciones dispersas.
/// <c>Coverage</c> (agujeros/radios visibles sin cota) y <c>CrossViewValueDuplicates</c> (misma
/// medida repetida en varias vistas) solo tienen sentido en planos de PIEZA: un plano de
/// estructura muestra piezas enteras acotadas por posición (sus features se acotan en el plano
/// de cada pieza) y dos tramos de posición distintos pueden medir legítimamente lo mismo en
/// vistas distintas. <c>Redundancy</c> (cadena + total) también se desactiva en estructuras: su
/// generador añade A PROPÓSITO la envolvente total tras la cadena de tramos
/// (StructureDrawingBuilder.BuildChainTargets) — penalizar en QA lo que el generador produce por
/// diseño era una contradicción, no una detección.
/// </summary>
public readonly record struct QualityChecks(bool Coverage, bool Redundancy, bool CrossViewValueDuplicates)
{
    public static QualityChecks ForPart      => new(true, true, true);
    public static QualityChecks ForStructure => new(false, false, false);
}

/// <summary>
/// Resultado de analizar UN plano ya generado y guardado. Puramente informativo: ningún consumidor
/// de este tipo modifica el plano — ver <c>DrawingQualityAnalyzer</c> (Inventor) para el porqué.
/// </summary>
public sealed class QualityReport
{
    public required string DrawingName { get; init; }
    public List<QualityIssue> Issues { get; } = new();
    public Dictionary<string, string> Statistics { get; } = new();
    public int OverallScore { get; set; } = 100;

    public int ErrorCount   => Issues.Count(i => i.Severity == QualitySeverity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == QualitySeverity.Warning);

    public void AddError(string category, string message, double weight = 1.0) =>
        Issues.Add(new QualityIssue(QualitySeverity.Error, category, message, weight));

    public void AddWarning(string category, string message) =>
        Issues.Add(new QualityIssue(QualitySeverity.Warning, category, message));

    public void AddInfo(string category, string message) =>
        Issues.Add(new QualityIssue(QualitySeverity.Info, category, message));

    /// <summary>Informe en el formato de ejemplo del diseño: plano, score, errores, warnings,
    /// estadísticas — pensado para persistir junto al .idw o mostrarse en el log.</summary>
    public string ToText()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Plano: {DrawingName}");
        sb.AppendLine($"Score: {OverallScore}");
        sb.AppendLine();
        sb.AppendLine($"Errores: {ErrorCount}");
        foreach (var issue in Issues.Where(i => i.Severity == QualitySeverity.Error))
            sb.AppendLine($"- [{issue.Category}] {issue.Message}");
        sb.AppendLine();
        sb.AppendLine($"Warnings: {WarningCount}");
        foreach (var issue in Issues.Where(i => i.Severity == QualitySeverity.Warning))
            sb.AppendLine($"- [{issue.Category}] {issue.Message}");
        sb.AppendLine();
        sb.AppendLine("Estadísticas:");
        foreach (var (key, value) in Statistics)
            sb.AppendLine($"- {key}: {value}");

        return sb.ToString();
    }
}
