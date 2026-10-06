"""Tablas de aprendizaje a partir del dataset sintético (pieza.json).

Dos tablas:

* ``tabla_intenciones``: una fila por intención de acotación (DrawingIntent) con rasgos GEOMÉTRICOS y de contexto
  (clase geométrica del elemento, magnitud relativa, familia, escala…) y las etiquetas de las decisiones que el plan
  quiere aprender: tipo de cota (Modelo 2), vista (Modelo 3), importancia (Modelo 4) y lado de colocación.
  No se usan como rasgos ni el texto de la regla ni el identificador: el modelo no debe poder copiar la regla.

* ``tabla_necesidad`` (placas): Modelo 1, «¿esta medida necesita cota?». Para cada placa se enumeran TODAS las
  distancias candidatas entre posiciones notables en X y en Y (cantos, columnas o filas de taladros, centro, cantos de
  la cajera) y se etiqueta como positiva la que el plano acota. Reproduce el desbalance real del problema (pocas cotas
  frente a muchas medidas posibles).

Uso: python -m drawing_ai.ml.datos <raíz_dataset>   (escribe las tablas en parquet junto a la raíz)
"""
from __future__ import annotations

import itertools
import json
import re
import sys
from pathlib import Path

import pandas as pd

# Clase geométrica del elemento acotado, deducida del texto de la feature. Es información del MODELO 3D (qué es el
# elemento), no de la decisión de acotación.
CLASES = [
    ("rosca", r"rosca|roscad|\bM\d"),
    ("ajuste", r"ajuste|asiento|H7|h6"),
    ("taladro", r"taladr|agujero|engrase"),
    ("chavetero", r"chavet"),
    ("ranura", r"ranura"),
    ("cajera", r"cajera"),
    ("radio", r"radio|redondeo"),
    ("chaflan", r"chafl"),
    ("cilindro", r"tramo|cilindro|diámetro|cubo|valona|primitiva"),
    ("posicion", r"situación|hombro|columna|fila|centro|x=|y=|z="),
    ("general", r"longitud|anchura|altura|espesor|total|ala"),
    ("superficie", r"superficie|resto"),
]


def clase_geometrica(feature: str) -> str:
    f = feature.lower()
    for nombre, patron in CLASES:
        if re.search(patron, f, flags=re.IGNORECASE):
            return nombre
    return "otro"


def _piezas(raiz: Path):
    for f in sorted(raiz.glob("*/*/pieza.json")):
        if "OldVersions" in f.parts:
            continue
        yield f.parent.parent.name, json.loads(f.read_text(encoding="utf-8"))


def _tamano(familia: str, p: dict) -> float:
    claves = {"placas": ("L", "W"), "escuadras": ("Lh", "Lv", "B"), "bridas": ("D",), "casquillos": ("L", "De")}
    if familia == "ejes":
        return max(sum(t["L"] for t in p["Tramos"]), max(t["D"] for t in p["Tramos"]))
    return max(float(p[k]) for k in claves.get(familia, ()) if p.get(k) is not None)


def tabla_intenciones(raiz: Path) -> pd.DataFrame:
    filas = []
    for familia, d in _piezas(raiz):
        ints = d.get("intenciones") or []
        if not ints:
            continue
        tam = _tamano(familia, d["parametros"])
        escala = next((v.get("Escala") for v in d.get("vistas", []) if v.get("Escala")), None)
        for it in ints:
            if it.get("Estado") == "Rechazada":
                continue
            filas.append({
                "pieza": d["id"], "familia": familia,
                "clase": clase_geometrica(it["Feature"]),
                "valor_mm": it["ValorMm"], "valor_rel": it["ValorMm"] / tam if tam else 0.0,
                "tam_pieza_mm": tam, "escala": escala, "n_intenciones": len(ints),
                "en_serie": it.get("Grupo") is not None,
                "n_vistas_candidatas": len(it.get("VistasCandidatas") or []),
                # etiquetas
                "y_tipo": it.get("TipoFinal"), "y_vista": it.get("Vista"),
                "y_importancia": it.get("Importancia"), "y_lado": it.get("Lado") or "—",
            })
    return pd.DataFrame(filas)


def tabla_necesidad(raiz: Path) -> pd.DataFrame:
    """Modelo 1 en placas: todas las distancias entre posiciones notables de un mismo eje; positiva si se acota."""
    filas = []
    for familia, d in _piezas(raiz):
        if familia != "placas":
            continue
        p = d["parametros"]
        acotadas = {(c.get("Grupo"), round(c["ValorEsperadoMm"], 3)) for c in d.get("cotas", []) if c.get("Grupo")}
        for eje, largo, pos in (("x", p["L"], p["Xs"]), ("y", p["W"], p["Ys"])):
            puntos = {0.0: "canto", float(largo): "canto"}
            for v in pos:
                puntos.setdefault(float(v), "taladro")
            if p.get("DCentral"):
                puntos.setdefault(largo / 2, "centro")
            if p.get("CajeraL"):
                m = (p["CajeraL"] if eje == "x" else p["CajeraW"]) / 2
                puntos.setdefault(largo / 2 - m, "cajera"); puntos.setdefault(largo / 2 + m, "cajera")
            orden = sorted(puntos)
            grupo = f"serie-{eje}"
            for a, b in itertools.combinations(orden, 2):
                entre = sum(1 for q in orden if a < q < b)
                filas.append({
                    "pieza": d["id"], "eje": eje,
                    "a_rel": a / largo, "b_rel": b / largo, "span_rel": (b - a) / largo,
                    "a_tipo": puntos[a], "b_tipo": puntos[b], "n_entre": entre,
                    "desde_origen": a == 0.0, "hasta_final": b == float(largo),
                    # Positiva si el plano acota esa magnitud en la serie de ese eje (referencia: el canto de origen).
                    "y_acotada": a == 0.0 and (grupo, round(b, 3)) in acotadas,
                })
    return pd.DataFrame(filas)


if __name__ == "__main__":
    raiz = Path(sys.argv[1] if len(sys.argv) > 1 else "dataset/synthetic")
    ti, tn = tabla_intenciones(raiz), tabla_necesidad(raiz)
    ti.to_parquet(raiz / "ml_intenciones.parquet"); tn.to_parquet(raiz / "ml_necesidad.parquet")
    print(f"intenciones: {len(ti)} filas · necesidad: {len(tn)} filas ({tn['y_acotada'].mean():.1%} positivas)")
