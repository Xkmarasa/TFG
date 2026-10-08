"""Resumen de los planos hechos a partir de piezas de terceros leídas (SyntheticGen --plano-eje / --plano-casquillo /
--plano-placa, E-051, E-052 y E-056): por pieza, qué ha dado cada familia y cuál es el mejor resultado.

Uso:  python scripts/lectura/resumen_externos.py <carpeta_salida> <salida.md> [atribución]
"""
import glob
import json
import os
import sys

ORDEN = {"ok": 0, "incompleto": 1, "error": 2, "no_leida": 3}


def describe(a):
    p = a.get("parametros") or {}
    if "Tramos" in p:
        return " · ".join(f"Ø{t['D']:g}×{t['L']:g}" for t in p["Tramos"]) + (" · chavetero" if p.get("Chavetero") else "")
    if "De" in p:
        s = f"Ø{p['De']:g}/Ø{p['Di']:g}×{p['L']:g}"
        if p.get("Dv"):
            s += f" · valona Ø{p['Dv']:g}×{p['Tv']:g}"
        if p.get("DEngrase"):
            s += f" · taladro radial Ø{p['DEngrase']:g}"
        return s
    if "Nx" in p:
        s = f"{p['L']:g}×{p['W']:g}×{p['T']:g} · rejilla {p['Nx']}×2 Ø{p['DTaladro']:g}" + (f" {p['Rosca']}" if p.get("Rosca") else "")
        if p.get("DCentral"):
            s += f" · central Ø{p['DCentral']:g}"
        if p.get("CajeraL"):
            s += f" · cajera {p['CajeraL']:g}×{p['CajeraW']:g}×{p['CajeraProf']:g}"
        if p.get("RadioEsquina"):
            s += f" · R{p['RadioEsquina']:g} en esquinas"
        return s
    nore = (a.get("lectura") or {}).get("no_reconocido") or []
    return f"no leída: {nore[-1]}" if nore else "—"


def main():
    raiz, salida = sys.argv[1], sys.argv[2]
    atribucion = sys.argv[3] if len(sys.argv) > 3 else ""
    por_pieza = {}
    for f in sorted(glob.glob(os.path.join(raiz, "*", "*", "pieza.json"))):
        a = json.load(open(f, encoding="utf-8"))
        fam = os.path.basename(os.path.dirname(os.path.dirname(f)))
        por_pieza.setdefault(os.path.basename(a.get("origen", a["id"])), {})[fam] = a
    filas, mejor_estado = [], {}
    for pieza, fams in sorted(por_pieza.items()):
        fam, a = min(fams.items(), key=lambda kv: ORDEN.get(kv[1].get("estado"), 9))
        estado = a.get("estado", "?")
        mejor_estado[estado] = mejor_estado.get(estado, 0) + 1
        lec = a.get("lectura") or {}
        sin_validar = [i["Id"] for i in a.get("intenciones", []) if i.get("Estado") != "Validada"]
        otras = "; ".join(f"{k}: {v.get('estado')}" for k, v in fams.items() if k != fam)
        nore = lec.get("no_reconocido") or ([a["error"]] if a.get("error") else [])
        filas.append(f"| {pieza} | {fam} | {estado} | {describe(a)} | {len(nore)} | "
                     f"{(a.get('qa_3ddescomposer') or {}).get('Puntuacion', '—')} | {', '.join(sin_validar) or '—'} | {otras or '—'} |")
    md = ["# Planos de piezas de terceros leídas (E-051, E-052, E-056)", "",
          "Generado por `scripts/lectura/resumen_externos.py` con las salidas de `SyntheticGen --plano-<familia>`. "
          "Para cada pieza, el mejor resultado entre las familias probadas. Mejor resultado por pieza: " +
          ", ".join(f"{k} {v}" for k, v in sorted(mejor_estado.items())) + ".", ""]
    if atribucion:
        md += [atribucion, ""]
    md += ["| Pieza | Familia | Estado | Parámetros leídos (mm) | No reconocidos | QA | Intenciones sin validar | Otras familias |",
           "|---|---|---|---|---|---|---|---|"] + filas
    md += ["", "«incompleto»: el plano se hizo, pero la pieza tiene elementos que la familia no cubre (los lista pieza.json y el "
           "informe de justificación) y que el plano no acota. «no_leida»: la pieza no es de la familia. Una intención sin "
           "validar es una cota que el plano no tiene o cuyo valor medido no coincide con el leído: queda para revisar."]
    open(salida, "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
