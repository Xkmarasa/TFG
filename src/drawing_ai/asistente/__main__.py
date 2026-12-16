"""Uso:
  python -m drawing_ai.asistente <pieza.json> [--cota ID] [--pregunta "..."] [--modelo NOMBRE] [--json]

Genera el informe de justificación de la pieza y se lo explica el modelo local (Ollama, por defecto Qwen3.5-2B).
"""
import argparse
import json
import os
import sys

from drawing_ai.informes.justificacion import informe

from .explicar import MODELO, URL, ErrorAsistente, explicar

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CATALOGO = os.path.join(RAIZ, "docs", "normativa", "catalogo_reglas.json")


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(prog="python -m drawing_ai.asistente")
    ap.add_argument("pieza", help="pieza.json del plano")
    ap.add_argument("--cota", help="Id de la cota que se quiere explicar")
    ap.add_argument("--pregunta", help="pregunta libre sobre el plano")
    ap.add_argument("--modelo", default=MODELO)
    ap.add_argument("--url", default=URL)
    ap.add_argument("--catalogo", default=CATALOGO if os.path.exists(CATALOGO) else None)
    ap.add_argument("--json", action="store_true", help="salida en JSON")
    a = ap.parse_args(argv)
    pieza = json.load(open(a.pieza, encoding="utf-8"))
    catalogo = json.load(open(a.catalogo, encoding="utf-8")) if a.catalogo else None
    try:
        r = explicar(informe(pieza, catalogo), a.pregunta, a.cota, modelo=a.modelo, url=a.url)
    except (ErrorAsistente, ValueError) as e:
        print(f"Error: {e}", file=sys.stderr)
        return 1
    if a.json:
        print(json.dumps(r, ensure_ascii=False, indent=1))
    else:
        print(r["respuesta"])
        for x in r["avisos"]:
            print(f"  [comprobar] {x}")
        print(f"\n({r['modelo']}, {r['segundos']} s)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
