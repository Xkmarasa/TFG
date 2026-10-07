"""Inventario de referencias externas (pares 3D ↔ plano): qué es cada archivo y para qué sirve.

Recorre una carpeta de ``dataset/externo/<fuente>/`` y, para cada archivo:

* lo clasifica por **papel** en la validación (``ROLES``): modelo 3D neutro, modelo 3D nativo, plano 2D,
  plano nativo, imagen, documentación u otro;
* mide lo que decide si sirve:
  - **STEP:** esquema, unidad, número de sólidos y si trae PMI semántica (AP242) o solo gráfica;
  - **PDF:** páginas, formato de hoja, texto extraíble o en trazos, ráster o PDF 3D;
  - **DXF:** número de entidades DIMENSION;
  - **imagen:** tamaño en píxeles;
* propone el **grado** del par (``GRADOS``) según los archivos de la pieza.

Las piezas se agrupan por carpeta o, si en una carpeta hay muchas, por una clave del nombre (código de pieza).
El grado SILVER-catálogo (cotas con letras) no se detecta solo: se asigna a mano en la ficha.

Los archivos de terceros no se publican; este módulo solo los lee.
"""
from __future__ import annotations

import re
from dataclasses import asdict, dataclass, field
from pathlib import Path

# Tipos de archivo y su papel en la validación (también es la guía de búsqueda: docs en dataset/externo/README.md)
EXT_3D_NEUTRO = {".stp": "STEP", ".step": "STEP"}
EXT_3D_NATIVO = {".ipt": "Inventor", ".catpart": "CATIA V5", ".sldprt": "SolidWorks", ".f3d": "Fusion 360",
                 ".par": "Solid Edge", ".x_t": "Parasolid", ".sat": "ACIS", ".igs": "IGES", ".iges": "IGES"}
EXT_PLANO_NATIVO = {".idw": "Inventor", ".slddrw": "SolidWorks", ".catdrawing": "CATIA V5", ".dft": "Solid Edge"}
EXT_PLANO_2D = {".pdf": "PDF", ".dxf": "DXF", ".dwg": "DWG", ".dwf": "DWF", ".dwfx": "DWFx"}
IMAGEN_MIN_PX = 1000  # lado mayor mínimo para que una imagen se considere un plano (y no una miniatura)
EXT_IMAGEN = {".jpg", ".jpeg", ".png", ".gif", ".tif", ".tiff", ".bmp"}
EXT_DOC = {".txt", ".md", ".xlsx", ".xls", ".csv", ".pptx", ".docx"}
EXT_ENSAMBLAJE = {".iam", ".sldasm", ".catproduct", ".asm"}

ROLES = {
    "3d_neutro": "modelo 3D en formato neutro (STEP): lo lee el lector propio y lo abre Inventor",
    "3d_nativo": "modelo 3D nativo de un CAD (Inventor lo abre directamente o lo importa)",
    "ensamblaje": "conjunto: hay que separar las piezas",
    "plano_2d": "plano en PDF, DXF o DWG",
    "plano_nativo": "plano nativo de un CAD (IDW de Inventor: entra directo a --huella)",
    "imagen": "plano o vista en imagen (ráster): requiere OCR o transcripción",
    "documentacion": "README, hojas de definiciones, presentaciones",
    "comprimido": "ZIP sin extraer",
    "otro": "sin uso previsto",
}

GRADOS = {
    "GOLD-A": "plano ortográfico con valores y texto extraíble (PDF vectorial, DXF con DIMENSION o plano nativo) + 3D del mismo autor",
    "GOLD-B": "plano con valores pero texto en trazos o en imagen (requiere OCR o transcripción) + 3D del mismo autor",
    "MBD-PMI": "3D con PMI semántica (STEP AP242): cotas y tolerancias enlazadas a caras; vistas anotadas, sin plano ortográfico",
    "SILVER-catálogo": "plano de catálogo con cotas como letras y tabla (asignación manual)",
    "SOLO-PLANO": "plano humano sin 3D: hay que modelar la pieza para tener el par",
    "SOLO-3D": "modelo sin plano: geometría de prueba, no referencia",
}

# Entidades de PMI en STEP (AP242 semántica; AP203/AP214 solo gráfica)
_PMI_SEMANTICA = ("DIMENSIONAL_SIZE", "DIMENSIONAL_LOCATION", "ANGULAR_SIZE", "ANGULAR_LOCATION",
                  "GEOMETRIC_TOLERANCE", "DATUM_FEATURE", "DATUM_REFERENCE")
