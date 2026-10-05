namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Calibración RESUELTA para una familia: el conjunto de parámetros que debe usar el
/// generador (el aprendido sobre los vigentes, o los vigentes tal cual) y la razón legible para
/// el log de la corrida.</summary>
public sealed record ResolvedCalibration(ParameterSet Parameters, bool IsCalibrated, string Reason);

/// <summary>
/// Decide, plano a plano, con QUÉ parámetros genera el generador cuando la corrida aplica la
/// calibración aprendida (plan de calibración, Fase 7 — "al comenzar un plano se pide la
/// calibración de su familia"): una familia calibrada usa su mejor conjunto conocido
/// (<c>calibracion-perfiles.csv</c>) FUSIONADO sobre los vigentes (un perfil parcial nunca deja
/// parámetros heredados de la familia anterior), y una familia sin calibrar vuelve SIEMPRE a los
/// vigentes capturados al arrancar. Puro dominio: aplicar los valores al generador es del
/// llamador (<c>CalibrationParameterBinder</c>), igual que en el ciclo de auto-calibración.
/// </summary>
public sealed class FamilyParameterResolver
{
    private readonly ProfileLearner _learner;

    public FamilyParameterResolver(ProfileLearner learner, ParameterSet baseline)
    {
        _learner = learner;
        Baseline = baseline;
    }

    /// <summary>Los parámetros VIGENTES del generador al arrancar la corrida: el punto al que se
    /// vuelve para las familias sin calibrar y al terminar (el generador nunca se queda con los
    /// valores de la última familia por accidente).</summary>
    public ParameterSet Baseline { get; }

    public ResolvedCalibration Resolve(PartFamily family)
    {
        var profile = _learner.GetOrNull(family);
        if (profile == null)
        {
            return new ResolvedCalibration(
                Baseline, IsCalibrated: false,
                $"familia {family} sin calibración — parámetros vigentes");
        }

        var merged = Baseline;
        foreach (var (name, value) in profile.Parameters.Values)
            merged = merged.With(name, value);

        return new ResolvedCalibration(
            merged, IsCalibrated: true,
            FormattableString.Invariant(
                $"familia {family} calibrada (coste {profile.BestCost:0.###}, {profile.Evaluations} evaluaciones, {profile.UpdatedAt})"));
    }
}
