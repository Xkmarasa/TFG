using Inventor;
using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Inventor;

public class AssemblyReader : IAssemblyReader
{
    private readonly Application _inventorApp;
    private readonly IPartReader _partReader;

    public AssemblyReader(Application inventorApp, IPartReader? partReader = null)
    {
        _inventorApp = inventorApp;
        _partReader = partReader ?? new PartReader();
    }

    public List<InventorComponentInfo> ReadAssembly(string assemblyPath)
    {
        if (string.IsNullOrWhiteSpace(assemblyPath))
            throw new ArgumentException("La ruta del ensamblaje está vacía.");

        if (!System.IO.File.Exists(assemblyPath))
            throw new FileNotFoundException("No existe el archivo de ensamblaje.", assemblyPath);

        var document = _inventorApp.Documents.Open(assemblyPath, true);

        if (document.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("El archivo seleccionado no es un ensamblaje .iam.");

        var assemblyDocument = (AssemblyDocument)document;
        var definition = assemblyDocument.ComponentDefinition;

        var components = new Dictionary<string, InventorComponentInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (ComponentOccurrence occurrence in definition.Occurrences)
        {
            ReadOccurrenceRecursive(occurrence, components, null);
        }

        return components.Values
            .OrderBy(x => x.FileName)
            .ToList();
    }

    /// <summary>
    /// Una única pasada recursiva del árbol: construye a la vez el listado plano de piezas
    /// únicas (igual que <see cref="ReadAssembly"/>) y, sin abrir ningún documento adicional
    /// (los subensamblajes ya están resueltos en memoria como parte del mismo árbol COM), la
    /// agrupación de piezas por estructura de primer nivel.
    /// </summary>
    public AssemblyTree ReadAssemblyTree(string assemblyPath)
    {
        if (string.IsNullOrWhiteSpace(assemblyPath))
            throw new ArgumentException("La ruta del ensamblaje está vacía.");

        if (!System.IO.File.Exists(assemblyPath))
            throw new FileNotFoundException("No existe el archivo de ensamblaje.", assemblyPath);

        var document = _inventorApp.Documents.Open(assemblyPath, true);

        if (document.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("El archivo seleccionado no es un ensamblaje .iam.");

        var assemblyDocument = (AssemblyDocument)document;
        var definition = assemblyDocument.ComponentDefinition;

        var allParts         = new Dictionary<string, InventorComponentInfo>(StringComparer.OrdinalIgnoreCase);
        var structures       = new List<StructureInfo>();
        var seenStructurePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Ficheros de subensamblaje que ya tienen (o van a tener) documentación propia. Se
        // PRE-SIEMBRA con las estructuras de primer nivel antes de recorrer nada: así un .iam
        // que aparece anidado dentro de una estructura anterior a su aparición de primer nivel
        // no le "roba el sitio" (su documentación es la de primer nivel; la aparición anidada
        // no genera StructureInfo duplicado — regla de reutilización de la jerarquía).
        var documentedStructurePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ComponentOccurrence occurrence in definition.Occurrences)
        {
            try
            {
                if (occurrence.Suppressed) continue;
                if (occurrence.Definition.Document is Document d
                    && d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject
                    && !string.IsNullOrWhiteSpace(d.FullFileName))
                    documentedStructurePaths.Add(d.FullFileName);
            }
            catch { }
        }

        foreach (ComponentOccurrence occurrence in definition.Occurrences)
        {
            try
            {
                if (occurrence.Suppressed) continue;

                var occDocument = occurrence.Definition.Document as Document;
                if (occDocument == null) continue;

                var fullPath = occDocument.FullFileName;
                if (string.IsNullOrWhiteSpace(fullPath)) continue;

                // La estructura en sí se registra en allParts (como ya hacía ReadAssembly),
                // pero NO en su propia lista de piezas — esa lista son sus hijos recursivos.
                // Esto también actualiza Quantity si el mismo fichero de estructura aparece
                // repetido como varias ocurrencias de primer nivel (p.ej. dos piezas simétricas).
                ReadOccurrenceRecursive(occurrence, allParts, null);

                if (occDocument.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
                    continue;

                // Una misma estructura (mismo fichero) puede aparecer varias veces como
                // ocurrencia de primer nivel — se recorre sus hijos y se registra una sola vez.
                if (!seenStructurePaths.Add(fullPath))
                    continue;

                var structureScope = new Dictionary<string, InventorComponentInfo>(StringComparer.OrdinalIgnoreCase);
                var subStructures  = new List<StructureInfo>();
                var subAssembly = (AssemblyDocument)occDocument;
                foreach (ComponentOccurrence child in subAssembly.ComponentDefinition.Occurrences)
                    ReadOccurrenceRecursive(child, allParts,
                        new List<Dictionary<string, InventorComponentInfo>> { structureScope },
                        subStructures, documentedStructurePaths);

                structures.Add(new StructureInfo
                {
                    Name          = System.IO.Path.GetFileName(fullPath),
                    FullPath      = fullPath,
                    Info          = allParts[fullPath],
                    Parts         = structureScope.Values.OrderBy(x => x.FileName).ToList(),
                    SubStructures = subStructures,
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"No se pudo leer ocurrencia de primer nivel: {occurrence.Name}. Error: {ex.Message}");
            }
        }

        return new AssemblyTree
        {
            AllParts   = allParts.Values.OrderBy(x => x.FileName).ToList(),
            Structures = structures.OrderBy(x => x.Name).ToList(),
        };
    }

    public InventorComponentInfo ReadOverallInfo(string assemblyPath)
    {
        if (string.IsNullOrWhiteSpace(assemblyPath))
            throw new ArgumentException("La ruta del ensamblaje está vacía.");

        if (!System.IO.File.Exists(assemblyPath))
            throw new FileNotFoundException("No existe el archivo de ensamblaje.", assemblyPath);

        var document = _inventorApp.Documents.Open(assemblyPath, true);

        if (document.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
            throw new InvalidOperationException("El archivo seleccionado no es un ensamblaje .iam.");

        var assemblyDocument = (AssemblyDocument)document;
        var box = assemblyDocument.ComponentDefinition.RangeBox;

        var info = new InventorComponentInfo
        {
            FileName = System.IO.Path.GetFileName(assemblyPath),
            FullPath = assemblyPath,
            DisplayName = assemblyDocument.DisplayName,
            DocumentType = document.DocumentType.ToString(),
            IsAssembly = true,
            Type = ComponentType.Assembly,
            GenerateDrawing = true
        };

        ApplyBoundingBox(info,
            box.MinPoint.X, box.MaxPoint.X,
            box.MinPoint.Y, box.MaxPoint.Y,
            box.MinPoint.Z, box.MaxPoint.Z);

        document.Close(true);

        return info;
    }

    /// <param name="structureScope">
    /// Si no es null, cada pieza encontrada (la misma instancia que se guarda en
    /// <paramref name="components"/>) también se indexa aquí — usado por
    /// <see cref="ReadAssemblyTree"/> para acumular las piezas de una estructura de primer
    /// nivel sin necesidad de volver a abrir su documento.
    /// </param>
    private void ReadOccurrenceRecursive(
        ComponentOccurrence occurrence,
        Dictionary<string, InventorComponentInfo> components,
        Dictionary<string, InventorComponentInfo>? structureScope)
        => ReadOccurrenceRecursive(
            occurrence, components,
            structureScope == null
                ? new List<Dictionary<string, InventorComponentInfo>>()
                : new List<Dictionary<string, InventorComponentInfo>> { structureScope },
            subStructureCollector: null, documentedStructurePaths: null);

    /// <param name="scopeStack">
    /// Ámbitos de piezas de TODAS las estructuras ancestras: cada pieza encontrada (misma
    /// instancia que en <paramref name="components"/>) se indexa en todos ellos — las piezas de
    /// un .iam anidado siguen contando en el <c>Parts</c> de su estructura de primer nivel (que
    /// es quien genera sus planos de pieza), además de en el ámbito propio del anidado.
    /// </param>
    /// <param name="subStructureCollector">
    /// Si no es null, cada subensamblaje hijo directo NUEVO se registra aquí como
    /// <see cref="StructureInfo"/> anidado, con sus propias piezas recursivas y sus propias
    /// subestructuras (recursivo hasta las piezas — regla de la jerarquía: cada nodo documenta a
    /// sus hijos directos y la recursión continúa).
    /// </param>
    /// <param name="documentedStructurePaths">
    /// Ficheros de subensamblaje que ya tienen documentación propia (pre-sembrado con las
    /// estructuras de primer nivel, ampliado con cada anidada nueva): el mismo .iam nunca genera
    /// dos <see cref="StructureInfo"/> — reutilización. Sus apariciones repetidas se siguen
    /// recorriendo (Quantity y ámbitos), solo se omite volver a documentarlas.
    /// </param>
    /// <summary>F23: tope de profundidad del recorrido. Un árbol real no baja de ~10-15 niveles;
    /// llegar a 128 solo es posible con una REFERENCIA CIRCULAR entre .iam (la sospecha del
    /// stack overflow del Inkjet). Al toparlo se AVISA y no se desciende más — el resto del
    /// árbol se sigue leyendo (nunca un crash).</summary>
    private const int MaxTraversalDepth = 128;

    // F23 (91ª): items de la pila EXPLÍCITA del recorrido. VisitItem = visitar una ocurrencia
    // (el pre-orden de la recursión original); CloseItem = cerrar una subestructura anidada
    // DESPUÉS de sus hijos (el post-orden). Referencias COM solo transitorias (vida = una
    // llamada, igual que los frames de la recursión que sustituyen).
    private sealed record VisitItem(
        ComponentOccurrence Occurrence,
        List<Dictionary<string, InventorComponentInfo>> ScopeStack,
        List<StructureInfo>? Collector,
        int Depth,
        // F23-bis (93ª): cadena de ANCESTROS del camino actual. Ver AncestorChain.
        AncestorChain? Ancestors = null);

    /// <summary>
    /// F23-bis (93ª) — la cadena de ensamblajes que llevan HASTA esta ocurrencia, como lista
    /// enlazada inmutable: extenderla es O(1) y los hijos COMPARTEN la cola sin copiar nada
    /// (con miles de ocurrencias, copiar un HashSet por hijo era inviable).
    /// <para><b>Por qué hacía falta</b>: la guardia de PROFUNDIDAD del F23 evitó el stack
    /// overflow, pero solo limita lo hondo que baja UN camino — no cuántos caminos hay. Con una
    /// referencia circular A→B→A el recorrido explora una cantidad EXPONENCIAL de caminos y cada
    /// uno baja hasta 128 antes de rendirse: medido en el Inkjet, <b>13,5 minutos y 96 MB de log
    /// con 354.847 avisos</b> para acabar sin leer nada. Detectar el CICLO —este documento ya
    /// está en mi propia cadena de ancestros— corta el árbol donde toca y en O(profundidad).</para>
    /// </summary>
    private sealed record AncestorChain(string DocPath, AncestorChain? Parent)
    {
        public bool Contains(string docPath)
        {
            for (var node = this; node != null; node = node.Parent)
                if (string.Equals(node.DocPath, docPath, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }

    private sealed record CloseItem(
        InventorComponentInfo Info,
        string FullPath,
        Dictionary<string, InventorComponentInfo> OwnScope,
        List<StructureInfo> OwnSubStructures,
        List<StructureInfo> Collector);

    private void ReadOccurrenceRecursive(
        ComponentOccurrence occurrence,
        Dictionary<string, InventorComponentInfo> components,
        List<Dictionary<string, InventorComponentInfo>> scopeStack,
        List<StructureInfo>? subStructureCollector,
        HashSet<string>? documentedStructurePaths)
    {
        // F23 (91ª, fix del stack overflow 0xC00000FD del Inkjet — el C1 se revirtió por no
        // cubrir este camino): la recursión pasa a ITERATIVA con la pila en el HEAP. El ORDEN
        // es idéntico al recursivo por construcción: los hijos se apilan en orden INVERSO (el
        // pop los procesa en el orden original) y el CloseItem de una estructura queda DEBAJO
        // de sus hijos (se ejecuta tras ellos = post-orden). El try/catch por item reproduce el
        // try/catch por frame de la recursión (un fallo en una ocurrencia jamás tumba el árbol).
        var work = new Stack<object>();
        // F23-bis: un aviso por documento, no por camino (el ciclo se recorre muchas veces).
        var reportedCycles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        work.Push(new VisitItem(occurrence, scopeStack, subStructureCollector, 0));

        while (work.Count > 0)
        {
            var item = work.Pop();

            if (item is CloseItem close)
            {
                try
                {
                    close.Collector.Add(new StructureInfo
                    {
                        Name          = System.IO.Path.GetFileName(close.FullPath),
                        FullPath      = close.FullPath,
                        Info          = close.Info,
                        Parts         = close.OwnScope.Values.OrderBy(x => x.FileName).ToList(),
                        SubStructures = close.OwnSubStructures,
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"No se pudo cerrar subestructura: {close.FullPath}. Error: {ex.Message}");
                }
                continue;
            }

            var v = (VisitItem)item;
            try
            {
                if (v.Occurrence.Suppressed)
                    continue;

                var document = v.Occurrence.Definition.Document as Document;

                if (document == null)
                    continue;

                var fullPath = document.FullFileName;

                if (string.IsNullOrWhiteSpace(fullPath))
                    continue;

                if (!components.TryGetValue(fullPath, out var info))
                {
                    info = CreateComponentInfo(document, v.Occurrence);
                    components[fullPath] = info;
                }

                info.Quantity++;
                foreach (var scope in v.ScopeStack)
                    scope.TryAdd(fullPath, info);

                if (document.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject)
                    continue;

                // F23-bis (93ª) — CICLO REAL: este ensamblaje ya está en mi propia cadena de
                // ancestros, así que descender es repetir el mismo bucle. Se corta AQUÍ y se
                // avisa UNA VEZ por documento (antes, la guardia de profundidad avisaba una vez
                // por CAMINO: 354.847 líneas y 96 MB en el Inkjet).
                if (v.Ancestors?.Contains(fullPath) == true)
                {
                    if (reportedCycles.Add(fullPath))
                        Console.WriteLine(
                            $"Referencia CIRCULAR detectada en '{fullPath}': el ensamblaje se " +
                            "contiene a sí mismo por su cadena de ancestros — no se desciende (F23-bis).");
                    continue;
                }

                // Red de seguridad de la 91ª: si algún día hay un anidamiento legítimo de 128
                // niveles, o un ciclo que la cadena no vea, esto sigue evitando el desbordamiento.
                // También se avisa una sola vez por documento.
                if (v.Depth >= MaxTraversalDepth)
                {
                    if (reportedCycles.Add(fullPath))
                        Console.WriteLine(
                            $"Profundidad máxima ({MaxTraversalDepth}) alcanzada en '{fullPath}': " +
                            "posible referencia circular entre ensamblajes — no se desciende más (F23).");
                    continue;
                }

                var subAssembly = (AssemblyDocument)document;

                // Los hijos se materializan ANTES de apilar nada: si la enumeración COM falla,
                // el catch deja este subárbol sin apilar (mismo resultado que el catch del
                // frame recursivo: la estructura no se cierra a medias).
                var children = new List<ComponentOccurrence>();
                foreach (ComponentOccurrence child in subAssembly.ComponentDefinition.Occurrences)
                    children.Add(child);

                // ¿Subestructura anidada nueva? Abre su propio ámbito de piezas y su propia
                // lista de hijas SIN dejar de acumular en los ámbitos ancestros. Si el fichero
                // ya está documentado (repetido, o es una estructura de primer nivel), se
                // recorre igualmente pero sin recolectar nada nuevo.
                var childStack     = v.ScopeStack;
                var childCollector = (List<StructureInfo>?)null;

                if (v.Collector != null && documentedStructurePaths != null
                    && documentedStructurePaths.Add(fullPath))
                {
                    var ownScope         = new Dictionary<string, InventorComponentInfo>(StringComparer.OrdinalIgnoreCase);
                    var ownSubStructures = new List<StructureInfo>();
                    childStack       = new List<Dictionary<string, InventorComponentInfo>>(v.ScopeStack) { ownScope };
                    childCollector   = ownSubStructures;
                    work.Push(new CloseItem(info, fullPath, ownScope, ownSubStructures, v.Collector));
                }

                // F23-bis: los hijos heredan la cadena de ancestros CON este ensamblaje dentro.
                var childAncestors = new AncestorChain(fullPath, v.Ancestors);
                for (var i = children.Count - 1; i >= 0; i--)
                    work.Push(new VisitItem(children[i], childStack, childCollector, v.Depth + 1, childAncestors));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"No se pudo leer componente: {v.Occurrence.Name}. Error: {ex.Message}");
            }
        }
    }

    private InventorComponentInfo CreateComponentInfo(Document document, ComponentOccurrence occurrence)
    {
        var fullPath = document.FullFileName;

        var info = new InventorComponentInfo
        {
            FileName = System.IO.Path.GetFileName(fullPath),
            FullPath = fullPath,
            DisplayName = occurrence.Name,
            DocumentType = document.DocumentType.ToString(),
            IsAssembly = document.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject,
            IsPart = document.DocumentType == DocumentTypeEnum.kPartDocumentObject,
            IsWeldment = document is AssemblyDocument assemblyDoc && assemblyDoc.ComponentDefinition is WeldmentComponentDefinition
        };

        info.PartNumber = GetPropertyValue(document, "Design Tracking Properties", "Part Number");
        info.Description = GetPropertyValue(document, "Design Tracking Properties", "Description");
        info.Material = GetMaterial(document);

        ReadBoundingBoxMm(occurrence, info);
        _partReader.EnrichPartInfo(info, document);

        return info;
    }

    private static string GetPropertyValue(Document document, string propertySetName, string propertyName)
    {
        try
        {
            var propertySet = document.PropertySets[propertySetName];
            var property = propertySet[propertyName];

            return property.Value?.ToString() ?? "";
        }
        catch
        {
            return "";
        }
    }

    private static string GetMaterial(Document document)
    {
        try
        {
            if (document is PartDocument partDocument)
                return partDocument.ComponentDefinition.Material?.Name ?? "";

            return "";
        }
        catch
        {
            return "";
        }
    }

    private static void ReadBoundingBoxMm(ComponentOccurrence occurrence, InventorComponentInfo info)
    {
        try
        {
            var box = occurrence.RangeBox;
            ApplyBoundingBox(info, box.MinPoint.X, box.MaxPoint.X,
                                   box.MinPoint.Y, box.MaxPoint.Y,
                                   box.MinPoint.Z, box.MaxPoint.Z);
        }
        catch
        {
            info.LengthMm = 0;
            info.WidthMm  = 0;
            info.HeightMm = 0;
        }
    }

    private static void ApplyBoundingBox(
        InventorComponentInfo info,
        double minX, double maxX, double minY, double maxY, double minZ, double maxZ)
    {
        info.MinXCm = minX;
        info.MaxXCm = maxX;
        info.MinYCm = minY;
        info.MaxYCm = maxY;
        info.MinZCm = minZ;
        info.MaxZCm = maxZ;

        info.LengthMm = Math.Round(Math.Abs(maxX - minX) * 10, 2);
        info.WidthMm  = Math.Round(Math.Abs(maxY - minY) * 10, 2);
        info.HeightMm = Math.Round(Math.Abs(maxZ - minZ) * 10, 2);
    }
}