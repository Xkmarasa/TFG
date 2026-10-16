"""Verdad de terreno (PDF de Inventor, PyMuPDF; solo investigación) para E-093: etiquetas de VISTA («A-A») con un texto o
una línea fina (0,72 pt: cotas, directrices y símbolos) encima. La línea se cruza con la etiqueta como segmento, no por su
caja (con la caja, una directriz en diagonal «tocaba» etiquetas que no toca). Uso: verdad_etiquetas_vista.py <carpeta>"""
import glob
import os
import re
import sys

import fitz

PT = 1190.55 / 42.0
VISTA = re.compile(r'[A-Z]-[A-Z]')


def toca_seg(c, s):
    x0, x1, y0, y1 = c
    ax, ay, bx, by = s
    t0, t1 = 0.0, 1.0
    dx, dy = bx - ax, by - ay
    for p, q in ((-dx, ax - x0), (dx, x1 - ax), (-dy, ay - y0), (dy, y1 - ay)):
        if abs(p) < 1e-12:
            if q < 0:
                return False
        else:
            t = q / p
            if p < 0:
                t0 = max(t0, t)
            else:
                t1 = min(t1, t)
    return t0 <= t1


def caja(b, sin_margen=True):
    x0, y0, x1, y1 = b
    if sin_margen:
        x0, x1, y0, y1 = x0 + 1, x1 - 1, y0 + 3, y1 - 3
    return (x0 / PT, x1 / PT, 29.7 - y1 / PT, 29.7 - y0 / PT)


n = 0
casos = []
for pdf in sorted(glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))):
    pg = fitz.open(pdf)[0]
    spans = [(sp['text'].strip(), caja(sp['bbox'])) for b in pg.get_text('dict')['blocks']
             for l in b.get('lines', []) for sp in l['spans'] if sp['text'].strip()]
    finos = [(it[1].x / PT, 29.7 - it[1].y / PT, it[2].x / PT, 29.7 - it[2].y / PT)
             for d in pg.get_drawings() if abs((d.get('width') or 0) - 0.72) < 0.02 for it in d['items'] if it[0] == 'l']
    for t, e in spans:
        if not VISTA.fullmatch(t):
            continue
        n += 1
        textos = [u for u, r in spans if r[0] < e[1] and r[1] > e[0] and r[2] < e[3] and r[3] > e[2] and not VISTA.fullmatch(u)]
        lineas = sum(1 for s in finos if toca_seg(e, s))
        if textos or lineas:
            casos.append((os.path.basename(pdf)[:-4], textos[:3], lineas))
print(f'{n} etiquetas de vista; {len(casos)} con algo encima')
for c in casos:
    print('  ', c)
