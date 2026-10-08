"""Valida el aprendizaje del perfil de estilo (V6) con planos generados con un perfil CONOCIDO.

Para cada conjunto (carpeta de huellas + perfil verdadero) aprende el perfil a partir de N planos elegidos al azar
(N = 1, 3, 5, 10, 20 y todos; 30 repeticiones) y lo compara con el verdadero: error en mm de la primera fila y del paso,
y acierto de los parámetros categóricos. Es el experimento de V6: ¿cuántos planos hacen falta para reproducir el estilo
de un autor que el modelo no ha visto? Los datos son propios (sintéticos), sin problemas de licencia.

Uso:  python scripts/estilo/validar_aprendizaje.py <huellas>:<perfil.json> [...]
Salida: experiments/estilo/validacion_v6.{md,json} y el perfil aprendido de cada conjunto (experiments/estilo/*.aprendido.json)
"""
import glob
import json
import os
import random
import statistics
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.estilo.aprender import aprender, comparar  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "estilo")
NS = (1, 3, 5, 10, 20)
REPETICIONES = 30
PARAMS = ("PrimeraFilaCm", "PasoFilaCm", "LadoHorizontales", "LadoVerticales", "TextoRadialHorizontal",
          "ToleranciaGeneral", "RugosidadGeneralRa")


def cargar(carpetas):
    hs = []
    for c in carpetas.split(","):
        for f in sorted(glob.glob(os.path.join(c, "**", "*.huella.json"), recursive=True)):
            h = json.load(open(f, encoding="utf-8"))
            if h.get("estilo"):
                hs.append(h)
    return hs


def curva(huellas, verdad):
    filas = []
    for n in [x for x in NS if x < len(huellas)] + [len(huellas)]:
        rnd = random.Random(n)
        res = {k: [] for k in PARAMS}
        reps = 1 if n == len(huellas) else REPETICIONES
        for _ in range(reps):
            muestra = rnd.sample(huellas, n)
            c = comparar(aprender(muestra)["perfil"], verdad)
            for k in PARAMS:
                res[k].append(c[k])
        fila = {"n": n, "repeticiones": reps}
        for k in PARAMS:
            v = res[k]
            fila[k] = statistics.mean(v) if k.endswith("Cm") else sum(bool(x) for x in v) / len(v)
        filas.append(fila)
    return filas


def main():
    os.makedirs(OUT, exist_ok=True)
    md = ["# Validación del aprendizaje del perfil de estilo (V6)", "",
          "Generado por `scripts/estilo/validar_aprendizaje.py`. Planos sintéticos generados con un perfil conocido; "
          "se aprende el perfil a partir de N planos al azar (30 repeticiones) y se compara con el verdadero. Filas: "
          "error medio en mm. Resto: proporción de aciertos.", ""]
    todo = {}
    args = sys.argv[1:]
    sufijo = ""
    if "--salida" in args:
        i = args.index("--salida")
        sufijo = "_" + args[i + 1]
        args = args[:i] + args[i + 2:]
    for arg in args:
        carpetas, ruta_verdad = arg.rsplit(":", 1) if arg.count(":") > 1 else arg.split(":")
        verdad = json.load(open(ruta_verdad, encoding="utf-8"))
        hs = cargar(carpetas)
        if not hs:
            print(f"sin huellas con bloque «estilo» en {carpetas}")
            continue
        filas = curva(hs, verdad)
        completo = aprender(hs, nombre=f"Aprendido de «{verdad['Nombre']}»")
        base = os.path.splitext(os.path.basename(ruta_verdad))[0]
        with open(os.path.join(OUT, f"{base}{sufijo}.aprendido.json"), "w", encoding="utf-8", newline="\n") as fh:
            json.dump(completo["perfil"], fh, ensure_ascii=False, indent=2)
        todo[base] = {"planos": len(hs), "curva": filas, "aprendido": completo}
        md += [f"## {verdad['Nombre']} ({len(hs)} planos)", "",
               "| N | Primera fila (mm) | Paso (mm) | Lado horiz. | Lado vert. | Texto radial | Tolerancia | Rugosidad |",
               "|---|---|---|---|---|---|---|---|"]
        for f in filas:
            md.append(f"| {f['n']} | {f['PrimeraFilaCm']:.2f} | {f['PasoFilaCm']:.2f} | " +
                      " | ".join(f"{100 * f[k]:.0f} %" for k in PARAMS[2:]) + " |")
        conf = completo["confianza"]
        md += ["", "Confianza con todos los planos: " + "; ".join(
            f"{k} {v['nivel']} ({v['evidencias']} evidencias{', acuerdo ' + str(v['acuerdo']) if 'acuerdo' in v else ''})"
            for k, v in conf.items()) + ".", ""]
        print(base, len(hs), filas[-1])
    json.dump(todo, open(os.path.join(OUT, f"validacion_v6{sufijo}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, f"validacion_v6{sufijo}.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")


if __name__ == "__main__":
    main()
