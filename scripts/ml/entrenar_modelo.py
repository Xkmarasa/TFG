"""Entrena, evalúa y registra una versión del modelo de reconocimiento de elementos (V9, E-113).

El modelo es el de V9 (bosque aleatorio sobre los rasgos de cara de SyntheticGen --caras) con la confianza calibrada
(isotónica, validación agrupada por piezas, V11). Se entrena SOLO con datos propios. Las piezas reales (de terceros, con
las etiquetas «de plata» de su lectura) solo se usan para evaluar.

Cada versión deja:
  · el modelo: output/modelos/reconocimiento_<versión>.joblib (fuera de git) y sus metadatos (.json);
  · su ficha: experiments/ml_v9/modelos/reconocimiento_<versión>.md (datos con su huella SHA-256, procedencia y licencia,
    rasgos, cifras);
  · una fila en el registro de versiones: experiments/ml_v9/modelos/registro.{json,md}, para seguir su evolución.

Evaluación:
  1. por familias, con el protocolo de E-104 a E-109 (entrenado sin la familia que se evalúa), para comparar con antes;
  2. en piezas reales: el conjunto de referencia de antes y el nuevo, sin piezas repetidas (mismo nombre normalizado);
     la configuración de antes (genéricas + chapas) y el modelo final (todo lo propio) con la misma evaluación.

Uso:
  python scripts/ml/entrenar_modelo.py --version v0.1 --entreno <genericas.jsonl> <chapas.jsonl> --familias <sinteticos.jsonl>
      --reales <reales_ref1.jsonl> [...] --reales-nuevas <reales_nuevas1.jsonl> [...] [--licencia educativa] [--notas "…"]
"""
import argparse
import datetime
import hashlib
import json
import ntpath
import os
import re
import subprocess
import sys

import joblib
import numpy as np
import pandas as pd
from sklearn.calibration import CalibratedClassifierCV
from sklearn.model_selection import GroupKFold

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
import drawing_ai.ml.reconocimiento as R  # noqa: E402

DIR_MODELOS = os.path.join(RAIZ, "output", "modelos")
DIR_FICHAS = os.path.join(RAIZ, "experiments", "ml_v9", "modelos")