_PMI_GRAFICA = ("ANNOTATION_CURVE_OCCURRENCE", "ANNOTATION_OCCURRENCE", "TESSELLATED_ANNOTATION_OCCURRENCE",
                "ANNOTATION_PLACEHOLDER_OCCURRENCE", "DRAUGHTING_CALLOUT")
_TOLERANCIAS = re.compile(r"\b([A-Z_]*TOLERANCE)\s*\(")

# Formatos de hoja (mm, apaisado o vertical)
_HOJAS = {"A4": (210, 297), "A3": (297, 420), "A2": (420, 594), "A1": (594, 841), "A0": (841, 1189),
          "Carta": (216, 279), "Tabloide": (279, 432)}


@dataclass
class Archivo:
    ruta: str
    tipo: str            # extensión normalizada o formato
    rol: str
    bytes: int
    info: dict = field(default_factory=dict)


def _ext(p: Path) -> str:
    n = p.name.lower()
    if re.search(r"\.prt(\.\d+)?$", n):     # NX o Creo (.prt.5)
        return ".prt"
    if re.search(r"\.asm(\.\d+)?$", n):
        return ".asm"
    if n.endswith(".step.zip") or n.endswith(".stp.zip"):
        return ".zip"
    return p.suffix.lower()


def rol(p: Path) -> str:
    e = _ext(p)
    if e in EXT_3D_NEUTRO:
        return "3d_neutro"
    if e in EXT_3D_NATIVO or e == ".prt":
        return "3d_nativo"
    if e in EXT_ENSAMBLAJE:
        return "ensamblaje"
    if e in EXT_PLANO_NATIVO:
        return "plano_nativo"
    if e in EXT_PLANO_2D:
        return "plano_2d"
    if e in EXT_IMAGEN:
        return "imagen"
    if e in EXT_DOC:
        return "documentacion"
    if e == ".zip":
        return "comprimido"
    return "otro"


# ───────────────────────────── STEP ─────────────────────────────

def _unidad_longitud(ent: str) -> str | None:
    if "LENGTH_UNIT" not in ent:
        return None
    if re.search(r"CONVERSION_BASED_UNIT\s*\(\s*'INCH'", ent, re.I):
        return "pulgada"
    if re.search(r"SI_UNIT\s*\(\s*\.MILLI\.\s*,\s*\.METRE\.\s*\)", ent) or "'MILLIMETRE'" in ent.upper():
        return "mm"
    if re.search(r"SI_UNIT\s*\(\s*\$\s*,\s*\.METRE\.\s*\)", ent):
        return "m"
    return None


def unidad_step(texto: str) -> str | None:
    """Unidad de longitud del contexto (GLOBAL_UNIT_ASSIGNED_CONTEXT). Un mismo archivo puede declarar mm y
    pulgadas (los FTC del NIST definen la pulgada a partir del mm); manda la que asigna el contexto."""
    for m in re.finditer(r"GLOBAL_UNIT_ASSIGNED_CONTEXT\s*\(\s*\(([^)]*)\)", texto):
        for ref in re.findall(r"#(\d+)", m.group(1)):
            e = re.search(rf"#{ref}\s*=\s*([^;]*);", texto)
            u = _unidad_longitud(e.group(1)) if e else None
            if u:
                return u
    # Sin contexto legible: la pulgada solo aparece si se usa; si no, mm o m
    if re.search(r"CONVERSION_BASED_UNIT\s*\(\s*'INCH'", texto, re.I):
        return "pulgada"
    if re.search(r"SI_UNIT\s*\(\s*\.MILLI\.\s*,\s*\.METRE\.\s*\)", texto):
        return "mm"
    if re.search(r"SI_UNIT\s*\(\s*\$\s*,\s*\.METRE\.\s*\)", texto):
        return "m"
    return None


