"""Medida (E-093, PyMuPDF; solo investigación): extensión del símbolo de rugosidad entero (triángulo y barra) respecto a su
posición, a partir del trazo del PDF que pasa por la posición (sin la directriz). Uso: medir_simbolo_entero.py <carpeta> <csv>"""
import collections
import glob
import os
import statistics
import sys

import fitz

src = open(os.path.join(os.path.dirname(__file__), 'medir_simbolos.py'), encoding='utf-8').read().split('grupos = collections')[0]
g = {}
exec(src, g)
PT = g['PT']
pdfs = {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))}
trazos = {}
for plano, p in pdfs.items():
    pg = fitz.open(p)[0]
    l = []
    for d in pg.get_drawings():
        if abs((d.get('width') or 0) - 0.72) < 0.02:
            segs = [(it[1].x / PT, 29.7 - it[1].y / PT, it[2].x / PT, 29.7 - it[2].y / PT) for it in d['items'] if it[0] == 'l']
            if segs:
                l.append(segs)
    trazos[plano] = l

grupos = collections.defaultdict(list)
for plano, x, y, pts, texto in g['leer_csv'](sys.argv[2]):
    if plano not in trazos or abs(x - 21.499) < 0.01 and abs(y - 5.6) < 0.01:
        continue
    apoyado = len(pts) >= 2 and abs(pts[-1][0] - pts[0][0]) < 0.05 and abs(pts[-1][1] - pts[0][1]) < 0.05
    # el trazo del símbolo: tiene un vértice a menos de 2 mm de la posición y no es la directriz (no pasa por sus nodos)
    cand = []
    for segs in trazos[plano]:
        vert = [(s[0], s[1]) for s in segs] + [(s[2], s[3]) for s in segs]
        if min((a - x) ** 2 + (b - y) ** 2 for a, b in vert) > 0.04:
            continue
        if any(min((a - nx) ** 2 + (b - ny) ** 2 for a, b in vert) < 0.0004 for nx, ny in pts) and len(segs) <= 2:
            continue
        cand.append(segs)
    if not cand:
        continue
    segs = max(cand, key=len)
    xs = [v for s in segs for v in (s[0], s[2])]
    ys = [v for s in segs for v in (s[1], s[3])]
    tipo = 'girado' if apoyado and plano.startswith('EJE') else 'normal'
    grupos[tipo].append((min(xs) - x, max(xs) - x, min(ys) - y, max(ys) - y))
for tipo, v in grupos.items():
    def r(i):
        return round(min(a[i] for a in v), 2), round(statistics.median(a[i] for a in v), 2), round(max(a[i] for a in v), 2)
    print(f'{tipo}: {len(v)} símbolos; trazo (mín, mediana, máx) x0 {r(0)} x1 {r(1)} y0 {r(2)} y1 {r(3)}')