def huella(ruta):
    h = hashlib.sha256()
    with open(ruta, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def normal(nombre):
    """Nombre de pieza normalizado, para no contar dos veces la misma pieza que viene de dos fuentes (un STEP separado y
    la misma pieza dentro de un conjunto convertido)."""
    n = nombre.lower().replace("_dfaut", "").replace("_défaut", "")
    n = re.sub(r"^ext-", "", n)
    return re.sub(r"[^a-z0-9]", "", n)


def cargar_reales(rutas, fuente):
    df = R.cargar(rutas)
    df = df[df["etiqueta_lectura"].isin(R.CLASES)].copy()
    df["fuente"] = fuente
    df["nombre_normal"] = df["pieza"].map(normal)
    return df


def evaluar(modelo, df):
    pr = modelo.predict_proba(R.matriz(df))
    pred = modelo.classes_[pr.argmax(axis=1)]
    conf = pr.max(axis=1)
    y = df["etiqueta_lectura"].to_numpy(dtype=object)
    ok = pred == y
    m = R._metricas(y, pred)
    rev = next(x for x in R.revision(conf, ok) if x["umbral"] == 0.8)
    return {"caras": int(len(df)), "piezas": int(df["pieza"].nunique()), "exactitud": m["exactitud"],
            "f1_macro": m["f1_macro_clases_reales"], "ece": R.ece(conf, ok), "revisadas_08": rev["revisadas"],
            "errores_a_revision_08": rev["errores_detectados"],
            # F1 solo de las clases que hay en las piezas reales; las demás que el modelo predice son errores, y se cuentan
            "f1_por_clase": {c: round(v["f1-score"], 3) for c, v in m["por_clase"].items() if v["support"] > 0},
            "predichas_sin_verdad": {c: int(((pred == c) & (y != c)).sum()) for c, v in m["por_clase"].items() if v["support"] == 0}}


def calibrado(df):
    X, y, g = R.matriz(df), df["etiqueta"].to_numpy(dtype=object), df["pieza"].to_numpy(dtype=object)
    m = CalibratedClassifierCV(R.modelo(), method="isotonic", cv=list(GroupKFold(n_splits=5).split(X, y, g)))
    return m.fit(X, y), list(X.columns)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--version", required=True)
    ap.add_argument("--entreno", nargs="+", required=True)
    ap.add_argument("--familias", required=True)
    ap.add_argument("--reales", nargs="+", required=True)
    ap.add_argument("--reales-nuevas", nargs="*", default=[])
    ap.add_argument("--licencia", default="educativa")
    ap.add_argument("--notas", default="")
    a = ap.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")

    ent = R.cargar(a.entreno); ent = ent[ent["etiqueta"].isin(R.CLASES)]
    fam = R.cargar([a.familias]); fam = fam[fam["etiqueta"].isin(R.CLASES)]
    ref = cargar_reales(a.reales, "referencia")
    nuevas = cargar_reales(a.reales_nuevas, "conjuntos") if a.reales_nuevas else ref.iloc[0:0]
    nuevas = nuevas[~nuevas["nombre_normal"].isin(set(ref["nombre_normal"]))]   # sin las que ya estaban
    nuevas = nuevas[~nuevas.duplicated(subset=["nombre_normal", "cara"], keep="first")]
    # la misma pieza puede aparecer en varios conjuntos (p. ej., la misma arandela): una sola vez
    primera = nuevas.groupby("nombre_normal")["pieza"].first()
    nuevas = nuevas[nuevas["pieza"] == nuevas["nombre_normal"].map(primera)]
    todas = pd.concat([ref, nuevas])

    # 1. Por familias (protocolo de E-104 a E-109): entrenado con genéricas + chapas, cada familia fuera
    base = R.modelo().fit(R.matriz(ent), ent["etiqueta"].values)
    familias = {}
    for f in sorted(fam["familia"].unique()):
        s = fam[fam["familia"] == f]
        familias[f] = round(R._metricas(s["etiqueta"].values, base.predict(R.matriz(s)))["f1_macro_clases_reales"], 3)
    familias["media"] = round(float(np.mean(list(familias.values()))), 3)

    # 2. Piezas reales: configuración de antes (genéricas + chapas) y modelo final (todo lo propio)
    antes, _ = calibrado(ent)
    final_df = pd.concat([ent, fam])
    final, columnas = calibrado(final_df)
    reales = {}
    for nombre, m in (("generica_chapas", antes), ("final", final)):
        reales[nombre] = {"referencia": evaluar(m, ref), "conjuntos": evaluar(m, nuevas) if len(nuevas) else None,
                          "todas": evaluar(m, todas)}
        print(nombre, json.dumps(reales[nombre]["todas"], ensure_ascii=False))

    # Guardar
    os.makedirs(DIR_MODELOS, exist_ok=True); os.makedirs(DIR_FICHAS, exist_ok=True)
    try:
        commit = subprocess.run(["git", "rev-parse", "--short", "HEAD"], cwd=RAIZ, capture_output=True, text=True).stdout.strip()
    except Exception:
        commit = "?"
    datos = [{"archivo": os.path.relpath(r, RAIZ).replace("\\", "/"), "uso": uso, "filas": int(sum(1 for _ in open(r, encoding="utf-8"))),
              "sha256": huella(r)}
             for uso, rutas in (("entreno", a.entreno), ("entreno (familias)", [a.familias]), ("evaluación", a.reales),
                                ("evaluación (conjuntos)", a.reales_nuevas)) for r in rutas]
    meta = {
        "version": a.version, "fecha": datetime.datetime.now().isoformat(timespec="seconds"), "commit": commit,
        "modelo": "RandomForest (300 árboles, class_weight=balanced, min_samples_leaf=2) con calibración isotónica (GroupKFold 5 por piezas)",
        "clases": list(final.classes_), "rasgos": columnas,
        "entrenamiento": {"caras": int(len(final_df)), "piezas": int(final_df["pieza"].nunique()),
                          "por_clase": final_df["etiqueta"].value_counts().to_dict()},
        "licencia_inventor": a.licencia,
        "uso": "solo desarrollo interno (datos generados con la licencia educativa de Inventor); para el producto, regenerar los datos con la licencia comercial y volver a entrenar"
        if a.licencia == "educativa" else "producto",
        "datos": datos, "familias": familias, "reales": reales, "notas": a.notas,
    }
    ruta_modelo = os.path.join(DIR_MODELOS, f"reconocimiento_{a.version}.joblib")
    joblib.dump({"modelo": final, "meta": meta}, ruta_modelo, compress=3)
    json.dump(meta, open(os.path.join(DIR_MODELOS, f"reconocimiento_{a.version}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    # Ficha
    t = reales["final"]["todas"]; r0 = reales["final"]["referencia"]; rc = reales["final"]["conjuntos"]
    ga = reales["generica_chapas"]
    fams = [k for k in familias if k != "media"]
    md = [f"# Modelo de reconocimiento de elementos {a.version}", "",
          f"Generado por `scripts/ml/entrenar_modelo.py` el {meta['fecha'][:10]} (commit {commit}). Modelo guardado en "
          f"`output/modelos/reconocimiento_{a.version}.joblib` (fuera de git).", "",
          f"- **Modelo:** {meta['modelo']}.",
          f"- **Entrenamiento:** {meta['entrenamiento']['caras']} caras de {meta['entrenamiento']['piezas']} piezas propias "
          "(piezas genéricas, chapas y las cinco familias sintéticas).",
          f"- **Licencia de Inventor con que se generaron los datos:** {a.licencia}. **Uso:** {meta['uso']}.",
          f"- **Rasgos:** {len(columnas)} ({', '.join(columnas)}).", "",
          "## Datos", "", "| Archivo | Uso | Filas | SHA-256 |", "|---|---|---|---|"]
    md += [f"| `{d['archivo']}` | {d['uso']} | {d['filas']} | `{d['sha256'][:16]}…` |" for d in datos]
    md += ["", "## Evaluación", "",
           "**Por familias** (protocolo de E-104 a E-109: entrenado con genéricas + chapas, la familia fuera), F1 macro:", "",
           "| " + " | ".join(fams) + " | Media |", "|" + "---|" * (len(fams) + 1),
           "| " + " | ".join(f"{familias[f]:.2f}" for f in fams) + f" | {familias['media']:.2f} |", "",
           "**Piezas reales** (de terceros, solo evaluación; etiquetas de su lectura con reglas):", "",
           "| Modelo | Evaluación | Piezas | Caras | Exactitud | F1 macro | ECE | Revisadas (0,8) | Errores a revisión (0,8) |",
           "|---|---|---|---|---|---|---|---|---|"]
    for nombre, etiqueta in (("generica_chapas", "Genéricas + chapas (como E-109)"), ("final", f"{a.version} (todo lo propio)")):
        for ev in ("referencia", "conjuntos", "todas"):
            x = reales[nombre][ev]
            if x:
                md.append(f"| {etiqueta} | {ev} | {x['piezas']} | {x['caras']} | {x['exactitud']:.3f} | {x['f1_macro']:.2f} | "
                          f"{x['ece']:.3f} | {100 * x['revisadas_08']:.0f} % | {100 * x['errores_a_revision_08']:.0f} % |")
    md += ["", "F1 por clase del modelo final en todas las piezas reales: "
           + ", ".join(f"{c} {v:.2f}" for c, v in t["f1_por_clase"].items()) + "."
           + (" Clases que no hay en las piezas reales y el modelo predice por error: "
              + ", ".join(f"{c} ({n} caras)" for c, n in t["predichas_sin_verdad"].items()) + "." if t["predichas_sin_verdad"] else ""),
           "", "**Alcance.** Solo se pueden etiquetar las piezas que su lector reconoce por completo, que son las sencillas de cada "
           "familia (placas, casquillos, bridas y ejes). Las cifras en piezas reales no valen para piezas complejas, que siguen sin verdad.", ""]
    if a.notas:
        md += [f"**Notas.** {a.notas}", ""]
    open(os.path.join(DIR_FICHAS, f"reconocimiento_{a.version}.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")

    # Registro de versiones
    ruta_reg = os.path.join(DIR_FICHAS, "registro.json")
    registro = json.load(open(ruta_reg, encoding="utf-8")) if os.path.exists(ruta_reg) else []
    registro = [x for x in registro if x["version"] != a.version]
    registro.append({"version": a.version, "fecha": meta["fecha"][:10], "commit": commit, "licencia_inventor": a.licencia,
                     "caras_entreno": meta["entrenamiento"]["caras"], "familias_media": familias["media"],
                     "reales_piezas": t["piezas"], "reales_exactitud": t["exactitud"], "reales_ece": t["ece"],
                     "reales_revisadas_08": t["revisadas_08"], "notas": a.notas})
    json.dump(registro, open(ruta_reg, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    lineas = ["# Registro de versiones del modelo de reconocimiento de elementos", "",
              "Una fila por versión (`scripts/ml/entrenar_modelo.py`); la ficha de cada una está al lado.", "",
              "| Versión | Fecha | Commit | Licencia de Inventor | Caras de entreno | Familias (media F1) | Piezas reales | Exactitud | ECE | Revisadas (0,8) | Notas |",
              "|---|---|---|---|---|---|---|---|---|---|---|"]
    lineas += [f"| [{x['version']}](reconocimiento_{x['version']}.md) | {x['fecha']} | {x['commit']} | {x['licencia_inventor']} | {x['caras_entreno']} | "
               f"{x['familias_media']:.2f} | {x['reales_piezas']} | {x['reales_exactitud']:.3f} | {x['reales_ece']:.3f} | "
               f"{100 * x['reales_revisadas_08']:.0f} % | {x['notas']} |" for x in registro]
    open(os.path.join(DIR_FICHAS, "registro.md"), "w", encoding="utf-8", newline="\n").write("\n".join(lineas) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