def info_step_texto(texto: str) -> dict:
    """Esquema, unidad, sólidos y PMI de un STEP (lectura de texto, sin CAD)."""
    cab = texto.split("DATA;", 1)[0]
    m = re.search(r"FILE_SCHEMA\s*\(\s*\(\s*'([^']+)'", cab)
    esquema = m.group(1) if m else None
    unidad = unidad_step(texto)
    solidos = len(re.findall(r"\b(?:MANIFOLD_SOLID_BREP|BREP_WITH_VOIDS)\s*\(", texto))
    teselado = len(re.findall(r"\bTESSELLATED_SOLID\s*\(", texto))
    semantica = {k: len(re.findall(rf"\b{k}\s*\(", texto)) for k in _PMI_SEMANTICA}
    semantica["tolerancias"] = len(_TOLERANCIAS.findall(texto))
    grafica = sum(len(re.findall(rf"\b{k}\s*\(", texto)) for k in _PMI_GRAFICA)
    n_sem = semantica["DIMENSIONAL_SIZE"] + semantica["DIMENSIONAL_LOCATION"] + semantica["ANGULAR_SIZE"] \
        + semantica["ANGULAR_LOCATION"] + semantica["tolerancias"]
    return {
        "esquema": esquema,
        "ap": "AP242" if esquema and ("AP242" in esquema.upper() or "MANAGED_MODEL_BASED_3D" in esquema.upper())
        else "AP214" if esquema and "AUTOMOTIVE" in esquema.upper()
        else "AP203" if esquema and ("CONFIG_CONTROL" in esquema.upper() or "AP203" in esquema.upper()) else esquema,
        "unidad": unidad,
        "solidos": solidos,
        "solidos_teselados": teselado,
        "pmi_semantica": n_sem,
        "pmi_cotas": semantica["DIMENSIONAL_SIZE"] + semantica["DIMENSIONAL_LOCATION"]
        + semantica["ANGULAR_SIZE"] + semantica["ANGULAR_LOCATION"],
        "pmi_tolerancias": semantica["tolerancias"],
        "pmi_grafica": grafica,
    }


def info_step(ruta: Path) -> dict:
    return info_step_texto(ruta.read_text(encoding="latin-1", errors="replace"))


# ───────────────────────────── PDF ─────────────────────────────

def _hoja(ancho_pt: float, alto_pt: float) -> str:
    a, b = sorted((ancho_pt * 25.4 / 72, alto_pt * 25.4 / 72))
    for nombre, (x, y) in _HOJAS.items():
        if abs(a - x) < 6 and abs(b - y) < 6:
            return nombre
    return f"{a:.0f}x{b:.0f} mm"


GLIFOS_TRAZO = 100  # trazos pequeños rellenos por página a partir de los cuales el texto está dibujado


def clase_pdf(numeros: int, glifos: int, trazos: int, imagen_frac: float, es_3d: bool) -> str:
    """vectorial_texto | vectorial_trazos | raster | 3d | vacio (de una página).

    ``glifos``: trazos rellenos de menos de 9 pt. Un plano con texto real tiene pocos (las puntas de flecha:
    12–16 en los de Leister); uno con el texto convertido en trazos tiene cientos (235–745 en NIST, 151–269 en
    Precious Plastic v2). Por eso decide antes que los números: el cajetín y las notas también llevan números.
    """
    if es_3d:
        return "3d"
    if glifos >= GLIFOS_TRAZO:
        return "vectorial_trazos"
    if numeros >= 4:
        return "vectorial_texto"
    if imagen_frac > 0.5:
        return "raster"
    if trazos >= 100:
        return "vectorial_trazos"
    return "vacio"


