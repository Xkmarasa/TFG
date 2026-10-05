using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Snapshot;

/// <summary>
/// Lo que el OPTIMIZADOR de layout necesita de UNA cota, leído de COM una sola vez y expresado en
/// tipos de dominio (punto nº2 del plan de evolución — "snapshot como fuente del layout"): su caja
/// de texto SIN inflar (<see cref="RawTextBox"/> — el margen de seguridad lo aplica el consumidor,
/// que difiere entre angulares y el resto), su geometría dibujada parametrizada
/// (<see cref="Shape"/>, la MISMA <see cref="DimensionShape"/> que analiza el QA — así lo que el
/// optimizador penaliza es lo que el QA mide), si es <see cref="IsAngular"/> o <see cref="IsLinear"/>
/// (las dos únicas distinciones que cambian cómo se genera su candidata) y el valor de modelo de
/// las lineales (<see cref="LinearValueCm"/>; 0 en las demás, señal de "dimensión general" para la
/// prioridad funcional).
///
/// Con esto <c>ComputeDimensionArrangement</c> deja de leer COM ad-hoc y consume el modelo del
/// snapshot (<c>SnapshotReader.TryReadLayoutInput</c>). La cota COM sigue viajando aparte, en
/// paralelo, para el write-back de posiciones (<c>ApplyDimensionArrangement</c>): el snapshot es
/// puro y no puede escribir en Inventor.
/// </summary>
public readonly record struct DimensionLayoutInput(
    bool IsAngular,
    bool IsLinear,
    LayoutBox RawTextBox,
    DimensionShape? Shape,
    double LinearValueCm);
