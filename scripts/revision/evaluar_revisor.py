"""Evaluación del revisor de planos (V8, E-073) con defectos inyectados en planos propios (verdad exacta).

Uso: python scripts/revision/evaluar_revisor.py <revisiones de los planos limpios> <revisiones de las copias con defecto>
         <defectos.json> [<salida.md>]

Para cada copia, un defecto cuenta como detectado si el informe de la copia trae algo NUEVO respecto al de su plano
limpio que señale lo inyectado:
  · falta_diametro: una circunferencia sin acotar del Ø quitado;
  · texto_sobre_linea, fuera_de_hoja y solape: un error de legibilidad que nombra la cota movida;
  · primera_fila: una desviación de la primera fila frente al perfil de su familia;
  · cota_repetida: un aviso de cota repetida del Ø duplicado;
  · escala_equivocada: un error de escala que nombra la escala indicada (E-078);
  · campo_vacio: un campo del cajetín sin rellenar (E-078).
El perfil de cada familia se aprende de sus planos limpios (como lo aprendería una empresa de sus propios planos). En los
planos limpios se cuentan las falsas alarmas: circunferencias sin acotar (los planos propios están completos por
construcción), desviaciones de estilo frente al perfil de su familia, escalas incoherentes y campos del cajetín vacíos.
Varias tandas de copias (p. ej., de distintos tipos de defecto) se pasan separadas por «;» en el segundo y el tercer
argumento, en el mismo orden.
"""
import glob
import json
import os
import sys
from collections import Counter, defaultdict

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.estilo.aprender import aprender  # noqa: E402
from drawing_ai.revision.revisar import informe  # noqa: E402

FAMILIA = {"EJE": "ejes", "PLA": "placas", "PLG": "placas generales", "BRI": "bridas", "CAS": "casquillos", "ESC": "escuadras"}


def cargar(carpeta):
    return {os.path.basename(f)[:-len(".revision.json")]: json.load(open(f, encoding="utf-8"))
            for f in glob.glob(os.path.join(carpeta, "*.revision.json"))}


def familia(plano):
    return FAMILIA.get(plano[:3], plano[:3])