def info_pdf(ruta: Path) -> dict:
    import pymupdf

    doc = pymupdf.open(str(ruta))
    es_3d = False
    for x in range(1, doc.xref_length()):
        try:
            obj = doc.xref_object(x, compressed=True)
        except Exception:
            continue
        if "/Subtype/3D" in obj.replace(" ", "") or "/RichMedia" in obj or "/U3D" in obj or "/PRC" in obj:
            es_3d = True
            break
    paginas = []
    for pag in doc:
        texto = pag.get_text()
        numeros = len(re.findall(r"(?<![\w.])\d+(?:[.,]\d+)?(?![\w])", texto))
        area = pag.rect.width * pag.rect.height or 1
        img = 0.0
        for im in pag.get_image_info():
            x0, y0, x1, y1 = im["bbox"]
            img += max(0, x1 - x0) * max(0, y1 - y0)
        dibujos = pag.get_drawings()
        trazos = len(dibujos)
        glifos = sum(1 for d in dibujos if d.get("fill") is not None and d["rect"].width < 9 and d["rect"].height < 9)
        paginas.append({"numeros": numeros, "trazos": trazos, "glifos": glifos, "imagen": min(1.0, img / area),
                        "clase": clase_pdf(numeros, glifos, trazos, min(1.0, img / area), es_3d)})
    p0 = doc[0].rect if doc.page_count else None
    orden = ["vectorial_texto", "vectorial_trazos", "raster", "3d", "vacio"]
    clase = min((p["clase"] for p in paginas), key=orden.index) if paginas else "vacio"
    # Documento de varias láminas: una página de notas no lo convierte en «con texto»
    if paginas and clase != "3d" and sum(p["glifos"] for p in paginas) / len(paginas) >= GLIFOS_TRAZO * 0.8:
        clase = "vectorial_trazos"
    return {
        "paginas": doc.page_count,
        "hoja": _hoja(p0.width, p0.height) if p0 else None,
        "clase": clase,
        "numeros_texto": sum(p["numeros"] for p in paginas),
        "trazos": sum(p["trazos"] for p in paginas),
        "glifos_trazo": sum(p["glifos"] for p in paginas),
        "productor": (doc.metadata or {}).get("producer") or (doc.metadata or {}).get("creator"),
    }


# ───────────────────────────── DXF e imágenes ─────────────────────────────

def info_dxf(ruta: Path) -> dict:
    datos = ruta.read_bytes()
    if datos.startswith(b"AutoCAD Binary DXF"):
        return {"binario": True}
    txt = datos.decode("latin-1", errors="replace")
    lineas = [l.strip() for l in txt.splitlines()]
    cuenta = {"DIMENSION": 0, "TEXT": 0, "MTEXT": 0, "LINE": 0}
    for i in range(len(lineas) - 1):
        if lineas[i] == "0" and lineas[i + 1] in cuenta:
            cuenta[lineas[i + 1]] += 1
    m = re.search(r"\$ACADVER\s+1\s+(\S+)", txt)
    return {"version": m.group(1) if m else None, "cotas_dimension": cuenta["DIMENSION"],
            "textos": cuenta["TEXT"] + cuenta["MTEXT"], "lineas": cuenta["LINE"]}


def info_imagen(ruta: Path) -> dict:
    try:
        from PIL import Image
        with Image.open(ruta) as im:
            return {"px": list(im.size)}
    except Exception as e:  # imagen dañada o formato raro
        return {"error": str(e)}


def analizar(ruta: Path, raiz: Path, documentacion: str | None = None) -> Archivo:
    """``documentacion``: expresión regular de nombres que no son planos aunque lo parezcan (tablas, índices…)."""
    r = rol(ruta)
    if documentacion and re.search(documentacion, ruta.name, re.I):
        r = "documentacion"
    e = _ext(ruta)
    info: dict = {}
    try:
        if r == "3d_neutro":
            info = info_step(ruta)
        elif r == "plano_2d" and e == ".pdf":
            info = info_pdf(ruta)
        elif r == "plano_2d" and e == ".dxf":
            info = info_dxf(ruta)
        elif r == "imagen":
            info = info_imagen(ruta)
        elif r == "3d_nativo":
            info = {"cad": EXT_3D_NATIVO.get(e, "NX/Creo")}
    except Exception as ex:
        info = {"error": f"{type(ex).__name__}: {ex}"}
    return Archivo(str(ruta.relative_to(raiz)).replace("\\", "/"), e, r, ruta.stat().st_size, info)


# ───────────────────────────── piezas y grado ─────────────────────────────

def _plano_util(a: Archivo) -> str | None:
    """'texto' si el plano se puede leer automáticamente, 'ocr' si tiene valores pero no texto, None si no es plano."""
    if a.rol == "plano_nativo":
        return "texto"
    if a.rol == "imagen":
        # las miniaturas (.bmp de Autodesk, ~200 px) no son planos
        return "ocr" if max(a.info.get("px") or [0]) >= IMAGEN_MIN_PX else None
    if a.rol != "plano_2d":
        return None
    if a.tipo == ".pdf":
        c = a.info.get("clase")
        return {"vectorial_texto": "texto", "vectorial_trazos": "ocr", "raster": "ocr"}.get(c)
    if a.tipo == ".dxf":
        return "texto" if a.info.get("cotas_dimension", 0) > 0 or a.info.get("textos", 0) > 0 else None
    if a.tipo == ".dwg":
        return "texto"
    return None  # DWF/DWFx: publicación de un plano nativo; no se lee


