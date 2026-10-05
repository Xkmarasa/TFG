using System.Runtime.InteropServices;
using Inventor;

// Miniproyecto de OCLUSIÓN y curva→ocurrencia (plan v5 Fase 1, disciplina INVENTOR_BUGS):
// abre E02, crea plano + vista frontal y sondea:
//   1. ¿DrawingCurves refleja las curvas tras crear la vista? ¿hace falta Update?
//   2. ¿Se puede mapear cada curva a su OCURRENCIA de origen (ModelGeometry → EdgeProxy →
//      ContainingOccurrence)? — la señal para "componente sin curvas visibles = OCLUIDO".
//   3. Bonus contacto fino: ¿qué expone SurfaceBody para caras planas enfrentadas?
// Consola descartable: imprime [OK]/[FAIL] y datos crudos; no toca la solución.
internal static class Program
{
    private static int Main()
    {
        var asmPath = @"C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301-E02.iam";

        Console.WriteLine("[diag] Arrancando Inventor...");
        var invType = Type.GetTypeFromProgID("Inventor.Application")
                      ?? throw new InvalidOperationException("Inventor no registrado.");
        var inv = (Inventor.Application)Activator.CreateInstance(invType)!;
        inv.Visible = false;
        inv.SilentOperation = true;

        Document? model = null;
        DrawingDocument? drawing = null;
        try
        {
            Console.WriteLine("[diag] Abriendo E02...");
            model = inv.Documents.Open(asmPath, true);
            var asm = (AssemblyDocument)model;
            var occNames = new List<string>();
            foreach (ComponentOccurrence o in asm.ComponentDefinition.Occurrences)
                occNames.Add(o.Name);
            Console.WriteLine($"[diag] Ocurrencias 1er nivel ({occNames.Count}): {string.Join(", ", occNames)}");

            drawing = (DrawingDocument)inv.Documents.Add(DocumentTypeEnum.kDrawingDocumentObject, "", true);
            var sheet = drawing.ActiveSheet;
            var tg = inv.TransientGeometry;

            var view = sheet.DrawingViews.AddBaseView(
                (_Document)model, tg.CreatePoint2d(20.0, 15.0), 0.05,
                ViewOrientationTypeEnum.kFrontViewOrientation,
                DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);

            Console.WriteLine($"[diag] Curvas ANTES de Update: {view.DrawingCurves.Count}");
            drawing.Update();
            var curves = view.DrawingCurves;
            Console.WriteLine($"[diag] Curvas TRAS Update: {curves.Count}");

            // ── Sondeo curva→ocurrencia ──
            var byOwner = new Dictionary<string, int>();
            var probed = 0;
            foreach (DrawingCurve c in curves)
            {
                if (++probed > 1500) break;
                string key;
                try
                {
                    var g = c.ModelGeometry;
                    if (g == null) { key = "(sin ModelGeometry)"; }
                    else if (g is Edge edge)
                    {
                        key = "edge-sin-occ";
                        try
                        {
                            // EdgeProxy (geometría en contexto de ensamblaje) expone
                            // ContainingOccurrence — LA incógnita del miniproyecto.
                            if (edge is EdgeProxy proxy)
                                key = "occ:" + proxy.ContainingOccurrence.Name;
                            else
                                key = "edge-directo:" + edge.GetType().Name;
                        }
                        catch (Exception ex) { key = "edge-occ-FAIL:" + ex.GetType().Name; }
                    }
                    else key = "otro:" + g.GetType().Name;
                }
                catch { key = "(curva ilegible)"; }

                byOwner.TryGetValue(key, out var n);
                byOwner[key] = n + 1;
            }
            Console.WriteLine($"[diag] Curvas sondeadas: {probed}");
            foreach (var kv in byOwner.OrderByDescending(k => k.Value))
                Console.WriteLine($"   {kv.Key} -> {kv.Value}");

            // Señal de OCLUSIÓN: ocurrencias sin ninguna curva visible en esta vista.
            var visibles = byOwner.Keys.Where(k => k.StartsWith("occ:")).Select(k => k[4..]).ToHashSet();
            var ocultas = occNames.Where(n => !visibles.Contains(n)).ToList();
            Console.WriteLine(ocultas.Count > 0
                ? $"[OK] Señal de oclusión: {ocultas.Count} ocurrencia(s) SIN curvas visibles en Frontal: {string.Join(", ", ocultas)}"
                : "[diag] Ninguna ocurrencia totalmente oculta en Frontal (todas aportan curvas).");

            // ── Bonus contacto fino: caras planas de las 2 primeras ocurrencias ──
            try
            {
                var occs = asm.ComponentDefinition.Occurrences;
                var a = occs[1]; var b = occs[2];
                int planarA = CountPlanarFaces(a), planarB = CountPlanarFaces(b);
                Console.WriteLine($"[OK] SurfaceBody accesible via ocurrencia: {a.Name} caras planas={planarA}, {b.Name} caras planas={planarB} (base para coplanaridad).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FAIL] Sondeo de caras planas: {ex.Message}");
            }

            return 0;
        }
        finally
        {
            Console.WriteLine("[diag] Cerrando...");
            try { drawing?.Close(true); } catch { }
            try { model?.Close(true); } catch { }
            try { inv.Quit(); } catch { }
            try { Marshal.ReleaseComObject(inv); } catch { }
        }
    }

    private static int CountPlanarFaces(ComponentOccurrence occ)
    {
        var planar = 0;
        foreach (SurfaceBody body in occ.SurfaceBodies)
        {
            foreach (Face face in body.Faces)
            {
                try { if (face.SurfaceType == SurfaceTypeEnum.kPlaneSurface) planar++; }
                catch { }
            }
        }
        return planar;
    }
}
