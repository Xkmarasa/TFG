using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Función que cumple un componente dentro del conjunto (plan_evolucion4.md F2, "Motor
/// semántico de conjuntos"). El vocabulario sale de los EJEMPLOS del propio plan.</summary>
public enum ComponentFunction
{
    Unknown,
    Acceso,          // escaleras, peldaños, plataformas de acceso
    Seguridad,       // barandillas, protecciones, resguardos
    Elevacion,       // polipastos, cabrestantes, sistemas de izado
    InterfazMontaje, // placas, bridas, soportes de unión
    Comercial,       // tornillería y normalizados
    Estructura,      // perfiles/vigas del bastidor
}

/// <summary>Resultado: la función deducida + por qué (nombre/keyword o tipo).</summary>
public sealed record ComponentFunctionInfo(ComponentFunction Function, string Reason);

/// <summary>
/// Deduce la FUNCIÓN de un componente (plan_evolucion4.md F2). Señal real disponible SIN
/// reconocimiento de features: el NOMBRE del componente (por palabras clave del vocabulario que
/// el propio plan enumera) y su <see cref="ComponentType"/>. Puro y determinista.
///
/// ⚠️ Es un heurístico por NOMBRE (v1): un componente cuyo nombre no contenga ninguna palabra del
/// vocabulario queda <see cref="ComponentFunction.Unknown"/> — no se inventa. El vocabulario
/// (<see cref="Keywords"/>) es EDITABLE: ampliarlo con los términos reales del delineante/proyecto
/// es una tarea de datos (una lista), no de código. La "función por geometría" (analizar qué hace
/// la pieza por su forma) sigue GATED: exige reconocimiento de features que este sistema no tiene.
/// </summary>
public static class ComponentFunctionEngine
{
    /// <summary>Palabra clave (en minúsculas, sin acentos habituales) → función. Orden de
    /// prioridad: la primera coincidencia manda (los más específicos primero).</summary>
    public static readonly IReadOnlyList<(string Keyword, ComponentFunction Function)> Keywords = new[]
    {
        ("escalera", ComponentFunction.Acceso),
        ("peldano", ComponentFunction.Acceso),
        ("plataforma", ComponentFunction.Acceso),
        ("barandilla", ComponentFunction.Seguridad),
        ("proteccion", ComponentFunction.Seguridad),
        ("resguardo", ComponentFunction.Seguridad),
        ("polipasto", ComponentFunction.Elevacion),
        ("cabrestante", ComponentFunction.Elevacion),
        ("izado", ComponentFunction.Elevacion),
        ("placa", ComponentFunction.InterfazMontaje),
        ("brida", ComponentFunction.InterfazMontaje),
        ("soporte", ComponentFunction.InterfazMontaje),
    };

    public static ComponentFunctionInfo Describe(InventorComponentInfo component)
    {
        // 1) Tipo comercial/normalizado → función Comercial (señal fuerte, no depende del nombre).
        if (component.Type is ComponentType.Commercial or ComponentType.StandardPart)
            return new(ComponentFunction.Comercial, $"tipo {component.Type}: elemento comercial/normalizado.");

        // 2) Palabra clave en el nombre (DisplayName o FileName), sin distinción de mayúsculas.
        var name = (string.IsNullOrWhiteSpace(component.DisplayName) ? component.FileName : component.DisplayName)
            .ToLowerInvariant();
        foreach (var (keyword, function) in Keywords)
            if (name.Contains(keyword, StringComparison.Ordinal))
                return new(function, $"nombre contiene '{keyword}'.");

        // 3) Perfil/viga → estructura (por tipo, señal sin nombre).
        if (component.Type is ComponentType.Profile or ComponentType.Weldment)
            return new(ComponentFunction.Estructura, $"tipo {component.Type}: elemento estructural.");

        // 4) Sin señal → Unknown. NO se inventa una función.
        return new(ComponentFunction.Unknown, "sin palabra clave de función conocida en el nombre.");
    }

    /// <summary>
    /// F2c (85ª, PENDIENTES §F.2c): función por GEOMETRÍA cuando el NOMBRE calla. El nombre/tipo
    /// siguen mandando (señal humana explícita); solo si quedan en Unknown y hay señal 3D se usa
    /// el único mapeo honesto disponible: caras de MONTAJE reconocidas → la pieza ES una interfaz
    /// de montaje (es la definición geométrica de la función). Sin caras de montaje NO se inventa:
    /// agujeros/patrones sueltos no distinguen función. Aditivo: null = comportamiento previo.
    /// </summary>
    public static ComponentFunctionInfo Describe(InventorComponentInfo component, FeatureSignal? features)
    {
        var byName = Describe(component);
        if (byName.Function != ComponentFunction.Unknown || features == null)
            return byName;

        if (features.MountingFaceCount > 0)
            return new(ComponentFunction.InterfazMontaje,
                $"geometría: {features.MountingFaceCount} cara(s) de montaje reconocidas (el nombre no dice nada).");

        return byName;
    }
}
