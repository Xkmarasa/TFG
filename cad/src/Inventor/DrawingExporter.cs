using Inventor;
using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Inventor;

public class DrawingExporter : IDrawingExporter
{
    private const string PdfTranslatorClientId = "{0AC6FD96-2F4D-42CE-8BE0-8AEA580399E4}";

    private readonly Application _inventorApp;

    public DrawingExporter(Application inventorApp)
    {
        _inventorApp = inventorApp;
    }

    public void ExportToPdf(DrawingJob job)
    {
        ExportSinglePdf(job.OutputIdwPath, job.OutputPdfPath);

        if (!string.IsNullOrEmpty(job.OutputIdwPath2) && !string.IsNullOrEmpty(job.OutputPdfPath2))
            ExportSinglePdf(job.OutputIdwPath2, job.OutputPdfPath2);
    }

    /// <summary>
    /// 93ª-septies — exportar UN `.idw` suelto, sin `DrawingJob`. Es lo que necesitaba el pendiente
    /// «exportar los PDFs de los 227»: el exportador estaba completo y **sin un solo consumidor**
    /// (barrido de huérfanos de la 93ª-septies). Lo usa el verbo `--exportar-pdf`.
    /// </summary>
    public void ExportToPdf(string idwPath, string pdfPath) => ExportSinglePdf(idwPath, pdfPath);

    public void ExportToDwg(DrawingJob job)
    {
        ExportSingleDwg(job.OutputIdwPath, job.OutputDwgPath);

        if (!string.IsNullOrEmpty(job.OutputIdwPath2) && !string.IsNullOrEmpty(job.OutputDwgPath2))
            ExportSingleDwg(job.OutputIdwPath2, job.OutputDwgPath2);
    }

    private void ExportSinglePdf(string idwPath, string pdfPath)
    {
        var drawingDocument = OpenDrawing(idwPath);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pdfPath)!);

            var pdfAddIn = (TranslatorAddIn)_inventorApp.ApplicationAddIns.ItemById[PdfTranslatorClientId];

            var context = _inventorApp.TransientObjects.CreateTranslationContext();
            context.Type = IOMechanismEnum.kFileBrowseIOMechanism;

            var options = _inventorApp.TransientObjects.CreateNameValueMap();

            var dataMedium = _inventorApp.TransientObjects.CreateDataMedium();
            dataMedium.FileName = pdfPath;

            pdfAddIn.SaveCopyAs(drawingDocument, context, options, dataMedium);
        }
        finally
        {
            drawingDocument.Close(true);
        }
    }

    private void ExportSingleDwg(string idwPath, string dwgPath)
    {
        var drawingDocument = OpenDrawing(idwPath);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dwgPath)!);

            drawingDocument.SaveAs(dwgPath, true);
        }
        finally
        {
            drawingDocument.Close(true);
        }
    }

    private DrawingDocument OpenDrawing(string idwPath)
    {
        if (!System.IO.File.Exists(idwPath))
            throw new FileNotFoundException("No existe el plano .idw a exportar.", idwPath);

        return (DrawingDocument)_inventorApp.Documents.Open(idwPath, true);
    }

    // ── L2 (94ª): DXF del DESARROLLO de una pieza de chapa ────────────────────────────────────
    // **Por qué existe y por qué NO sale del .idw**: el DXF que consume la máquina de corte es el
    // del FLAT PATTERN del modelo, no una traducción del plano — un .idw traducido arrastra
    // cajetín, cotas y marco, que la máquina no sabe leer. Inventor expone justo eso en
    // `SheetMetalComponentDefinition.DataIO`.
    //
    // Es el «cinturón de seguridad» de L1: mover el desarrollo fuera de la vista principal del PDF
    // solo es aceptable si su información NO se pierde. Primero la red, después el salto.
    private const string FlatPatternDxfFormat =
        "FLAT PATTERN DXF?AcadVersion=2000&OuterProfileLayer=IV_OUTER_PROFILE";

    /// <summary>Resultado de intentar exportar el desarrollo: por qué NO salió es tan útil como que salga.</summary>
    public enum DxfOutcome { Exported, NotSheetMetal, NoFlatPattern, Failed }

    /// <summary>
    /// Exporta a DXF el desarrollo de un `.ipt` de chapa. Devuelve el motivo cuando no se puede:
    /// una pieza que no es chapa NO es un error, es un dato (y se cuenta aparte de los fallos).
    /// ⚠️ COM exige rutas ABSOLUTAS (INVENTOR_BUGS §Documents.Open): el llamador las resuelve.
    /// </summary>
    public DxfOutcome ExportFlatPatternToDxf(string iptPath, string dxfPath, Action<string>? log = null)
    {
        if (!System.IO.File.Exists(iptPath))
            throw new FileNotFoundException("No existe la pieza .ipt a exportar.", iptPath);

        PartDocument? part = null;
        try
        {
            part = (PartDocument)_inventorApp.Documents.Open(iptPath, false);   // sin ventana
            if (part.ComponentDefinition is not SheetMetalComponentDefinition smd)
                return DxfOutcome.NotSheetMetal;

            if (!smd.HasFlatPattern)
            {
                log?.Invoke($"[DXF] {System.IO.Path.GetFileName(iptPath)}: sin desarrollo, creándolo (Unfold)…");
                try { smd.Unfold(); } catch { return DxfOutcome.NoFlatPattern; }
            }
            if (!smd.HasFlatPattern) return DxfOutcome.NoFlatPattern;

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dxfPath)!);
            smd.DataIO.WriteDataToFile(FlatPatternDxfFormat, dxfPath);

            // Verificar por CONTENIDO y no por ausencia de excepción: es la trampa nº1 de esta casa
            // (un exit 0 que no generó nada). Un DXF vacío o de 0 bytes no es un DXF.
            var info = new FileInfo(dxfPath);
            return info.Exists && info.Length > 0 ? DxfOutcome.Exported : DxfOutcome.Failed;
        }
        catch (Exception ex)
        {
            log?.Invoke($"[DXF] Falló {System.IO.Path.GetFileName(iptPath)}: {ex.Message}");
            return DxfOutcome.Failed;
        }
        finally
        {
            // Close(true) = SIN guardar: `Unfold()` modifica el documento y este exportador es de
            // solo lectura — jamás debe dejar el modelo del usuario tocado.
            try { part?.Close(true); } catch { }
        }
    }
}
