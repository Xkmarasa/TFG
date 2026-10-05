namespace InventorDrawingAutomation.Core.Rules;

public enum DimensionClassification
{
    Manufacturing,
    Inspection,
    Assembly,
    Reference,
    Auxiliary,
}

public enum PlaneProfile
{
    Manufacturing,
    Inspection,
    Assembly,
    Commercial,
}

/// <summary>Metadatos de una cota clasificada. <paramref name="Tags"/> lleva las etiquetas
/// semánticas del motor (plan v3 punto 4: «tolerancia», «rosca»…) — informativas: ningún
/// filtro actual las consume, pero los perfiles futuros (p.ej. Inspection mostrando las
/// Manufacturing toleradas) las tendrán disponibles sin re-clasificar.</summary>
public sealed record DimensionMetadata(
    string Name, DimensionClassification Classification, IReadOnlyList<string>? Tags = null);

public static class DimensionProfileFilter
{
    public static IEnumerable<DimensionMetadata> ApplyProfile(
        IEnumerable<DimensionMetadata> dimensions,
        PlaneProfile profile)
    {
        var allowed = profile switch
        {
            PlaneProfile.Manufacturing => new[] { DimensionClassification.Manufacturing },
            PlaneProfile.Inspection => new[] { DimensionClassification.Manufacturing, DimensionClassification.Inspection },
            PlaneProfile.Assembly => new[] { DimensionClassification.Assembly },
            PlaneProfile.Commercial => Array.Empty<DimensionClassification>(),
            _ => Array.Empty<DimensionClassification>(),
        };

        return dimensions.Where(d => allowed.Contains(d.Classification));
    }
}
