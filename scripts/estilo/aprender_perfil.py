"""Aprende el perfil de estilo de una empresa (V6) a partir de sus planos. Comando del producto.

Primero se extraen las evidencias de estilo de los planos con el generador (código propio, E-069):
  SyntheticGen --estilo <carpeta de planos .idw> <carpeta de evidencias>
y después:
  python scripts/estilo/aprender_perfil.py <carpeta de evidencias> <perfil.json> [--nombre "Empresa"] [--base <perfil.json>]

Escribe el perfil (para `SyntheticGen --perfil` o el campo «Perfil» del complemento) y, junto a él,
<perfil>.confianza.json con la confianza de cada parámetro: lo que no tiene evidencias se queda con el valor de la base
y confianza baja, y conviene revisarlo con la empresa.
"""
import argparse
import glob
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.estilo.aprender import aprender  # noqa: E402


def evidencias(carpeta: str) -> list[dict]:
    """Evidencias de estilo de una carpeta: <plano>.huella.json (--estilo con carpeta de salida) o estilo.json (sin ella)."""
    rutas = sorted(set(glob.glob(os.path.join(carpeta, "**", "*.huella.json"), recursive=True))
                   | set(glob.glob(os.path.join(carpeta, "**", "estilo.json"), recursive=True)))
    return [json.load(open(r, encoding="utf-8")) for r in rutas]


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")   # la consola de Windows no siempre es UTF-8
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("evidencias")
    ap.add_argument("perfil")
    ap.add_argument("--nombre", default="Perfil aprendido")
    ap.add_argument("--base", help="perfil de partida para lo que no tenga evidencias (por defecto, el de SyntheticGen 1.0)")
    a = ap.parse_args()
    hs = [h for h in evidencias(a.evidencias) if h.get("estilo")]
    if not hs:
        print(f"No hay evidencias de estilo en {a.evidencias} (genéralas con SyntheticGen --estilo).", file=sys.stderr)
        return 1
    base = json.load(open(a.base, encoding="utf-8")) if a.base else None
    r = aprender(hs, a.nombre, base)
    with open(a.perfil, "w", encoding="utf-8", newline="\n") as f:
        json.dump(r["perfil"], f, ensure_ascii=False, indent=2)
    with open(os.path.splitext(a.perfil)[0] + ".confianza.json", "w", encoding="utf-8", newline="\n") as f:
        json.dump({"planos": r["planos"], "confianza": r["confianza"]}, f, ensure_ascii=False, indent=2)
    print(f"Perfil «{a.nombre}» aprendido de {r['planos']} planos → {a.perfil}")
    for k, v in r["confianza"].items():
        print(f"  {k}: {v}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
