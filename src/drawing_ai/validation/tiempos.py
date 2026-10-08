"""Tiempo ahorrado y correcciones por plano (V1, docs/PROTOCOLO_MEDIDA_TIEMPO.md).

Lee los registros (CSV con la cabecera de benchmark/tiempos/registro_plantilla.csv) y calcula, por familia y en total, la
mediana del tiempo manual y del de revisión, el ahorro con su intervalo de confianza (bootstrap de piezas), los planos
aceptados sin cambios y las correcciones por tipo. No inventa nada: sin registros, no hay resultado.
"""
from __future__ import annotations

import csv
import random
import statistics
from dataclasses import dataclass, field

TIPOS = ("falta", "sobra", "valor", "vista", "legibilidad", "estilo", "otra")
MODOS = ("manual", "revision")
MIN_MEDIDAS = 3


@dataclass
class Medida:
    fecha: str
    evaluador: str
    pieza: str
    familia: str
    modo: str
    minutos: float
    aceptado: bool | None = None
    correcciones: dict = field(default_factory=dict)
    notas: str = ""


def _num(v: str) -> float:
    return float((v or "0").strip().replace(",", "."))


def leer(rutas) -> tuple[list[Medida], list[str]]:
    """Medidas válidas y errores de formato (archivo:línea: motivo)."""
    medidas, errores = [], []
    for ruta in rutas:
        with open(ruta, encoding="utf-8-sig", newline="") as fh:
            for n, f in enumerate(csv.DictReader(fh, delimiter=";"), start=2):
                donde = f"{ruta}:{n}"
                try:
                    modo = (f.get("modo") or "").strip().lower().replace("ó", "o")
                    if modo not in MODOS:
                        raise ValueError(f"modo «{modo}» (debe ser manual o revision)")
                    minutos = _num(f.get("minutos"))
                    if minutos <= 0:
                        raise ValueError("minutos debe ser positivo")
                    if not (f.get("pieza") or "").strip() or not (f.get("familia") or "").strip():
                        raise ValueError("faltan pieza o familia")
                    m = Medida(f.get("fecha", ""), f.get("evaluador", ""), f["pieza"].strip(), f["familia"].strip().lower(),
                               modo, minutos, notas=f.get("notas", ""))
                    if modo == "revision":
                        a = (f.get("aceptado_sin_cambios") or "").strip().lower()
                        if a not in ("si", "sí", "no"):
                            raise ValueError("aceptado_sin_cambios debe ser si o no en una revisión")
                        m.aceptado = a != "no"
                        m.correcciones = {t: int(_num(f.get(t))) for t in TIPOS}
                        if m.aceptado and sum(m.correcciones.values()) > 0:
                            raise ValueError("aceptado sin cambios pero con correcciones")
                    medidas.append(m)
                except (ValueError, KeyError) as ex:
                    errores.append(f"{donde}: {ex}")
    return medidas, errores


def ahorro(manual: list[float], revision: list[float]) -> float:
    return 1 - statistics.median(revision) / statistics.median(manual)


def intervalo(manual: list[float], revision: list[float], n: int = 2000, semilla: int = 0) -> tuple[float, float]:
    """Intervalo del 95 % del ahorro remuestreando las medidas de cada modo (bootstrap percentil)."""
    rnd = random.Random(semilla)
    valores = sorted(ahorro([rnd.choice(manual) for _ in manual], [rnd.choice(revision) for _ in revision]) for _ in range(n))
    return valores[int(0.025 * n)], valores[int(0.975 * n) - 1]


def resumen(medidas: list[Medida]) -> dict:
    grupos = {}
    for m in medidas:
        grupos.setdefault(m.familia, []).append(m)
    grupos["total"] = list(medidas)
    out = {}
    for fam, ms in grupos.items():
        man = [m.minutos for m in ms if m.modo == "manual"]
        rev = [m for m in ms if m.modo == "revision"]
        r = {"manual_n": len(man), "revision_n": len(rev),
             "manual_mediana": statistics.median(man) if man else None,
             "revision_mediana": statistics.median([m.minutos for m in rev]) if rev else None,
             "ahorro": None, "ahorro_ic95": None,
             "aceptados": sum(1 for m in rev if m.aceptado),
             "correcciones_por_plano": {t: (sum(m.correcciones.get(t, 0) for m in rev) / len(rev)) if rev else None for t in TIPOS}}
        if len(man) >= MIN_MEDIDAS and len(rev) >= MIN_MEDIDAS:
            tr = [m.minutos for m in rev]
            r["ahorro"] = ahorro(man, tr)
            r["ahorro_ic95"] = intervalo(man, tr)
        out[fam] = r
    return out
