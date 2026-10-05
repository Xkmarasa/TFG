"""Valida los metadatos (y enlaces, si existen) de cada caso de benchmark/references contra sus JSON Schema.

Uso: .venv\Scripts\python scripts\validacion\validar_benchmark.py
"""
import json
import sys
from pathlib import Path

from jsonschema import Draft202012Validator

RAIZ = Path(__file__).resolve().parents[2] / "benchmark"


def main():
    meta = Draft202012Validator(json.loads((RAIZ / "schemas" / "metadata.schema.json").read_text(encoding="utf-8")))
    links = Draft202012Validator(json.loads((RAIZ / "schemas" / "links.schema.json").read_text(encoding="utf-8")))
    casos, errores = 0, 0
    niveles = {}
    for caso in sorted(p for p in (RAIZ / "references").glob("*/*") if p.is_dir()):
        casos += 1
        m = caso / "metadata.json"
        if not m.exists():
            print(f"✗ {caso.name}: falta metadata.json"); errores += 1; continue
        d = json.loads(m.read_text(encoding="utf-8"))
        for e in meta.iter_errors(d):
            print(f"✗ {caso.name}/metadata.json: {e.message}"); errores += 1
        if d.get("id") != caso.name:
            print(f"✗ {caso.name}: el id del metadata ({d.get('id')}) no coincide con la carpeta"); errores += 1
        niveles[d.get("tier")] = niveles.get(d.get("tier"), 0) + 1
        l = caso / "links.json"
        if l.exists():
            for e in links.iter_errors(json.loads(l.read_text(encoding="utf-8"))):
                print(f"✗ {caso.name}/links.json: {e.message}"); errores += 1
        elif d.get("has_2d_native"):
            print(f"· {caso.name}: sin links.json (enlace cota↔feature pendiente de etiquetar)")
    print(f"{casos} casos · niveles {niveles} · {errores} errores")
    return 1 if errores else 0


if __name__ == "__main__":
    sys.exit(main())
