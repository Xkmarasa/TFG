"""Validación del revisor con planos reales (V8, E-085): hoja para que una persona marque cada aviso y cálculo de la precisión.

Con planos de una empresa no hay una verdad conocida, como con los defectos inyectados (E-073). Se mide así:

1. `filas(informes)`: una fila por aviso de cada plano (tipo y texto) y, por plano, una fila para anotar los defectos que
   el revisor NO señaló. Se escribe como CSV con «;» (Excel en español lo abre directamente).
2. Quien conoce los planos marca cada aviso como correcto («sí») o no («no») y, en la fila de cada plano, cuántos
   defectos no señalados vio.
3. `precision(filas)`: por tipo, avisos marcados, correctos y precisión; y los defectos no señalados, para estimar la
   cobertura (recall) sobre los planos revisados.
"""
from __future__ import annotations

import csv
import io

COLUMNAS = ["plano", "hoja", "tipo", "aviso", "correcto (sí/no)", "comentario"]
TIPOS = {"errores": "legibilidad", "sin_acotar": "cota que falta", "escala": "escala", "estilo": "estilo",
         "cajetin": "cajetín", "avisos": "aviso"}
NO_SENALADOS = "defectos no señalados (número)"


def filas(informes: list[dict]) -> list[dict]:
    """Filas de la hoja de validación, plano por plano."""
    out = []
    for inf in informes:
        for h in inf["hojas"]:
            for clave, tipo in TIPOS.items():
                for aviso in h.get(clave) or []:
                    out.append({"plano": inf["plano"], "hoja": h.get("hoja"), "tipo": tipo, "aviso": aviso,
                                "correcto (sí/no)": "", "comentario": ""})
        out.append({"plano": inf["plano"], "hoja": "", "tipo": NO_SENALADOS, "aviso": "",
                    "correcto (sí/no)": "", "comentario": ""})
    return out


def a_csv(fs: list[dict]) -> str:
    """CSV con «;» y BOM UTF-8 (Excel en español)."""
    b = io.StringIO()
    w = csv.DictWriter(b, fieldnames=COLUMNAS, delimiter=";")
    w.writeheader()
    w.writerows(fs)
    return "﻿" + b.getvalue()


def de_csv(texto: str) -> list[dict]:
    return list(csv.DictReader(io.StringIO(texto.lstrip("﻿")), delimiter=";"))


def _si(v: str) -> bool | None:
    v = (v or "").strip().lower()
    if v in ("sí", "si", "s", "x", "1", "yes", "y"):
        return True
    if v in ("no", "n", "0"):
        return False
    return None


def precision(fs: list[dict]) -> dict:
    """Por tipo: avisos, marcados, correctos y precisión (correctos / marcados). Defectos no señalados y cobertura
    estimada: correctos / (correctos + no señalados), sobre los planos con alguna marca."""
    por_tipo: dict[str, dict] = {}
    no_senalados = 0
    planos_marcados = set()
    for f in fs:
        if f["tipo"] == NO_SENALADOS:
            n = (f.get("correcto (sí/no)") or f.get("aviso") or "").strip()
            if n.isdigit():
                no_senalados += int(n)
                planos_marcados.add(f["plano"])
            continue
        t = por_tipo.setdefault(f["tipo"], {"avisos": 0, "marcados": 0, "correctos": 0})
        t["avisos"] += 1
        s = _si(f.get("correcto (sí/no)", ""))
        if s is not None:
            t["marcados"] += 1
            t["correctos"] += s
            planos_marcados.add(f["plano"])
    for t in por_tipo.values():
        t["precision"] = round(t["correctos"] / t["marcados"], 3) if t["marcados"] else None
    correctos = sum(t["correctos"] for t in por_tipo.values())
    marcados = sum(t["marcados"] for t in por_tipo.values())
    return {"por_tipo": por_tipo, "marcados": marcados, "correctos": correctos,
            "precision": round(correctos / marcados, 3) if marcados else None,
            "no_senalados": no_senalados, "planos_marcados": len(planos_marcados),
            "cobertura": round(correctos / (correctos + no_senalados), 3) if correctos + no_senalados else None}