def mensajes(inf):
    return {(k, m) for h in inf["hojas"] for k in ("errores", "sin_acotar", "estilo", "avisos", "escala", "cajetin") for m in h.get(k) or []}


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    limpias = cargar(sys.argv[1])
    copias = {k: v for c in sys.argv[2].split(";") for k, v in cargar(c).items()}
    verdad = [x for f in sys.argv[3].split(";") for x in json.load(open(f, encoding="utf-8"))]
    por_fam = defaultdict(list)
    for p, r in limpias.items():
        por_fam[familia(p)] += [{"estilo": h["estilo"]} for h in r["hojas"]]
    perfiles = {f: aprender(hs)["perfil"] for f, hs in por_fam.items()}
    inf_limpio = {p: informe(r, perfiles[familia(p)]) for p, r in limpias.items()}

    det = Counter(); tot = Counter(); fallos = defaultdict(list); no_efectivos = Counter()
    for v in verdad:
        p, o, tipo = v["plano"], v["original"], v["tipo"]
        if p not in copias or o not in inf_limpio:
            continue
        if not v.get("efectivo", True):
            no_efectivos[tipo] += 1
            continue
        nuevo = mensajes(informe(copias[p], perfiles[familia(o)])) - mensajes(inf_limpio[o])
        if tipo == "falta_diametro":
            ok = any(k == "sin_acotar" and abs(float(m.split("Ø ")[1].split(" mm")[0].replace(",", ".")) - v["valor_mm"])
                     <= max(0.1, 0.005 * v["valor_mm"]) for k, m in nuevo)
        elif tipo in ("texto_sobre_linea", "fuera_de_hoja", "solape"):
            ok = any(k == "errores" and f"'{v['cota']}'" in m for k, m in nuevo)
        elif tipo == "escala_equivocada":
            ok = any(k == "escala" and f"escala {v['escala_indicada']} " in m for k, m in nuevo)
        elif tipo == "campo_vacio":
            ok = any(k == "cajetin" for k, m in nuevo)
        elif tipo == "cota_repetida":
            ok = any(k == "avisos" and m.startswith("Cota repetida") and abs(float(m.split("Ø ")[1].split(" mm")[0].replace(",", ".")) - v["valor_mm"])
                     <= max(0.1, 0.005 * v["valor_mm"]) for k, m in nuevo)
        else:
            ok = any(k == "estilo" and m.startswith("Primera fila") for k, m in nuevo)
        tot[tipo] += 1; det[tipo] += ok
        if not ok:
            fallos[tipo].append(p)

    fp_cob = sum(1 for i in inf_limpio.values() if any(h["sin_acotar"] for h in i["hojas"]))
    fp_rep = sum(1 for i in inf_limpio.values() if any(a.startswith("Cota repetida") for h in i["hojas"] for a in h["avisos"]))
    fp_est = sum(1 for i in inf_limpio.values() if any(h["estilo"] for h in i["hojas"]))
    fp_esc = sum(1 for i in inf_limpio.values() if any(h.get("escala") for h in i["hojas"]))
    fp_caj = sum(1 for i in inf_limpio.values() if any(h.get("cajetin") for h in i["hojas"]))
    err_limpio = sum(1 for i in inf_limpio.values() if any(h["errores"] for h in i["hojas"]))
    n = len(inf_limpio)
    L = ["# Evaluación del revisor de planos (V8, E-073)", "",
         f"Planos propios limpios: {n}. Copias con un defecto inyectado y efectivo: {sum(tot.values())}"
         f" (no se cuentan {sum(no_efectivos.values())} en las que Inventor recolocó el texto y el defecto no llegó a producirse:"
         f" {', '.join(f'{k} {v}' for k, v in no_efectivos.items()) or 'ninguna'}).", "",
         "| Defecto | Copias | Detectados | Tasa |", "|---|---|---|---|"]
    for t in ("falta_diametro", "cota_repetida", "texto_sobre_linea", "fuera_de_hoja", "solape", "primera_fila", "escala_equivocada", "campo_vacio"):
        if tot[t]:
            L.append(f"| {t} | {tot[t]} | {det[t]} | {100 * det[t] / tot[t]:.0f} % |")
    L.append(f"| **Total** | **{sum(tot.values())}** | **{sum(det.values())}** | **{100 * sum(det.values()) / max(1, sum(tot.values())):.0f} %** |")
    L += ["", "**En los planos limpios:**", "",
          f"- falsas alarmas de cotas que faltan (circunferencias o cilindros): {fp_cob} de {n};",
          f"- falsas alarmas de cotas repetidas: {fp_rep} de {n};",
          f"- desviaciones de estilo frente al perfil de su familia: {fp_est} de {n};",
          f"- escalas incoherentes: {fp_esc} de {n}; campos del cajetín vacíos: {fp_caj} de {n};",
          f"- planos con algún error de legibilidad (incidencias reales del plano, no inyectadas): {err_limpio} de {n}.", ""]
    for t, ps in fallos.items():
        L.append(f"No detectados ({t}): {', '.join(ps[:12])}{' …' if len(ps) > 12 else ''}")
    texto = "\n".join(L) + "\n"
    print(texto)
    if len(sys.argv) > 4:
        open(sys.argv[4], "w", encoding="utf-8", newline="\n").write(texto)
        json.dump({"tot": tot, "det": det, "no_efectivos": no_efectivos, "fp_cobertura": fp_cob, "fp_repetidas": fp_rep, "fp_estilo": fp_est, "errores_limpios": err_limpio, "n": n,
                   "fp_escala": fp_esc, "fp_cajetin": fp_caj, "fallos": fallos}, open(os.path.splitext(sys.argv[4])[0] + ".json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return 0


if __name__ == "__main__":
    sys.exit(main())
