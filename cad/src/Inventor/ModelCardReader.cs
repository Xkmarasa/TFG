using Inventor;
using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// P3b (93ª-sexies) — LECTOR de la ficha del modelo. Abre cada `.ipt`/`.iam` del repositorio
/// (invisible, como `DrawingFeatureReader`) y lee EXACTAMENTE las tres señales que
/// <see cref="CalibrationFamilyResolver"/> declaraba como faltantes: caja envolvente, chapa y
/// soldadura. Ni una llamada COM más — es una lectura barata del mismo tipo que D7/D7b.
///
/// Blindaje por modelo (la disciplina de INVENTOR_BUGS): un fichero corrupto o con referencias
/// rotas devuelve una ficha con nulls y la pasada CONTINÚA; jamás tumba el barrido entero.
/// </summary>
public sealed class ModelCardReader
{
    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public ModelCardReader(Application inventorApp, Action<string> log)
    {
        _inventorApp = inventorApp;
        _log = log;
    }

    /// <summary>SubType de un ensamblaje SOLDADO (GUID declarado por Inventor).</summary>
    private const string WeldmentSubType = "{28EC8354-9024-440F-A8A2-0E0E55D635B0}";

    /// <summary>Ficha de UN modelo. Nunca lanza: los fallos viajan como campos null.</summary>
    public ModelCard Read(string modelPath)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(modelPath);
        var ext  = System.IO.Path.GetExtension(modelPath).ToLowerInvariant();

        Document? document = null;
        try
        {
            document = _inventorApp.Documents.Open(modelPath, OpenVisible: false);

            return ext == ".iam"
                ? ReadAssembly(name, document)
                : ReadPart(name, document);
        }
        catch (Exception ex)
        {
            _log($"[FichaModelo] '{name}{ext}' no se pudo leer: {ex.Message}");
            return new ModelCard(name, ext);
        }
        finally
        {
            try { document?.Close(true); } catch { }
        }
    }

    // ── Ensamblaje: solo hace falta la SOLDADURA (Estructura vs Conjunto) + su caja ──
    private static ModelCard ReadAssembly(string name, Document document)
    {
        bool? weldment = null;
        double? l = null, w = null, h = null;

        if (document is AssemblyDocument asm)
        {
            // SOLDADURA por DOS vías, porque la primera sola dio 0/1732 en el corpus entero
            // (93ª-sexies) — imposible con una familia «Estructuras» dentro:
            //  1) SubType del documento: el GUID de ensamblaje soldado. Es el dato declarado por
            //     Inventor y no depende de cómo resuelva el QueryInterface el proxy COM.
            //  2) `is WeldmentComponentDefinition` (la vía histórica de AssemblyReader) como
            //     respaldo: si alguna de las dos dice soldado, lo es.
            var porSubType = false;
            try { porSubType = string.Equals(asm.SubType, WeldmentSubType, StringComparison.OrdinalIgnoreCase); } catch { }
            var porDefinicion = false;
            try { porDefinicion = asm.ComponentDefinition is WeldmentComponentDefinition; } catch { }
            weldment = porSubType || porDefinicion;

            try { (l, w, h) = BoxMm(asm.ComponentDefinition.RangeBox); } catch { }
        }

        return new ModelCard(name, ".iam", l, w, h, IsWeldment: weldment, IsSheetMetal: false);
    }

    // ── Pieza: CAJA (decide Placa/Eje/Brida/Soporte por proporciones) + chapa + agujeros ──
    private static ModelCard ReadPart(string name, Document document)
    {
        bool? sheetMetal = null;
        int? circular = null;
        int? interior = null;
        double? l = null, w = null, h = null;

        if (document is PartDocument part)
        {
            try { sheetMetal = part.ComponentDefinition is SheetMetalComponentDefinition; } catch { }
            try { (l, w, h) = BoxMm(part.ComponentDefinition.RangeBox); } catch { }

            // Rasgos circulares: los HoleFeatures del árbol (lo que el clasificador llama
            // CircularFeatures para distinguir una BRIDA de una placa cualquiera).
            try { circular = part.ComponentDefinition.Features.HoleFeatures.Count; } catch { }

            // DELTA-3: lo que SOLO una sección enseña. Dos fuentes, ambas del árbol de rasgos:
            //  · taladros CIEGOS (los pasantes se leen en la vista de frente, los ciegos no),
            //  · cajeras/vaciados (extrusión con operación de CORTE).
            try { interior = BlindHoles(part) + CutPockets(part); } catch { }
        }

        return new ModelCard(name, ".ipt", l, w, h, IsWeldment: null, IsSheetMetal: sheetMetal,
            CircularFeatures: circular, InteriorFeatures: interior);
    }

    /// <summary>Taladros CIEGOS: los que terminan a distancia, no los pasantes. Un pasante se
    /// lee de frente; uno ciego solo se ve en corte — de ahí que cuente para DELTA-3.</summary>
    private static int BlindHoles(PartDocument part)
    {
        var n = 0;
        try
        {
            foreach (HoleFeature hole in part.ComponentDefinition.Features.HoleFeatures)
            {
                try { if (hole.ExtentType != PartFeatureExtentEnum.kThroughAllExtent) n++; }
                catch { }
            }
        }
        catch { }
        return n;
    }

    /// <summary>Cajeras/vaciados: extrusiones y revoluciones con operación de CORTE — la otra
    /// mitad de «geometría interior» del criterio del delineante.</summary>
    private static int CutPockets(PartDocument part)
    {
        var n = 0;
        try
        {
            foreach (ExtrudeFeature ext in part.ComponentDefinition.Features.ExtrudeFeatures)
            {
                try { if (ext.Operation == PartFeatureOperationEnum.kCutOperation) n++; }
                catch { }
            }
        }
        catch { }
        try
        {
            foreach (RevolveFeature rev in part.ComponentDefinition.Features.RevolveFeatures)
            {
                try { if (rev.Operation == PartFeatureOperationEnum.kCutOperation) n++; }
                catch { }
            }
        }
        catch { }
        return n;
    }

    /// <summary>Caja envolvente en MILÍMETROS, ordenada como la espera el clasificador
    /// (unidades API = cm, igual que en AssemblyReader).</summary>
    private static (double? L, double? W, double? H) BoxMm(Box box)
    {
        var min = box.MinPoint;
        var max = box.MaxPoint;
        var l = Math.Round(Math.Abs(max.X - min.X) * 10, 2);
        var w = Math.Round(Math.Abs(max.Y - min.Y) * 10, 2);
        var h = Math.Round(Math.Abs(max.Z - min.Z) * 10, 2);
        return (l, w, h);
    }
}
