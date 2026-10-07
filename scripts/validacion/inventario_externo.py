"""Inventario de las referencias externas de dataset/externo: qué archivos hay, para qué sirve cada uno y qué
grado tiene cada pieza (GOLD-A, GOLD-B, MBD-PMI, SOLO-PLANO, SOLO-3D).

Uso:  python scripts/validacion/inventario_externo.py [fuente ...]      (sin argumentos: todas)
Salida: dataset/externo/<fuente>/inventario.json  y  experiments/referencias_externas/inventario.md

Qué tipos de archivo buscar y por qué: dataset/externo/README.md, «Qué buscar».
"""
import json
import os
import sys
from collections import Counter
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "src"))
from drawing_ai.validation.inventario_externo import GRADOS, ROLES, inventariar  # noqa: E402

EXT = RAIZ / "dataset" / "externo"
OUT = RAIZ / "experiments" / "referencias_externas"

# Cómo se identifica una pieza en cada fuente
FUENTES = {
    "leister": {"nivel_pieza": 1},
    "traceparts": {"nivel_pieza": 1},
    # _fsi: índice de requisitos (tabla); _elem_ids: la misma lámina con identificadores; suppl, atc_all: anexos
    "nist": {"nivel_pieza": 1, "documentacion": r"_fsi|_elem_ids|suppl_elem|atc_all"},
    "preciousplastic": {"nivel_pieza": 1},   # dentro de cada máquina, por código de pieza (SHRPRO-V1 1100.01…)
    "modelmania": {"nivel_pieza": 1},        # un año = una pieza
    "autodesk": {"agrupar": "nombre"},       # pieza.ipt + pieza.idw + pieza.dwg en la misma carpeta
}


def main(nombres):
    OUT.mkdir(parents=True, exist_ok=True)
    filas, detalle = [], []
    for nombre in nombres:
        carpeta = EXT / nombre
        if not carpeta.is_dir():
            print(f"{nombre}: no existe {carpeta}")
            continue
        inv = inventariar(carpeta, **FUENTES.get(nombre, {}))
        (carpeta / "inventario.json").write_text(json.dumps(inv, ensure_ascii=False, indent=1), encoding="utf-8")
        tam = sum(a["bytes"] for a in inv["archivos"])
        filas.append((nombre, len(inv["archivos"]), tam, inv["roles"], inv["grados"]))
        clases = Counter(a["info"].get("clase") for a in inv["archivos"] if a["tipo"] == ".pdf")
        unidades = Counter(a["info"].get("unidad") for a in inv["archivos"] if a["rol"] == "3d_neutro")
        pmi = sum(1 for a in inv["archivos"] if a["info"].get("pmi_semantica", 0) > 0)
        detalle.append((nombre, clases, unidades, pmi,
                        [p for p in inv["piezas"] if p["grado"] in ("GOLD-A", "GOLD-B", "MBD-PMI")]))
        print(f"{nombre}: {len(inv['archivos'])} archivos, {tam / 1e6:.0f} MB, grados {inv['grados']}")

    md = ["# Inventario de referencias externas", "",
          "Generado por `scripts/validacion/inventario_externo.py`. Los archivos de terceros no se publican; aquí solo hay recuentos y nombres.", "",
          "| Fuente | Archivos | MB | Papeles | Piezas por grado |", "|---|---|---|---|---|"]
    for n, k, tam, roles, grados in filas:
        md.append(f"| {n} | {k} | {tam / 1e6:.0f} | " + ", ".join(f"{r} {c}" for r, c in sorted(roles.items()))
                  + " | " + ", ".join(f"{g} {c}" for g, c in sorted(grados.items())) + " |")
    md += ["", "## Grados", ""] + [f"- **{g}:** {d}" for g, d in GRADOS.items()]
    md += ["", "## Papeles de los archivos", ""] + [f"- **{r}:** {d}" for r, d in ROLES.items()]
    for n, clases, unidades, pmi, utiles in detalle:
        md += ["", f"## {n}", "",
               "- PDF por clase: " + (", ".join(f"{c} {k}" for c, k in clases.most_common()) or "—"),
               "- Unidades de los STEP: " + (", ".join(f"{u} {k}" for u, k in unidades.most_common()) or "—"),
               f"- STEP con PMI semántica: {pmi}",
               f"- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): {len(utiles)}"]
        for p in utiles[:60]:
            md.append(f"  - `{p['pieza']}` — {p['grado']}: {p['motivo']}")
        if len(utiles) > 60:
            md.append(f"  - … y {len(utiles) - 60} más (ver `inventario.json`)")
    (OUT / "inventario.md").write_text("\n".join(md) + "\n", encoding="utf-8")
    print("informe:", OUT / "inventario.md")


if __name__ == "__main__":
    main(sys.argv[1:] or [d for d in FUENTES if (EXT / d).is_dir()])
