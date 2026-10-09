"""Informe del revisor automático de planos (V8, E-073). Comando del producto.

Primero se revisan los planos con el generador (código propio):
  SyntheticGen --revisar <carpeta de planos .idw> <carpeta de revisiones>
y después:
  python scripts/revision/informe_revision.py <carpeta de revisiones> [--perfil <perfil.json>] [--salida <carpeta>]

Con --perfil (el que aprende scripts/estilo/aprender_perfil.py de los planos de la empresa) señala también lo que se
aparta de su estilo. Escribe un HTML y un JSON por plano y un índice.
"""
import argparse
import glob
import html
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.revision.revisar import CSS, a_html, informe  # noqa: E402


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("revisiones")
    ap.add_argument("--perfil")
    ap.add_argument("--salida")
    a = ap.parse_args()
    salida = a.salida or os.path.join(a.revisiones, "informes")
    os.makedirs(salida, exist_ok=True)
    perfil = json.load(open(a.perfil, encoding="utf-8")) if a.perfil else None
    filas = []
    for f in sorted(glob.glob(os.path.join(a.revisiones, "*.revision.json"))):
        inf = informe(json.load(open(f, encoding="utf-8")), perfil)
        base = os.path.join(salida, inf["plano"])
        open(base + ".html", "w", encoding="utf-8", newline="\n").write(a_html(inf))
        with open(base + ".json", "w", encoding="utf-8", newline="\n") as fh:
            json.dump(inf, fh, ensure_ascii=False, indent=1)
        filas.append(inf)
    e = lambda v: html.escape(str(v))
    indice = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
              f"<title>Revisión de planos</title><style>{CSS} table{{border-collapse:collapse;width:100%}}td,th{{padding:6px;border-bottom:1px solid #dde}}</style></head><body><main>",
              f"<h1>Revisión de {len(filas)} planos</h1><table><tr><th>Plano</th><th>Nota</th><th>Errores y cotas que faltan</th><th>Estilo</th><th>Cajetín</th><th>Avisos</th></tr>"]
    for inf in filas:
        r = inf["resumen"]
        indice.append(f"<tr><td><a href='{e(inf['plano'])}.html'>{e(inf['plano'])}</a></td><td>{e(r['nota'])}</td>"
                      f"<td>{r['graves']}</td><td>{r['estilo']}</td><td>{r.get('cajetin', 0)}</td><td>{r['avisos']}</td></tr>")
    indice.append("</table></main></body></html>")
    open(os.path.join(salida, "index.html"), "w", encoding="utf-8", newline="\n").write("".join(indice))
    revisar = sum(1 for x in filas if x["resumen"]["nota"].startswith("Revisar"))
    print(f"{len(filas)} informes de revisión en {salida}: {revisar} planos a revisar")
    return 0


if __name__ == "__main__":
    sys.exit(main())