def grado(archivos: list[Archivo]) -> tuple[str, str]:
    """Grado propuesto y motivo, según los archivos de una pieza."""
    tres_d = [a for a in archivos if a.rol in ("3d_neutro", "3d_nativo")]
    planos = [(a, _plano_util(a)) for a in archivos]
    texto = [a for a, u in planos if u == "texto"]
    ocr = [a for a, u in planos if u == "ocr"]
    pmi = [a for a in tres_d if a.info.get("pmi_semantica", 0) > 0]
    if tres_d and texto:
        return "GOLD-A", f"3D ({tres_d[0].tipo}) + plano legible ({texto[0].ruta})"
    if pmi:
        return "MBD-PMI", f"STEP con {pmi[0].info['pmi_cotas']} cotas y {pmi[0].info['pmi_tolerancias']} tolerancias semánticas; vistas anotadas sin texto extraíble"
    if tres_d and ocr:
        return "GOLD-B", f"3D + plano con valores en trazos o imagen ({ocr[0].ruta}): requiere OCR o transcripción"
    if texto or ocr:
        return "SOLO-PLANO", "plano sin modelo 3D: modelar la pieza para tener el par"
    if tres_d:
        return "SOLO-3D", "modelo sin plano"
    return "-", "sin modelo ni plano"


_CLAVE = re.compile(r"([A-Z]{2,}-V\d+ \d{4}\.\d{2})")


def clave_pieza(ruta: str) -> str | None:
    """Código de pieza en el nombre (p. ej. 'SHRPRO-V1 1100.01'); None si no hay."""
    m = _CLAVE.search(Path(ruta).name)
    return m.group(1) if m else None


def _clave_nombre(ruta: str) -> str:
    """Carpeta + nombre sin extensión: agrupa 'Back Bracket.ipt', '.idw' y '.dwg' de la misma carpeta."""
    p = Path(ruta)
    nombre = re.sub(r"\.(prt|asm)(\.\d+)?$", "", p.name, flags=re.I)
    return f"{p.parent.as_posix()}/{Path(nombre).stem}"


def inventariar(carpeta: Path, nivel_pieza: int = 1, agrupar: str = "carpeta", documentacion: str | None = None) -> dict:
    """Inventario de una fuente: archivos por rol y piezas con su grado.

    ``agrupar="carpeta"``: la pieza es la carpeta de profundidad ``nivel_pieza`` (1 = primer subdirectorio); si el
    nombre lleva un código de pieza (``clave_pieza``), se agrupa por ese código dentro de la carpeta.
    ``agrupar="nombre"``: la pieza es carpeta + nombre sin extensión (muestras de Autodesk).
    ``documentacion``: nombres que se tratan como documentación y no como plano (ver ``analizar``).
    """
    carpeta = Path(carpeta)
    archivos = [analizar(p, carpeta, documentacion) for p in sorted(carpeta.rglob("*"))
                if p.is_file() and p.name not in ("fichas.json", "inventario.json")]
    piezas: dict[str, list[Archivo]] = {}
    for a in archivos:
        if agrupar == "nombre":
            if a.rol in ("documentacion", "otro"):
                continue
            piezas.setdefault(_clave_nombre(a.ruta), []).append(a)
            continue
        partes = a.ruta.split("/")
        base = "/".join(partes[:nivel_pieza]) if len(partes) > nivel_pieza else "(raíz)"
        k = clave_pieza(a.ruta)
        piezas.setdefault(f"{base}/{k}" if k else base, []).append(a)
    resumen_roles: dict[str, int] = {}
    for a in archivos:
        resumen_roles[a.rol] = resumen_roles.get(a.rol, 0) + 1
    salida_piezas = []
    for nombre, lista in sorted(piezas.items()):
        g, motivo = grado(lista)
        salida_piezas.append({"pieza": nombre, "grado": g, "motivo": motivo, "archivos": [a.ruta for a in lista]})
    grados: dict[str, int] = {}
    for p in salida_piezas:
        grados[p["grado"]] = grados.get(p["grado"], 0) + 1
    return {
        "carpeta": carpeta.name,
        "roles": resumen_roles,
        "grados": grados,
        "piezas": salida_piezas,
        "archivos": [asdict(a) for a in archivos],
    }
