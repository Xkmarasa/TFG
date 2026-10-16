"""Verdad de terreno (E-093, PyMuPDF; solo investigación): textos (de cota o notas) que pisan un símbolo de rugosidad
dibujado, es decir, su trazo (triángulo y barra) o su texto «Ra …». Usa las posiciones de posiciones_simbolos.ps1 para
encontrar el trazo de cada símbolo. Uso: verdad_textos_sobre_simbolos.py <carpeta> <simbolos.csv>"""
import glob
import os
import re
import sys

import fitz

src = open(os.path.join(os.path.dirname(__file__), 'medir_simbolos.py'), encoding='utf-8').read().split('grupos = collections')[0]
g = {}
exec(src, g)
PT = g['PT']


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


pdfs = {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))}
datos = {}
for plano, p in pdfs.items():
    pg = fitz.open(p)[0]
    trazos = []
    for d in pg.get_drawings():
        if abs((d.get('width') or 0) - 0.72) < 0.02:
            segs = [(it[1].x / PT, 29.7 - it[1].y / PT, it[2].x / PT, 29.7 - it[2].y / PT) for it in d['items'] if it[0] == 'l']
            if segs:
                trazos.append(segs)
    textos = []
    for b in pg.get_text('dict')['blocks']:
        for ln in b.get('lines', []):
            for sp in ln['spans']:
                t = sp['text'].strip()
                if t:
                    x0, y0, x1, y1 = sp['bbox']
                    textos.append((t, (x0 / PT + 0.035, x1 / PT - 0.035, 29.7 - y1 / PT + 0.106, 29.7 - y0 / PT - 0.106)))
    datos[plano] = (trazos, textos)

casos = set()
for plano, x, y, pts, texto in g['leer_csv'](sys.argv[2]):
    if plano not in datos or abs(x - 21.499) < 0.01 and abs(y - 5.6) < 0.01:
        continue
    trazos, textos = datos[plano]
    cand = []
    for segs in trazos:
        vert = [(s[0], s[1]) for s in segs] + [(s[2], s[3]) for s in segs]
        if min((a - x) ** 2 + (b - y) ** 2 for a, b in vert) > 0.04:
            continue
        if any(min((a - nx) ** 2 + (b - ny) ** 2 for a, b in vert) < 0.0004 for nx, ny in pts) and len(segs) <= 2:
            continue
        cand.append(segs)
    if not cand:
        continue
    simbolo = max(cand, key=len)
    ra = [c for t, c in textos if t == texto]
    ra = min(ra, key=lambda c: ((c[0] + c[1]) / 2 - x) ** 2 + ((c[2] + c[3]) / 2 - y) ** 2) if ra else None
    for t, c in textos:
        if t == texto or re.fullmatch(r'[A-Z]-[A-Z]', t):
            continue
        if any(toca_seg(c, s) for s in simbolo) or ra and c[0] < ra[1] and c[1] > ra[0] and c[2] < ra[3] and c[3] > ra[2]:
            casos.add((plano, t))
print(f'{len({p for p, _ in casos})} planos con un texto sobre un símbolo')
for c in sorted(casos):
    print('  ', c)
