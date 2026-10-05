using Inventor;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// MEDICIÓN de las reglas PRO sobre un corpus de planos HUMANOS (98ª, revisión del usuario):
/// antes de que ninguna señal `pro-*` pese en el score o en el optimizador hay que saber qué
/// reglas respeta realmente el delineante y cuáles «viola» con normalidad — la lección del
/// RowContract es que primero se observa y se mide la regla, y solo después se convierte en
/// restricción. Este auditor abre cada .idw y ejecuta EXACTAMENTE los mismos analizadores que
/// juzgan a los planos generados (<see cref="DrawingQualityAnalyzer.ExtractProfessionalFindings"/>,
/// anti-divergencia por construcción). El resultado es estadística para calibrar umbrales
/// (AuxLongCm, DispersionCm, tolerancias de fila) y confianzas — no toca conocimiento ni decide.
/// </summary>
public sealed class ProCorpusAuditor
{
    private readonly Application _app;
    private readonly Action<string> _log;

    public ProCorpusAuditor(Application app, Action<string> log)
    {
        _app = app;
        _log = log;
    }

    /// <summary>Resultado de una hoja: identidad, tamaño de la muestra (cotas/vistas medidas) y
    /// los hallazgos PRO con su confianza.</summary>
    public sealed record SheetAudit(
        string Drawing, string Sheet, int Dimensions, int OrthoViews,
        IReadOnlyList<ProFinding> Findings);

    /// <summary>Audita todas las hojas de un .idw. Nunca guarda ni modifica el documento.</summary>
    public List<SheetAudit> Audit(string idwPath)
    {
        var result = new List<SheetAudit>();
        DrawingDocument? doc = null;
        try
        {
            doc = (DrawingDocument)_app.Documents.Open(idwPath, OpenVisible: false);
            foreach (Sheet sheet in doc.Sheets)
            {
                try
                {
                    var dims = new List<GeneralDimension>();
                    foreach (GeneralDimension d in sheet.DrawingDimensions.GeneralDimensions)
                        dims.Add(d);

                    // Mismo recorte que el QA de generación: los analizadores PRO reciben las
                    // ortogonales (sin detalles, sin iso — la iso se reconoce por la CÁMARA,
                    // nunca por el nombre, como en SnapshotReader).
                    var ortho = new List<DrawingView>();
                    foreach (DrawingView v in sheet.DrawingViews)
                    {
                        try
                        {
                            if (v.ViewType == DrawingViewTypeEnum.kDetailDrawingViewType) continue;
                            if (IsIsometric(v)) continue;
                            ortho.Add(v);
                        }
                        catch { /* vista ilegible: no participa */ }
                    }

                    var findings = DrawingQualityAnalyzer.ExtractProfessionalFindings(
                        dims, ortho.ToArray(), sheet);
                    result.Add(new SheetAudit(
                        System.IO.Path.GetFileNameWithoutExtension(idwPath),
                        SafeSheetName(sheet), dims.Count, ortho.Count, findings));
                }
                catch (Exception exSheet)
                {
                    _log($"[ProCorpus] Hoja ilegible en '{System.IO.Path.GetFileName(idwPath)}': {exSheet.Message}");
                }
            }
        }
        finally
        {
            try { doc?.Close(true); } catch { /* el cierre nunca tumba el lote */ }
        }
        return result;
    }

    private static bool IsIsometric(DrawingView v)
    {
        try
        {
            var o = v.Camera.ViewOrientationType;
            return o is ViewOrientationTypeEnum.kIsoTopLeftViewOrientation
                or ViewOrientationTypeEnum.kIsoTopRightViewOrientation
                or ViewOrientationTypeEnum.kIsoBottomLeftViewOrientation
                or ViewOrientationTypeEnum.kIsoBottomRightViewOrientation;
        }
        catch { return false; }
    }

    private static string SafeSheetName(Sheet sheet)
    {
        try { return sheet.Name ?? "?"; } catch { return "?"; }
    }
}
