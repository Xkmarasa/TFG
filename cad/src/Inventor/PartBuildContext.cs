using Inventor;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Estado MUTABLE de UNA generación de plano de pieza (extraído de PartDrawingBuilder en la 32ª
/// tanda, revisión del usuario #5: "que todo ese estado viviera en un BuildContext"). Antes eran
/// campos sueltos del builder (`_partInfoTable`, `_detailViews`) que la escalada de hoja
/// reconstruía en cada vuelta; ahora forman una unidad con ciclo de vida explícito: se crea uno
/// nuevo al principio de <c>Build</c> y el builder deja de tener estado propio entre piezas.
///
/// Solo contiene lo que de verdad PERSISTE entre las varias vueltas de la escalada de hoja: la
/// tabla de información (se borra/recrea por vuelta) y las vistas de detalle (ídem). El informe de
/// calidad y las listas de vistas/cotas son locales del flujo y se pasan por parámetro — no son
/// estado compartido y no viven aquí.
/// </summary>
internal sealed class PartBuildContext
{
    /// <summary>Tabla de información de la pieza (banda inferior). La escalada de hoja la borra y
    /// la recrea en cada vuelta, por eso persiste aquí entre vueltas de un mismo Build.</summary>
    public CustomTable? PartInfoTable { get; set; }

    /// <summary>Vistas de detalle creadas en la vuelta actual; se borran y recrean por vuelta de
    /// la escalada (igual que la tabla) y son obstáculo del optimizador/QA.</summary>
    public List<DrawingView> DetailViews { get; } = new();
}
