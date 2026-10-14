"""Medida (investigación, PyMuPDF): dónde pone Inventor las etiquetas de las líneas de corte respecto a sus extremos.
Para cada PDF: extremos gruesos de la línea de corte (trazos de 3,42 pt), etiquetas «X / .Zn» y su desplazamiento en cm
respecto al extremo exterior más cercano, en el sistema de la línea (a lo largo, hacia dentro; y perpendicular)."""
import collections
import glob
import os
import re
import statistics
import sys

import fitz

PT = 1190.55 / 42.0   # pt por cm (A3 apaisado)
filas = []
for pdf in sorted(glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))):
    pg = fitz.open(pdf)[0]
    gruesos = []
    for d in pg.get_drawings():
        if abs((d.get('width') or 0) - 3.42) < 0.05:
            for it in d['items']:
                if it[0] == 'l':
                    gruesos.append((it[1].x, it[1].y, it[2].x, it[2].y))
    if len(gruesos) < 2:
        continue
    etiquetas = []
    for b in pg.get_text('dict')['blocks']:
        for l in b.get('lines', []):
            for sp in l['spans']:
                if re.fullmatch(r'[A-Z] / \.[A-Z]\d+', sp['text'].strip()):
                    etiquetas.append(sp['bbox'])
    # extremos: de cada par de tramos gruesos colineales, el punto más alejado del otro tramo
    for g in gruesos:
        otros = [o for o in gruesos if o != g and (abs(o[1] - g[1]) < 0.5 and abs(o[3] - g[3]) < 0.5 or abs(o[0] - g[0]) < 0.5 and abs(o[2] - g[2]) < 0.5)]
        if not otros:
            continue
        o = otros[0]
        horizontal = abs(g[1] - g[3]) < 0.5
        mo = ((o[0] + o[2]) / 2, (o[1] + o[3]) / 2)
        pts = [(g[0], g[1]), (g[2], g[3])]
        ext = max(pts, key=lambda p: (p[0] - mo[0]) ** 2 + (p[1] - mo[1]) ** 2)
        ins = min(pts, key=lambda p: (p[0] - mo[0]) ** 2 + (p[1] - mo[1]) ** 2)
        dirx, diry = (ins[0] - ext[0]), (ins[1] - ext[1])
        n = (dirx ** 2 + diry ** 2) ** 0.5
        dirx, diry = dirx / n, diry / n
        if not etiquetas:
            continue
        e = min(etiquetas, key=lambda b: ((b[0] + b[2]) / 2 - ext[0]) ** 2 + ((b[1] + b[3]) / 2 - ext[1]) ** 2)
        # caja de la etiqueta en el sistema de la línea: a lo largo (hacia dentro) y perpendicular (cm, + = arriba o derecha en la hoja)
        xs = [e[0], e[2]]; ys = [e[1], e[3]]
        def loc(x, y):
            dx, dy = (x - ext[0]) / PT, -(y - ext[1]) / PT   # y de la hoja hacia arriba
            a = dx * dirx + dy * (-diry)
            perp = dx if not horizontal else dy
            return a, perp
        cs = [loc(x, y) for x in xs for y in ys]
        a0, a1 = min(c[0] for c in cs), max(c[0] for c in cs)
        p0, p1 = min(c[1] for c in cs), max(c[1] for c in cs)
        filas.append((os.path.basename(pdf), 'H' if horizontal else 'V', round(a0, 2), round(a1, 2), round(p0, 2), round(p1, 2)))

por = collections.defaultdict(list)
for f in filas:
    por[(f[0][:3], f[1])].append(f)
for k, v in sorted(por.items()):
    print(k, len(v), 'a lo largo', round(min(x[2] for x in v), 2), round(max(x[3] for x in v), 2),
          'perp', round(min(min(x[4], -x[5]) if abs(x[4]) > abs(x[5]) else x[4] for x in v), 2), sorted(set((x[4], x[5]) for x in v))[:6])
print(len(filas), 'extremos medidos')
