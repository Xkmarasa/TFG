"""Validador C — evaluación humana CIEGA (docs/VALIDACION_TRES_NIVELES.md §4.5, fase V4).

Dos órdenes:

  preparar <carpeta_A> <carpeta_B> <salida> [n_casos] [semilla]
      Elige n casos presentes en las dos carpetas (estratificados por familia), copia los dos PDF de cada caso con
      nombres anónimos «X» e «Y» en orden aleatorio, guarda la CLAVE en un fichero aparte (no se entrega al evaluador)
      y crea la hoja de evaluación (Excel) con las preguntas del protocolo:
        · preferencia (X / Y / empate);
        · correcciones de cada plano: + añadir cota, − eliminar, ↔ mover, ↻ cambiar de vista, ✎ modificar anotación;
        · ¿fabricarías con este plano? (sí / con cambios / no).

  analizar <salida> <hoja_1.xlsx> [<hoja_2.xlsx> ...]
      Lee las hojas rellenadas por cada evaluador, deshace el anonimato con la clave y calcula: preferencia por versión,
      correcciones medias por plano (Human Correction Rate) y por tipo, aceptación, y acuerdo entre evaluadores con
      α de Krippendorff (nominal para la preferencia, ordinal para «fabricarías»).

A y B pueden ser dos versiones del generador (hoy: v0.9 frente a v1.0) o «plano humano» frente a «plano IA» cuando
existan referencias.
"""
from __future__ import annotations

import csv
import random
import shutil
import sys
from collections import defaultdict
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.worksheet.datavalidation import DataValidation

TIPOS = [("añadir", "+"), ("eliminar", "−"), ("mover", "↔"), ("cambiar_vista", "↻"), ("modificar", "✎")]
FABRICAR = ["sí", "con cambios", "no"]


def _casos(a: Path, b: Path) -> dict[str, tuple[Path, Path]]:
    pa = {p.stem: p for p in a.glob("*/*/*.pdf") if "OldVersions" not in p.parts and p.stem == p.parent.name}
    pb = {p.stem: p for p in b.glob("*/*/*.pdf") if "OldVersions" not in p.parts and p.stem == p.parent.name}
    return {k: (pa[k], pb[k]) for k in sorted(set(pa) & set(pb))}


