"""Validación del revisor con planos de una empresa o de un profesional (V8, E-085): hoja para marcar los avisos y precisión.

1. Revisar los planos y hacer los informes (con el perfil de la empresa, si lo hay):
     SyntheticGen --revisar <planos> <revisiones>        (o «Revisar carpeta» en el complemento)
     python scripts/revision/informe_revision.py <revisiones> --perfil <perfil.json>
2. Hoja de validación (CSV con «;», se abre con Excel):
     python scripts/revision/validar_revisor.py hoja <revisiones>/informes <hoja.csv>
3. Quien conoce los planos rellena la columna «correcto (sí/no)» de cada aviso y, en la fila «defectos no señalados» de
   cada plano, escribe en esa misma columna cuántos defectos vio que el revisor no señaló.
4. Precisión por tipo y cobertura estimada:
     python scripts/revision/validar_revisor.py precision <hoja.csv> [<resultado.json>]
"""
import glob
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.revision.validacion import a_csv, de_csv, filas, precision  # noqa: E402


def main(args: list[str]) -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(args) == 3 and args[0] == "hoja":
        informes = [json.load(open(f, encoding="utf-8")) for f in sorted(glob.glob(os.path.join(args[1], "*.json")))
                    if os.path.basename(f) != "resumen.json"]
        if not informes:
            print(f"No hay informes de revisión en {args[1]} (genéralos con informe_revision.py).", file=sys.stderr)
            return 1
        fs = filas(informes)
        with open(args[2], "w", encoding="utf-8", newline="") as f:
            f.write(a_csv(fs))
        print(f"Hoja de validación: {len(informes)} planos, {sum(1 for x in fs if x['aviso'])} avisos → {args[2]}")
        return 0
    if len(args) in (2, 3) and args[0] == "precision":
        r = precision(de_csv(open(args[1], encoding="utf-8").read()))
        print(f"Planos con alguna marca: {r['planos_marcados']}. Avisos marcados: {r['marcados']}, correctos: {r['correctos']} "
              f"(precisión {r['precision']}). Defectos no señalados: {r['no_senalados']} (cobertura estimada {r['cobertura']}).")
        print("| Tipo | Avisos | Marcados | Correctos | Precisión |")
        print("|---|---|---|---|---|")
        for t, v in r["por_tipo"].items():
            print(f"| {t} | {v['avisos']} | {v['marcados']} | {v['correctos']} | {v['precision']} |")
        if len(args) == 3:
            with open(args[2], "w", encoding="utf-8") as f:
                json.dump(r, f, ensure_ascii=False, indent=1)
        return 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
