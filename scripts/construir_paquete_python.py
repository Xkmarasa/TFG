"""Monta la parte Python del producto (paso 6 de docs/AUDITORIA_PROPIEDAD.md) en <destino> (por defecto dist/producto/python).

Entra solo lo que usa el producto, con la misma estructura de carpetas que el repositorio, de modo que el complemento lo
encuentra igual («Repositorio» en SyntheticGen.AddIn.json apunta a esa carpeta):
  · informe de justificación (V2): drawing_ai.informes + scripts/informes/informe_justificacion.py + catálogo de reglas;
  · aprendizaje del estilo (V6): drawing_ai.estilo + scripts/estilo/aprender_perfil.py;
  · reconocimiento de elementos (V9), para entrenarlo y evaluarlo con datos propios: drawing_ai.ml.reconocimiento;
  · revisor de planos (V8): drawing_ai.revision + scripts/revision/informe_revision.py, y la hoja de validación
    con planos de la empresa (E-085): scripts/revision/validar_revisor.py.
No entran la validación del TFG (drawing_ai.validation, scripts de validación y verificación, PyMuPDF), los modelos de la
fase 6, los datos de terceros (dataset/externo) ni ningún resultado.

Comprueba después que ningún archivo importa algo de fuera del paquete o de la investigación, que no nombra datos de
terceros y que todos los módulos se importan en un intérprete aislado. Uso: python scripts/construir_paquete_python.py [<destino>]
"""
import os
import re
import shutil
import subprocess
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ARCHIVOS = [
    "src/drawing_ai/__init__.py",
    "src/drawing_ai/informes/__init__.py",
    "src/drawing_ai/informes/justificacion.py",
    "src/drawing_ai/estilo/__init__.py",
    "src/drawing_ai/estilo/aprender.py",
    "src/drawing_ai/ml/__init__.py",
    "src/drawing_ai/ml/reconocimiento.py",
    "scripts/informes/informe_justificacion.py",
    "scripts/estilo/aprender_perfil.py",
    "src/drawing_ai/revision/__init__.py",
    "src/drawing_ai/revision/revisar.py",
    "scripts/revision/informe_revision.py",
    "src/drawing_ai/revision/validacion.py",          # hoja de validación con planos de la empresa (E-085)
    "scripts/revision/validar_revisor.py",
    "docs/normativa/catalogo_reglas.json",
]
# Dependencias de terceros del producto: todas con licencia permisiva (BSD-3: numpy, pandas, scikit-learn y joblib). El informe y el
# aprendizaje del estilo solo usan la biblioteca estándar; estas solo hacen falta para el reconocimiento de elementos.
DEPENDENCIAS = {"numpy": "numpy", "pandas": "pandas", "sklearn": "scikit-learn", "joblib": "joblib"}   # joblib (BSD-3), para guardar y cargar modelos (E-113); ya viene con scikit-learn
PROHIBIDO = [
    (re.compile(r"^\s*(import|from)\s+(fitz|pymupdf)\b", re.M), "PyMuPDF (AGPL)"),
    (re.compile(r"^\s*(import|from)\s+drawing_ai\.validation\b", re.M), "validación del TFG"),
    (re.compile(r"dataset[/\\]externo"), "datos de terceros"),
    (re.compile(r"3DDescomposer"), "referencias al proyecto previo"),   # el nombre del campo «qa_3ddescomposer» de los
                                                                          # planos de investigación es solo un dato
]


def version(paquete: str) -> str:
    lock = os.path.join(RAIZ, "requirements-lock.txt")
    if os.path.exists(lock):
        for linea in open(lock, encoding="utf-8"):
            if linea.lower().startswith(paquete.lower() + "=="):
                return linea.strip()
    return paquete


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    destino = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(RAIZ, "dist", "producto", "python"))
    if os.path.isdir(destino):
        shutil.rmtree(destino)
    for rel in ARCHIVOS:
        os.makedirs(os.path.dirname(os.path.join(destino, rel)), exist_ok=True)
        shutil.copy2(os.path.join(RAIZ, rel), os.path.join(destino, rel))
    with open(os.path.join(destino, "requisitos.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# Solo para el reconocimiento de elementos (V9); el informe y el estilo usan la biblioteca estándar.\n")
        f.write("\n".join(version(p) for p in DEPENDENCIAS.values()) + "\n")

    fallos = []
    modulos = []
    for rel in ARCHIVOS:
        if not rel.endswith(".py"):
            continue
        texto = open(os.path.join(destino, rel), encoding="utf-8").read()
        for patron, que in PROHIBIDO:
            if patron.search(texto):
                fallos.append(f"{rel}: {que}")
        for m in re.finditer(r"^\s*(?:import|from)\s+([a-zA-Z_][\w]*)", texto, re.M):
            raiz = m.group(1)
            if raiz not in sys.stdlib_module_names and raiz not in DEPENDENCIAS and raiz not in ("drawing_ai", "__future__"):
                fallos.append(f"{rel}: importa «{raiz}», que no es del paquete ni una dependencia declarada")
        if rel.startswith("src/"):
            modulos.append(rel[4:-3].replace("/", ".").removesuffix(".__init__"))
    # Importación en un intérprete aislado (-I: sin el directorio actual ni variables de entorno), solo con el paquete.
    codigo = "import sys; sys.path.insert(0, sys.argv[1]); " + "; ".join(f"import {m}" for m in modulos)
    r = subprocess.run([sys.executable, "-I", "-B", "-c", codigo, os.path.join(destino, "src")], capture_output=True, text=True)
    if r.returncode != 0:
        fallos.append("importación: " + r.stderr.strip().splitlines()[-1])
    if fallos:
        print("El paquete Python del producto NO es válido:\n  " + "\n  ".join(fallos), file=sys.stderr)
        return 1
    print(f"Paquete Python del producto en {destino}: {len(ARCHIVOS)} archivos, {len(modulos)} módulos importables; "
          f"dependencias: {', '.join(DEPENDENCIAS.values())}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
