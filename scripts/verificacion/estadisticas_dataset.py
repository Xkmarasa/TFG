"""Estadísticas del dataset sintético → dataset/synthetic/ESTADISTICAS.md

Resume por familia: nº de piezas, variantes, cotas (total, por plano, por tipo, por regla y por norma) y
autovalidación. Pensado como material para describir el dataset en la memoria del TFG.
Uso: .venv\\Scripts\\python scripts\\verificacion\\estadisticas_dataset.py
"""
import collections
import json
import statistics
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
DATASET = RAIZ / "dataset" / "synthetic"


def variantes(fam, q):
    """Etiquetas de variante presentes en los parámetros de una pieza (según la familia)."""
    v = []
    if fam == "ejes":
        v.append(f"{len(q['Tramos'])} tramos")
        if q.get("Chavetero"): v.append("chavetero")
        if q.get("Ranura"): v.append("ranura DIN 471")
        if q.get("Rosca"): v.append("extremo roscado")
    elif fam == "bridas":
        v.append("con cubo" if q.get("DCubo") else "disco plano")
        v.append(f"{q['N']} taladros")
        if q.get("DCajeado"): v.append("taladros cajeados")
    elif fam == "placas":
        v.append(f"{2 * q['Nx']} taladros")
        if q.get("Rosca"): v.append("taladros roscados")
        if q.get("DCentral"): v.append("agujero central H7")
        if q.get("CajeraL"): v.append("cajera")
        if q.get("RadioEsquina"): v.append("radios de esquina")
    elif fam == "escuadras":
        v.append("con radio interior" if q.get("Ri") else "sin radio interior")
        v.append(f"{len(q['Zs'])} columnas de taladros")
    elif fam == "casquillos":
        v.append("con valona" if q.get("Dv") else "sin valona")
        if q.get("DEngrase"): v.append("taladro de engrase")
    return v


def main():
    lineas = ["# Estadísticas del dataset sintético", ""]
    total_p = total_c = total_ok = 0
    resumen = []
    detalle = []
    reglas_glob = collections.Counter()
    normas_glob = collections.Counter()
    versiones = collections.Counter()
    for fam_dir in sorted(p for p in DATASET.iterdir() if p.is_dir()):
        piezas = [json.loads(m.read_text(encoding="utf-8")) for m in sorted(fam_dir.glob("*/pieza.json"))]
        if not piezas:
            continue
        fam = fam_dir.name
        ok = [p for p in piezas if p.get("estado") == "ok"]
        cotas = [c for p in ok for c in p.get("cotas") or []]
        por_plano = [len(p.get("cotas") or []) for p in ok]
        n_ok = sum(1 for c in cotas if c["Ok"])
        total_p += len(piezas); total_c += len(cotas); total_ok += n_ok
        for p in piezas:
            versiones[p.get("generador")] += 1
        resumen.append(f"| {fam} | {len(piezas)} | {len(ok)} | {len(cotas)} | {statistics.mean(por_plano):.1f} "
                       f"({min(por_plano)}–{max(por_plano)}) | {n_ok}/{len(cotas)} |")
        var = collections.Counter(t for p in ok for t in variantes(fam, p["parametros"]))
        tipos = collections.Counter(c["Tipo"] for c in cotas)
        reglas = collections.Counter(c["Regla"].split(" ")[0] for c in cotas)
        prios = collections.Counter(c.get("Prioridad") or "?" for c in cotas)
        zonas = collections.Counter(c.get("Zona") for c in cotas if c.get("Zona"))
        reglas_glob.update(reglas)
        normas_glob.update(c["Norma"] for c in cotas)
        detalle += [f"## {fam}", "",
                    "**Variantes:** " + ", ".join(f"{k} ({v})" for k, v in sorted(var.items(), key=lambda kv: -kv[1])), "",
                    "**Cotas por tipo:** " + ", ".join(f"{k} {v}" for k, v in tipos.most_common()), "",
                    "**Cotas por regla:** " + ", ".join(f"{k} {v}" for k, v in sorted(reglas.items())), "",
                    "**Por prioridad:** " + ", ".join(f"{k} {v}" for k, v in sorted(prios.items())), "",
                    "**Por zona respecto a su vista:** " + ", ".join(f"{k} {v}" for k, v in zonas.most_common()), ""]

    lineas += ["| Familia | Piezas | Correctas | Cotas | Cotas/plano (mín–máx) | Autovalidadas |",
               "|---|---|---|---|---|---|"] + resumen
    lineas += [f"| **Total** | **{total_p}** | | **{total_c}** | | **{total_ok}/{total_c}** |", ""]
    lineas += ["Versiones del generador: " + ", ".join(f"{k} ({v})" for k, v in versiones.items()), ""]
    lineas += detalle
    lineas += ["## Cotas por norma de referencia", "", "| Norma | Cotas |", "|---|---|"]
    lineas += [f"| {k} | {v} |" for k, v in normas_glob.most_common()]
    salida = DATASET / "ESTADISTICAS.md"
    salida.write_text("\n".join(lineas) + "\n", encoding="utf-8")
    print(f"{salida}: {total_p} piezas, {total_c} cotas ({total_ok} autovalidadas)")


if __name__ == "__main__":
    main()
