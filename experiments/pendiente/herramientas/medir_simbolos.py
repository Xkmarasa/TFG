"""Medida (E-093, PyMuPDF; solo investigación): dónde dibuja Inventor el texto de cada símbolo de rugosidad respecto a su
posición (Position de la API). Cruza el CSV de posiciones_simbolos.ps1 con los textos «Ra …» de los PDF y da, por tipo
de símbolo, el desplazamiento de la caja del texto (cm). Uso: medir_simbolos.py <carpeta de planos> <simbolos.csv>"""
import collections
import glob
import os
import statistics
import sys

import fitz

PT = 1190.55 / 42.0


def num(a, b):
    return float(f'{a}.{b}')


def leer_csv(ruta):
    filas = []
    for i, l in enumerate(open(ruta, encoding='utf-8')):
        if i == 0 or not l.strip():
            continue
        plano, x, y, nodos, texto = l.rstrip('\n').split(';')
        pts = []
        for n in nodos.split():
            t = n.split(',')
            pts.append((num(t[0], t[1]), num(t[2], t[3])))
        filas.append((plano, float(x.replace(',', '.')), float(y.replace(',', '.')), pts, texto.strip()))
    return filas


pdfs = {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))}
spans_cache = {}


def spans(plano):
    if plano not in spans_cache:
        pg = fitz.open(pdfs[plano])[0]
        l = []
        for b in pg.get_text('dict')['blocks']:
            for ln in b.get('lines', []):
                for sp in ln['spans']:
                    t = sp['text'].strip()
                    if t.startswith('Ra '):
                        x0, y0, x1, y1 = sp['bbox']
                        l.append((t, x0 / PT, x1 / PT, 29.7 - y1 / PT, 29.7 - y0 / PT))
        spans_cache[plano] = l
    return spans_cache[plano]


grupos = collections.defaultdict(list)
for plano, x, y, pts, texto in leer_csv(sys.argv[2]):
    if plano not in pdfs:
        continue
    cands = [s for s in spans(plano) if s[0] == texto] or spans(plano)
    if not cands:
        continue
    s = min(cands, key=lambda s: ((s[1] + s[2]) / 2 - x) ** 2 + ((s[3] + s[4]) / 2 - y) ** 2)
    if pts:
        dx = pts[-1][0] - pts[0][0]; dy = pts[-1][1] - pts[0][1]
        tipo = 'directriz ' + ('hacia la derecha' if dx > 0 else 'hacia la izquierda') + (' y arriba' if dy > 0 else ' y abajo')
    elif abs(x - 21.499) < 0.01 and abs(y - 5.6) < 0.01:
        tipo = 'general'
    else:
        tipo = 'sobre la superficie'
    grupos[tipo].append((s[1] - x, s[2] - x, s[3] - y, s[4] - y, plano))

for tipo, v in sorted(grupos.items()):
    def r(i):
        return round(min(a[i] for a in v), 2), round(statistics.median(a[i] for a in v), 2), round(max(a[i] for a in v), 2)
    print(f'{tipo}: {len(v)} símbolos; texto (mín, mediana, máx) x0 {r(0)} x1 {r(1)} y0 {r(2)} y1 {r(3)}')
