"""V11 en el aprendizaje del estilo (E-065): ¿se puede fiar el nivel de confianza de cada parámetro aprendido?

Con los mismos planos de perfil conocido que la validación de V6 (E-050), se aprende el perfil a partir de N planos al azar
(N = 1, 3, 5, 10 y 20; 30 repeticiones) y, para cada parámetro, se anota su nivel de confianza (alta, media o baja) y si
acierta. Un parámetro numérico (primera fila, paso) acierta si se desvía 0,5 mm o menos. Si los niveles valen, la tasa de
acierto debe crecer de «baja» a «alta», y «alta» debe acertar casi siempre.

Uso:  python scripts/estilo/confianza_estilo.py <huellas>:<perfil.json> [...]
Salida: experiments/estilo/confianza_v11.{md,json}
"""
import json
import os
import random
import sys
from collections import defaultdict

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
sys.path.insert(0, os.path.dirname(__file__))
from drawing_ai.estilo.aprender import aprender, comparar  # noqa: E402
from validar_aprendizaje import PARAMS, cargar  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "estilo")
NS = (1, 3, 5, 10, 20)
REPETICIONES = 30
TOL_MM = 0.5


def acierta(param, valor) -> bool:
    return valor <= TOL_MM if param.endswith("Cm") else bool(valor)


def main():
    por_nivel = defaultdict(lambda: [0, 0])                 # nivel → [aciertos, total]
    por_param = defaultdict(lambda: defaultdict(lambda: [0, 0]))
    for arg in sys.argv[1:]:
        carpetas, ruta = arg.rsplit(":", 1) if arg.count(":") > 1 else arg.split(":")
        verdad = json.load(open(ruta, encoding="utf-8"))
        hs = cargar(carpetas)
        for n in [x for x in NS if x < len(hs)]:
            rnd = random.Random(1000 + n)
            for _ in range(REPETICIONES):
                a = aprender(rnd.sample(hs, n))
                c = comparar(a["perfil"], verdad)
                for k in PARAMS:
                    nivel = a["confianza"][k]["nivel"]
                    ok = acierta(k, c[k])
                    por_nivel[nivel][0] += ok; por_nivel[nivel][1] += 1
                    por_param[k][nivel][0] += ok; por_param[k][nivel][1] += 1
    niveles = ("baja", "media", "alta")
    res = {"por_nivel": {nv: {"aciertos": por_nivel[nv][0], "total": por_nivel[nv][1],
                             "tasa": round(por_nivel[nv][0] / por_nivel[nv][1], 3) if por_nivel[nv][1] else None} for nv in niveles},
           "por_parametro": {k: {nv: {"total": v[nv][1], "tasa": round(v[nv][0] / v[nv][1], 3) if v[nv][1] else None} for nv in niveles}
                             for k, v in por_param.items()}}
    md = ["# Confianza del perfil de estilo aprendido (V11 en V6, E-065)", "",
          f"Generado por `scripts/estilo/confianza_estilo.py`. Perfiles conocidos; N = {', '.join(map(str, NS))} planos al azar, "
          f"{REPETICIONES} repeticiones. Un parámetro numérico acierta si se desvía {TOL_MM} mm o menos.", "",
          "| Nivel de confianza | Parámetros aprendidos | Aciertos |", "|---|---|---|"]
    for nv in niveles:
        r = res["por_nivel"][nv]
        md.append(f"| {nv} | {r['total']} | {100 * r['tasa']:.1f} % |" if r["total"] else f"| {nv} | 0 | — |")
    md += ["", "Por parámetro (aciertos por nivel; entre paréntesis, cuántos):", "",
           "| Parámetro | Baja | Media | Alta |", "|---|---|---|---|"]
    for k, v in res["por_parametro"].items():
        md.append(f"| {k} | " + " | ".join(f"{100 * v[nv]['tasa']:.0f} % ({v[nv]['total']})" if v[nv]["total"] else "—" for nv in niveles) + " |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(res, open(os.path.join(OUT, "confianza_v11.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "confianza_v11.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
