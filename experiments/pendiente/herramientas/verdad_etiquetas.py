"""Verdad de terreno (PDF de Inventor, PyMuPDF; solo investigación): etiquetas de corte con un texto o una línea fina de
cota (0,72 pt) encima. Uso: verdad_etiquetas.py <carpeta de planos generados>"""
import glob
import os
import re
import sys

import fitz

ETQ = re.compile(r'[A-Z] / \.[A-Z]\d+')
n = 0
casos = []
for pdf in sorted(glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))):
    pg = fitz.open(pdf)[0]
    spans = [(sp['text'].strip(), fitz.Rect(sp['bbox'])) for b in pg.get_text('dict')['blocks']
             for l in b.get('lines', []) for sp in l['spans'] if sp['text'].strip()]
    finos = [fitz.Rect(min(it[1].x, it[2].x), min(it[1].y, it[2].y), max(it[1].x, it[2].x) + 0.01, max(it[1].y, it[2].y) + 0.01)
             for d in pg.get_drawings() if abs((d.get("width") or 0) - 0.72) < 0.02 for it in d['items'] if it[0] == 'l']
    for t, e in spans:
        if not ETQ.fullmatch(t):
            continue
        n += 1
        e2 = fitz.Rect(e.x0 + 1, e.y0 + 3, e.x1 - 1, e.y1 - 3)   # sin los márgenes de la fuente
        textos = [u for u, r in spans if r.intersects(e2) and not ETQ.fullmatch(u)]
        lineas = sum(1 for r in finos if r.intersects(e2))
        if textos or lineas:
            casos.append((os.path.basename(pdf)[:-4], textos[:3], lineas))
print(f'{n} etiquetas; {len(casos)} con algo encima')
for c in casos:
    print('  ', c)
