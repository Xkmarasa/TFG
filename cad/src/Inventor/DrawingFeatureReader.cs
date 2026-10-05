using Inventor;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Extrae el vector de características de un plano .idw EXISTENTE (plan de calibración, Fase 2):
/// el plano del delineante se analiza EXACTAMENTE igual que uno generado — misma fotografía
/// (<see cref="SnapshotReader"/>), mismo extractor (Core) — así los dos vectores son comparables
/// métrica a métrica. Abre el documento sin activarlo, fotografía su PRIMERA hoja y lo cierra
/// sin guardar; las excepciones COM se transforman en <see cref="InvalidOperationException"/>
/// con la ruta (regla del proyecto: COM no se filtra al dominio).
/// </summary>
public sealed class DrawingFeatureReader
{
    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public DrawingFeatureReader(Application inventorApp, Action<string> log)
    {
        _inventorApp = inventorApp;
        _log = log;
    }

    public FeatureVector ReadFeatures(string idwPath)
    {
        if (!System.IO.File.Exists(idwPath))
            throw new FileNotFoundException($"No existe el plano '{idwPath}'.", idwPath);

        DrawingDocument? document = null;
        try
        {
            document = (DrawingDocument)_inventorApp.Documents.Open(idwPath, OpenVisible: false);

            Sheet sheet = document.Sheets[1]; // vida útil mínima: se usa y se suelta aquí mismo
            var snapshot = SnapshotReader.Read(sheet, includeCurves: true);
            var vector = FeatureExtractor.Extract(snapshot);

            // PROPÓSITO del plano (aprendizaje a dos niveles): el .idw referencia su MODELO —
            // .iam = montaje, .ipt = comercial. Se lee del descriptor (FullDocumentName, sin
            // abrir el modelo: funciona aunque el enlace no resuelva). Blindado: sin señal el
            // vector queda sin la métrica (desconocido) y el emparejamiento no filtra.
            if (ProbePurposeIsAssembly(sheet) is bool montaje)
                vector = vector.With(new[]
                {
                    new KeyValuePair<string, double>(ReferenceLibrary.PurposeMetric, montaje ? 1.0 : 0.0),
                });

            _log($"[Features] {System.IO.Path.GetFileName(idwPath)}: {snapshot.Views.Count} vista(s), " +
                 $"{snapshot.Dimensions.Count} cota(s) → {vector.Count} métricas.");
            return vector;
        }
        catch (Exception ex) when (ex is not FileNotFoundException)
        {
            throw new InvalidOperationException($"No se pudo analizar el plano '{idwPath}': {ex.Message}", ex);
        }
        finally
        {
            if (document != null)
                try { document.Close(SkipSave: true); }
                catch (Exception ex) { _log($"[Features] Aviso al cerrar '{idwPath}': {ex.Message}"); }
        }
    }

    /// <summary>
    /// Extrae el CONJUNTO DE DECISIONES de un plano .idw existente
    /// (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md Fase 1): misma fotografía que
    /// <see cref="ReadFeatures"/> — el plano del delineante se analiza con el mismo extractor
    /// (Core) que uno generado, así el dataset (Fase 2) es homogéneo. Abre sin activar, fotografía
    /// la primera hoja y cierra sin guardar.
    /// </summary>
    public DraftingDecisionSet ReadDecisions(string idwPath)
    {
        if (!System.IO.File.Exists(idwPath))
            throw new FileNotFoundException($"No existe el plano '{idwPath}'.", idwPath);

        DrawingDocument? document = null;
        try
        {
            document = (DrawingDocument)_inventorApp.Documents.Open(idwPath, OpenVisible: false);
            Sheet sheet = document.Sheets[1];
            var snapshot = SnapshotReader.Read(sheet, includeCurves: true);
            var set = DraftingDecisionExtractor.Extract(snapshot);
            _log($"[Decisiones] {System.IO.Path.GetFileName(idwPath)}: {set.Summary()}.");
            return set;
        }
        catch (Exception ex) when (ex is not FileNotFoundException)
        {
            throw new InvalidOperationException($"No se pudo analizar el plano '{idwPath}': {ex.Message}", ex);
        }
        finally
        {
            if (document != null)
                try { document.Close(SkipSave: true); }
                catch (Exception ex) { _log($"[Decisiones] Aviso al cerrar '{idwPath}': {ex.Message}"); }
        }
    }

    /// <summary>¿El plano documenta un ensamblaje? true = la primera vista con modelo referencia
    /// un .iam (montaje); false = .ipt (comercial); null = sin señal (sin vistas con modelo o
    /// COM roto) — nunca lanza.</summary>
    private bool? ProbePurposeIsAssembly(Sheet sheet)
    {
        try
        {
            foreach (DrawingView view in sheet.DrawingViews)
            {
                string? modelPath;
                try { modelPath = view.ReferencedDocumentDescriptor?.FullDocumentName; }
                catch { continue; }
                if (modelPath is not { Length: > 0 }) continue;
                if (modelPath.EndsWith(".iam", StringComparison.OrdinalIgnoreCase)) return true;
                if (modelPath.EndsWith(".ipt", StringComparison.OrdinalIgnoreCase)) return false;
            }
        }
        catch (Exception ex)
        {
            _log($"[Features] No se pudo determinar el propósito del plano: {ex.Message} — queda sin declarar.");
        }
        return null;
    }
}
