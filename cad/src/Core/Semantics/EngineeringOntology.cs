namespace InventorDrawingAutomation.Core.Semantics;

/// <summary>Categoría del dominio de ingeniería (vocabulario.md, "Nueva Ontología"): qué REPRESENTA
/// un componente dentro del producto, más allá de su geometría.</summary>
public enum OntologyCategory
{
    Unknown,
    Estructural,     // cartela, riostra, larguero, viga, perfil, marco…
    Funcional,       // motor, eje, rodamiento, reductor, polea…
    Montaje,         // placa anclaje, brida, soporte, base, orejeta…
    Seguridad,       // tope, protector, resguardo, limitador…
    Instrumentacion, // célula de carga, sensor, encoder, final de carrera…
    Movimiento,      // bisagra, guía, corredera, patín, rodillo…
    Proteccion,      // carenado, tapa, cubierta…
    Comercial,       // normalizados / comerciales
    Auxiliar,        // resto
}

/// <summary>Prioridad de un aspecto documental para una categoría.</summary>
public enum OntologyPriority { Baja, Media, Alta }

/// <summary>Perfil documental de una categoría de la ontología (vocabulario.md, "Información
/// derivada" por categoría): prioridades y necesidades típicas. NO decide el plano — describe la
/// intención documental que esa categoría suele implicar. Inmutable/puro.</summary>
public sealed record OntologyProfile(
    OntologyCategory Category,
    OntologyPriority DocumentationPriority,
    OntologyPriority ManufacturingPriority,
    OntologyPriority MountingPriority,
    bool CriticalInterface,
    IReadOnlyList<string> TypicalNeeds);

/// <summary>
/// ONTOLOGÍA DEL DOMINIO (vocabulario.md, módulo <c>Core/Semantics</c>): asocia cada
/// <see cref="OntologyCategory"/> a su <see cref="OntologyProfile"/> (prioridades documental/
/// fabricación/montaje, interfaz crítica y necesidades típicas), con los valores que enumera el
/// propio plan por categoría. Puro y determinista; es DATO de dominio, no decide nada.
/// </summary>
public static class EngineeringOntology
{
    private static readonly IReadOnlyDictionary<OntologyCategory, OntologyProfile> Profiles =
        new Dictionary<OntologyCategory, OntologyProfile>
        {
            [OntologyCategory.Estructural] = new(OntologyCategory.Estructural,
                OntologyPriority.Alta, OntologyPriority.Media, OntologyPriority.Alta, false,
                new[] { "cotas entre perfiles", "soldaduras", "detalles" }),

            [OntologyCategory.Funcional] = new(OntologyCategory.Funcional,
                OntologyPriority.Alta, OntologyPriority.Alta, OntologyPriority.Alta, true,
                new[] { "cotas funcionales", "secciones" }),

            [OntologyCategory.Montaje] = new(OntologyCategory.Montaje,
                OntologyPriority.Alta, OntologyPriority.Media, OntologyPriority.Alta, true,
                new[] { "posicionamiento", "agujeros", "centros", "distancias" }),

            [OntologyCategory.Seguridad] = new(OntologyCategory.Seguridad,
                OntologyPriority.Media, OntologyPriority.Baja, OntologyPriority.Media, false,
                new[] { "vistas generales", "notas", "advertencias" }),

            [OntologyCategory.Instrumentacion] = new(OntologyCategory.Instrumentacion,
                OntologyPriority.Alta, OntologyPriority.Baja, OntologyPriority.Alta, true,
                new[] { "posiciones críticas", "interfaces" }),

            [OntologyCategory.Movimiento] = new(OntologyCategory.Movimiento,
                OntologyPriority.Alta, OntologyPriority.Media, OntologyPriority.Alta, true,
                new[] { "restricciones", "holguras", "cotas funcionales" }),

            [OntologyCategory.Proteccion] = new(OntologyCategory.Proteccion,
                OntologyPriority.Media, OntologyPriority.Baja, OntologyPriority.Baja, false,
                new[] { "vistas generales", "notas" }),

            [OntologyCategory.Comercial] = new(OntologyCategory.Comercial,
                OntologyPriority.Baja, OntologyPriority.Baja, OntologyPriority.Baja, false,
                new[] { "referencia comercial" }),
        };

    private static readonly OntologyProfile Default = new(OntologyCategory.Auxiliar,
        OntologyPriority.Media, OntologyPriority.Media, OntologyPriority.Media, false,
        Array.Empty<string>());

    /// <summary>Perfil de una categoría; <see cref="OntologyCategory.Unknown"/>/<see cref="OntologyCategory.Auxiliar"/>
    /// y las sin entrada caen a un perfil por defecto neutro.</summary>
    public static OntologyProfile Profile(OntologyCategory category) =>
        Profiles.TryGetValue(category, out var profile) ? profile : Default with { Category = category };
}
