namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Configuración funcional reconocida en el ensamblaje (evolucion.md §7).</summary>
public enum AssemblyPatternKind { BoltedJoint, Transmission, RepeatedGroup, StructuralContact }

/// <summary>Patrón reconocido: tipo, componentes implicados (referencias) y descripción legible.</summary>
public sealed record AssemblyPattern(
    AssemblyPatternKind Kind, IReadOnlyList<int> References, string Description);

/// <summary>
/// ASSEMBLY GRAMMAR v1 (evolucion.md §7): reconoce CONFIGURACIONES funcionales sobre el
/// <see cref="ProductGraph"/> — el paso descriptivo entre el grafo y el futuro mining
/// (plan_ev__automatic F2/F3, gated a volumen). Puro y determinista: solo TRADUCE aristas con
/// señal real a patrones con nombre; no inventa configuraciones sin arista:
/// <list type="bullet">
/// <item><b>Unión atornillada</b>: arista <see cref="ProductRelationKind.Geometric"/> (par de
/// taladros coaxiales de fijación — FeatureGraphBridge).</item>
/// <item><b>Transmisión</b>: arista <see cref="ProductRelationKind.Transmission"/> (eje en
/// alojamiento de ajuste).</item>
/// <item><b>Grupo repetido</b>: componente conectado por aristas de repetición (N× la misma
/// firma física) — la configuración "patrón de componentes".</item>
/// <item><b>Contacto estructural</b>: arista de contacto entre dos nodos con función
/// <see cref="ComponentFunction.Estructura"/> (apoyo perfil–perfil).</item>
/// </list>
/// La gramática GENERATIVA (qué configuraciones son FRECUENTES y qué documentación piden) sigue
/// gated: exige mining sobre VOLUMEN de proyectos (PENDIENTES §F.3d). Esto es su sustrato.
/// </summary>
public static class AssemblyGrammarEngine
{
    public static IReadOnlyList<AssemblyPattern> Recognize(ProductGraph graph)
    {
        var patterns = new List<AssemblyPattern>();
        string Name(int reference) =>
            graph.Nodes.FirstOrDefault(n => n.Reference == reference)?.Name ?? $"#{reference}";

        foreach (var e in graph.Edges)
        {
            switch (e.Kind)
            {
                case ProductRelationKind.Geometric:
                    patterns.Add(new AssemblyPattern(AssemblyPatternKind.BoltedJoint,
                        new[] { e.FromReference, e.ToReference },
                        $"unión atornillada {Name(e.FromReference)}–{Name(e.ToReference)} (taladros de fijación coaxiales)."));
                    break;
                case ProductRelationKind.Transmission:
                    patterns.Add(new AssemblyPattern(AssemblyPatternKind.Transmission,
                        new[] { e.FromReference, e.ToReference },
                        $"transmisión {Name(e.FromReference)}–{Name(e.ToReference)} (eje en alojamiento de ajuste)."));
                    break;
            }
        }

        // Grupos repetidos: componentes conectados por aristas RepeatedComponent (union-find plano:
        // las aristas de repetición vienen en cadena por grupo, ver ProductGraphEngine).
        var repeated = graph.Edges
            .Where(e => e.Kind == ProductRelationKind.RepeatedComponent)
            .ToList();
        if (repeated.Count > 0)
        {
            var groups = new List<List<int>>();
            foreach (var e in repeated)
            {
                var group = groups.FirstOrDefault(g => g.Contains(e.FromReference) || g.Contains(e.ToReference));
                if (group == null) { group = new List<int>(); groups.Add(group); }
                if (!group.Contains(e.FromReference)) group.Add(e.FromReference);
                if (!group.Contains(e.ToReference)) group.Add(e.ToReference);
            }
            foreach (var g in groups)
                patterns.Add(new AssemblyPattern(AssemblyPatternKind.RepeatedGroup, g,
                    $"grupo repetido de {g.Count} componente(s) con la misma firma ({Name(g[0])}…)."));
        }

        foreach (var e in graph.Edges.Where(e => e.Kind == ProductRelationKind.Contact))
        {
            var from = graph.Nodes.FirstOrDefault(n => n.Reference == e.FromReference);
            var to = graph.Nodes.FirstOrDefault(n => n.Reference == e.ToReference);
            if (from?.Function == ComponentFunction.Estructura && to?.Function == ComponentFunction.Estructura)
                patterns.Add(new AssemblyPattern(AssemblyPatternKind.StructuralContact,
                    new[] { e.FromReference, e.ToReference },
                    $"contacto estructural {from.Name}–{to.Name} (apoyo perfil–perfil)."));
        }

        return patterns;
    }
}
