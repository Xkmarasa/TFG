using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Capa de utilidades COM de la Fase A (refactor 33ª tanda): el "cómo" atómico de una
/// <see cref="GeneralDimension"/>. De momento solo la MEDIDA blindada de la caja de su texto
/// (absorbe la antigua <c>SheetBoxes.TryFromDimensionText</c>), que puede lanzar si el objeto COM
/// de la cota está corrupto (E_FAIL determinista visto en P002/P004 al leer su texto). La lectura
/// del valor efectivo (<c>DrawingLayoutHelpers.EffectiveModelValue</c>) y la creación de cotas
/// (lineales/radiales/angulares) se consolidarán aquí en la Fase C, junto al ejecutor de cotas.
/// </summary>
internal static class InventorDimensions
{
    /// <summary>Caja del texto de una cota; null si no se puede leer (cota COM corrupta).</summary>
    public static LayoutBox? TryTextBox(GeneralDimension dim)
    {
        try { return InventorSheet.Box(dim.Text.RangeBox); }
        catch { return null; }
    }

    /// <summary>
    /// Anclajes en hoja de una cota — los <c>PointOnSheet</c> de sus <see cref="GeometryIntent"/>,
    /// cada lectura blindada (una cota corrupta lanza E_FAIL y se salta sin arrastrar al resto).
    ///
    /// ⭐ **Por qué esto y no la caja del TEXTO** (94ª, corrección de E9): el ancla está SOBRE la
    /// geometría dibujada, así que cae dentro del rectángulo de su vista SIEMPRE; el texto, no — el
    /// optimizador lo saca fuera de la vista de forma **legítima** cuando dentro no cabe. Atribuir
    /// «¿de qué vista es esta cota?» por contención del texto contaba como «cota sin vista» a cotas
    /// perfectamente expresadas, y eso disparó los 22 crecimientos que hundieron la A/B de E9
    /// (score 96,45 → 95,85). El ancla es el criterio del oficio y además es MÁS BARATO: 1-2
    /// lecturas COM por cota en vez de una caja de texto por cota Y por vista.
    ///
    /// Nota COM: solo Linear/Angular tienen dos intents; Radius/Diameter tienen uno
    /// (<c>Intent</c>). Lo que no encaje en esos cuatro tipos devuelve lista vacía — sin anclaje
    /// legible no se puede atribuir, y eso se declara, no se adivina.
    /// </summary>
    public static IReadOnlyList<Point2D> AnchorPoints(GeneralDimension dim)
    {
        var anchors = new List<Point2D>(2);
        void Add(GeometryIntent? intent)
        {
            if (intent == null) return;
            try { anchors.Add(new Point2D(intent.PointOnSheet.X, intent.PointOnSheet.Y)); }
            catch { }
        }

        switch (dim)
        {
            case LinearGeneralDimension linear:
                try { Add(linear.IntentOne); } catch { }
                try { Add(linear.IntentTwo); } catch { }
                break;
            case AngularGeneralDimension angular:
                try { Add(angular.IntentOne); } catch { }
                try { Add(angular.IntentTwo); } catch { }
                break;
            case RadiusGeneralDimension radius:
                try { Add(radius.Intent); } catch { }
                break;
            case DiameterGeneralDimension diameter:
                try { Add(diameter.Intent); } catch { }
                break;
        }
        return anchors;
    }
}
