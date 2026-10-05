"""Genera la hoja de verificación humana de los planos sintéticos.

Lee dataset/synthetic/<familia>/<ID>/pieza.json y crea dataset/synthetic/verificacion_planos.xlsx con:
  - Instrucciones
  - Planos : una fila por plano, con columnas a rellenar por el verificador
  - Cotas  : una fila por cota (enlace cota ↔ feature 3D y regla aplicada), con columnas a rellenar
  - Resumen: métricas automáticas (incluida la Human Correction Rate del plan del TFG)

No sobrescribe una hoja existente (podría tener correcciones): usar --force para regenerarla.
Uso: .venv\\Scripts\\python scripts\\verificacion\\generar_hoja_verificacion.py [--force]
"""
import json
import sys
from pathlib import Path

from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.worksheet.datavalidation import DataValidation

RAIZ = Path(__file__).resolve().parents[2]
DATASET = RAIZ / "dataset" / "synthetic"
SALIDA = DATASET / "verificacion_planos.xlsx"

AZUL = PatternFill("solid", fgColor="1F4E79")
AMARILLO = PatternFill("solid", fgColor="FFF2CC")   # columnas que rellena el verificador
BLANCO_BOLD = Font(bold=True, color="FFFFFF")


def cabecera(ws, columnas, anchos, editables):
    ws.append(columnas)
    for i, (col, ancho) in enumerate(zip(columnas, anchos), start=1):
        c = ws.cell(row=1, column=i)
        c.font = BLANCO_BOLD
        c.fill = AMARILLO if col in editables else AZUL
        if col in editables:
            c.font = Font(bold=True, color="000000")
        c.alignment = Alignment(wrap_text=True, vertical="center")
        ws.column_dimensions[c.column_letter].width = ancho
    ws.freeze_panes = "B2"
    ws.row_dimensions[1].height = 32