def preparar(a: Path, b: Path, salida: Path, n: int = 12, semilla: int = 2026):
    rnd = random.Random(semilla)
    casos = _casos(a, b)
    por_familia = defaultdict(list)
    for k in casos:
        por_familia[k.split("-")[0]].append(k)
    elegidos, fams = [], sorted(por_familia)
    while len(elegidos) < min(n, len(casos)):
        for f in fams:
            libres = [k for k in por_familia[f] if k not in elegidos]
            if libres and len(elegidos) < n:
                elegidos.append(rnd.choice(libres))
    (salida / "planos").mkdir(parents=True, exist_ok=True)
    clave = []
    for i, k in enumerate(sorted(elegidos), 1):
        caso = f"C{i:02d}"
        orden = [("A", casos[k][0]), ("B", casos[k][1])]
        rnd.shuffle(orden)
        for etiqueta, (version, pdf) in zip("XY", orden):
            shutil.copy(pdf, salida / "planos" / f"{caso}_{etiqueta}.pdf")
            clave.append({"caso": caso, "plano": k, "etiqueta": etiqueta, "version": version, "origen": str(pdf)})
    with open(salida / "CLAVE_no_entregar.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(clave[0]), delimiter=";"); w.writeheader(); w.writerows(clave)

    wb = Workbook(); ws = wb.active; ws.title = "Evaluación"
    cab = ["caso", "preferido (X/Y/empate)"]
    for e in "XY":
        cab += [f"{e} {s} {t}" for t, s in TIPOS] + [f"{e} ¿fabricarías?", f"{e} comentarios"]
    ws.append(cab)
    for i in range(1, len(elegidos) + 1):
        ws.append([f"C{i:02d}"] + [None] * (len(cab) - 1))
    dv1 = DataValidation(type="list", formula1='"X,Y,empate"', allow_blank=True); ws.add_data_validation(dv1); dv1.add(f"B2:B{len(elegidos) + 1}")
    dv2 = DataValidation(type="list", formula1='"' + ",".join(FABRICAR) + '"', allow_blank=True); ws.add_data_validation(dv2)
    for col in [c for c, h in enumerate(cab, 1) if "fabricarías" in h]:
        letra = ws.cell(row=1, column=col).column_letter; dv2.add(f"{letra}2:{letra}{len(elegidos) + 1}")
    ins = wb.create_sheet("Instrucciones")
    for linea in [
        "Evaluación a ciegas de planos de fabricación (TFG, UPV).",
        "Cada caso tiene dos planos de la MISMA pieza: CXX_X.pdf y CXX_Y.pdf. No se indica cómo se ha hecho cada uno.",
        "1) Elige el plano que preferirías para fabricar la pieza (o «empate»).",
        "2) Para cada plano, anota cuántas correcciones harías de cada tipo: + añadir cota, − eliminar cota, ↔ mover cota, ↻ cambiar de vista, ✎ modificar anotación.",
        "3) Indica si fabricarías con ese plano: sí / con cambios / no. Añade comentarios si quieres.",
        "Responde de forma independiente, sin consultar a otros evaluadores. Gracias.",
    ]:
        ins.append([linea])
    wb.save(salida / "hoja_evaluacion.xlsx")
    print(f"{len(elegidos)} casos preparados en {salida} (clave aparte en CLAVE_no_entregar.csv)")


def alfa_krippendorff(unidades: list[list], ordinal: bool = False) -> float:
    """α de Krippendorff para datos nominales u ordinales (valores ordenados en FABRICAR) con faltantes.
    unidades: una lista por unidad con los valores de cada evaluador (None = sin respuesta)."""
    valores = [[v for v in u if v is not None] for u in unidades]
    valores = [u for u in valores if len(u) >= 2]
    if not valores:
        return float("nan")
    cats = sorted({v for u in valores for v in u}, key=lambda v: FABRICAR.index(v) if ordinal and v in FABRICAR else str(v))
    o = defaultdict(float)
    for u in valores:
        m = len(u)
        for i, c in enumerate(u):
            for j, k in enumerate(u):
                if i != j:
                    o[(c, k)] += 1 / (m - 1)
    n_c = {c: sum(o[(c, k)] for k in cats) for c in cats}; n = sum(n_c.values())

    def delta(c, k):
        if c == k:
            return 0.0
        if not ordinal:
            return 1.0
        a, b = sorted((cats.index(c), cats.index(k)))
        s = sum(n_c[cats[g]] for g in range(a, b + 1)) - (n_c[cats[a]] + n_c[cats[b]]) / 2
        return s * s

    do = sum(o[(c, k)] * delta(c, k) for c in cats for k in cats)
    de = sum(n_c[c] * n_c[k] * delta(c, k) for c in cats for k in cats) / (n - 1)
    return 1.0 if de == 0 else 1 - do / de


def analizar(salida: Path, hojas: list[Path]):
    clave = {(r["caso"], r["etiqueta"]): r["version"] for r in csv.DictReader(open(salida / "CLAVE_no_entregar.csv", encoding="utf-8"), delimiter=";")}
    pref, fab = defaultdict(list), defaultdict(list)
    correc = defaultdict(lambda: defaultdict(float)); n_planos = defaultdict(int); acepta = defaultdict(list)
    for h in hojas:
        ws = load_workbook(h, data_only=True)["Evaluación"]
        cab = [c.value for c in ws[1]]
        for fila in ws.iter_rows(min_row=2, values_only=True):
            r = dict(zip(cab, fila)); caso = r["caso"]
            if not caso:
                continue
            p = r["preferido (X/Y/empate)"]
            pref[caso].append(clave.get((caso, p), "empate") if p in ("X", "Y") else ("empate" if p == "empate" else None))
            for e in "XY":
                v = clave[(caso, e)]
                total = sum(float(r.get(f"{e} {s} {t}") or 0) for t, s in TIPOS)
                n_planos[v] += 1; correc[v]["total"] += total
                for t, s in TIPOS:
                    correc[v][t] += float(r.get(f"{e} {s} {t}") or 0)
                f = r.get(f"{e} ¿fabricarías?")
                fab[(caso, v)].append(f); acepta[v].append(f)
    L = ["# Evaluación humana a ciegas — resultados", "", f"Evaluadores: {len(hojas)} · casos: {len(pref)}", "",
         "| Versión | Preferida (veces) | Correcciones por plano | Fabricaría «sí» |", "|---|---|---|---|"]
    todas = [v for vs in pref.values() for v in vs if v]
    for v in sorted(n_planos):
        si = sum(1 for x in acepta[v] if x == "sí"); resp = sum(1 for x in acepta[v] if x)
        L.append(f"| {v} | {todas.count(v)} | {correc[v]['total'] / max(n_planos[v], 1):.2f} | {si}/{resp} |")
    L += ["", f"Empates: {todas.count('empate')}", "", "Correcciones por tipo (media por plano):", ""]
    for v in sorted(n_planos):
        L.append(f"- {v}: " + ", ".join(f"{t} {correc[v][t] / max(n_planos[v], 1):.2f}" for t, _ in TIPOS))
    a_pref = alfa_krippendorff(list(pref.values())); a_fab = alfa_krippendorff(list(fab.values()), ordinal=True)
    L += ["", f"α de Krippendorff — preferencia (nominal): {a_pref:.3f} · fabricaría (ordinal): {a_fab:.3f}",
          "Interpretación habitual: ≥ 0,80 fiable; 0,67–0,80 conclusiones tentativas; < 0,67 no fiable."]
    (salida / "resultados.md").write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    if sys.argv[1] == "preparar":
        preparar(Path(sys.argv[2]), Path(sys.argv[3]), Path(sys.argv[4]), int(sys.argv[5]) if len(sys.argv) > 5 else 12, int(sys.argv[6]) if len(sys.argv) > 6 else 2026)
    else:
        analizar(Path(sys.argv[2]), [Path(x) for x in sys.argv[3:]])