def main():
    if SALIDA.exists() and "--force" not in sys.argv:
        print(f"Ya existe {SALIDA} (puede tener correcciones). Usa --force para regenerarla.")
        return 1

    piezas = []
    for meta in sorted(DATASET.glob("*/*/pieza.json")):
        d = json.loads(meta.read_text(encoding="utf-8"))
        d["_dir"] = meta.parent
        piezas.append(d)
    if not piezas:
        print("No hay piezas en", DATASET)
        return 1

    wb = Workbook()

    # ── Instrucciones ──────────────────────────────────────────────────────
    ws = wb.active
    ws.title = "Instrucciones"
    ws.column_dimensions["A"].width = 120
    texto = [
        "HOJA DE VERIFICACIÓN DE PLANOS SINTÉTICOS — TFG UPV (Grado en Ingeniería Informática)",
        "",
        "Los planos de dataset/synthetic los ha generado y acotado automáticamente SyntheticGen con reglas explícitas",
        "(docs/criterios_acotacion_sinteticos.md). Tu revisión convierte estos planos en datos con criterio humano.",
        "",
        "Cómo revisar (las columnas AMARILLAS son las que se rellenan):",
        "  1. Pestaña «Planos»: abre el PDF con el enlace, revisa el plano completo y rellena su fila.",
        "     · Plano aceptable: S si se podría fabricar con él tal cual; N si necesita correcciones.",
        "     · Cotas que faltan / sobran / mal colocadas: número de cada caso (0 si ninguna).",
        "  2. Pestaña «Cotas» (opcional, más detalle): marca cada cota como correcta (S/N) y el problema si lo hay.",
        "  3. Pestaña «Resumen»: se calcula sola (tasa de corrección humana = cotas a corregir / cotas generadas).",
        "",
        "No hace falta revisar todos los planos: una muestra por familia (p. ej. 5 ejes, 5 bridas, 10 placas) ya es útil.",
        "Si prefieres, abre el .idw en Inventor y corrígelo allí: guarda la versión corregida como <ID>_corregido.idw.",
    ]
    for t in texto:
        ws.append([t])
    ws["A1"].font = Font(bold=True, size=13)

    # ── Planos ─────────────────────────────────────────────────────────────
    wp = wb.create_sheet("Planos")
    cols = ["ID", "Familia", "PDF", "Nº cotas", "Autovalidadas", "Estado generador",
            "Revisado (S/N)", "Plano aceptable (S/N)", "Cotas que faltan", "Cotas que sobran",
            "Cotas mal colocadas / ilegibles", "Errores de norma", "Observaciones"]
    editables = set(cols[6:])
    cabecera(wp, cols, [13, 18, 10, 9, 13, 14, 12, 14, 11, 11, 16, 30, 50], editables)
    for d in piezas:
        pdf = d["_dir"] / f'{d["id"]}.pdf'
        wp.append([d["id"], d["familia"], "abrir", d.get("n_cotas"), d.get("n_cotas_autovalidadas"), d.get("estado")] + [None] * 7)
        c = wp.cell(row=wp.max_row, column=3)
        c.hyperlink = str(pdf)
        c.font = Font(color="0563C1", underline="single")
    sn = DataValidation(type="list", formula1='"S,N"', allow_blank=True)
    wp.add_data_validation(sn)
    sn.add(f"G2:H{wp.max_row}")
    num = DataValidation(type="whole", operator="between", formula1="0", formula2="100", allow_blank=True)
    wp.add_data_validation(num)
    num.add(f"I2:K{wp.max_row}")
    for r in range(2, wp.max_row + 1):
        for col in range(7, 14):
            wp.cell(row=r, column=col).fill = AMARILLO

    # ── Cotas ──────────────────────────────────────────────────────────────
    wc = wb.create_sheet("Cotas")
    cols = ["Plano", "Cota", "Prioridad", "Tipo", "Vista", "Zona", "Valor esperado", "Valor medido", "Texto", "Feature 3D", "Regla", "Norma",
            "Autovalidada", "¿Correcta? (S/N)", "Problema", "Comentario"]
    cabecera(wc, cols, [12, 7, 9, 9, 9, 16, 10, 10, 18, 34, 48, 22, 11, 12, 22, 40], set(cols[13:]))
    for d in piezas:
        for c in d.get("cotas") or []:
            wc.append([d["id"], c["Id"], c.get("Prioridad"), c["Tipo"], c["Vista"], c.get("Zona"), c["ValorEsperadoMm"], c["ValorMedidoMm"], c["Texto"],
                       c["Feature"], c["Regla"], c["Norma"], "sí" if c["Ok"] else "NO", None, None, None])
    sn2 = DataValidation(type="list", formula1='"S,N"', allow_blank=True)
    prob = DataValidation(type="list", allow_blank=True,
                          formula1='"Sobra,Mal colocada,Ilegible/solape,Valor incorrecto,Referencia no funcional,No cumple norma,Otro"')
    wc.add_data_validation(sn2)
    wc.add_data_validation(prob)
    sn2.add(f"N2:N{wc.max_row}")
    prob.add(f"O2:O{wc.max_row}")
    for r in range(2, wc.max_row + 1):
        for col in (14, 15, 16):
            wc.cell(row=r, column=col).fill = AMARILLO

    # ── Resumen (fórmulas) ─────────────────────────────────────────────────
    wr = wb.create_sheet("Resumen")
    wr.column_dimensions["A"].width = 55
    wr.column_dimensions["B"].width = 16
    n = len(piezas)
    filas = [
        ("Planos generados", n),
        ("Cotas generadas", "=SUM(Planos!D2:D%d)" % (n + 1)),
        ("Cotas autovalidadas por el generador", "=SUM(Planos!E2:E%d)" % (n + 1)),
        ("Planos revisados", '=COUNTIF(Planos!G2:G%d,"S")' % (n + 1)),
        ("Planos aceptables sin cambios", '=COUNTIF(Planos!H2:H%d,"S")' % (n + 1)),
        ("% aceptables sobre revisados", "=IF(B5=0,\"\",B6/B5)"),
        ("Cotas en planos revisados", '=SUMIF(Planos!G2:G%d,"S",Planos!D2:D%d)' % (n + 1, n + 1)),
        ("Cotas que faltan (revisados)", "=SUM(Planos!I2:I%d)" % (n + 1)),
        ("Cotas que sobran (revisados)", "=SUM(Planos!J2:J%d)" % (n + 1)),
        ("Cotas mal colocadas / ilegibles (revisados)", "=SUM(Planos!K2:K%d)" % (n + 1)),
        ("Human Correction Rate = (faltan+sobran+mal) / cotas revisadas", "=IF(B8=0,\"\",(B9+B10+B11)/B8)"),
    ]
    wr.append(["Métrica", "Valor"])
    for f in filas:
        wr.append(list(f))
    for c in wr[1]:
        c.font = BLANCO_BOLD
        c.fill = AZUL
    wr["B7"].number_format = "0.0%"
    wr["B12"].number_format = "0.0%"

    wb.save(SALIDA)
    print(f"Hoja de verificación: {SALIDA} ({n} planos, {wc.max_row - 1} cotas)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
