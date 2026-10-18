"""Evalúa, sin Inventor (PyMuPDF; solo investigación), el modelo de la caja del texto de los símbolos de rugosidad (E-093)
frente a la verdad del PDF: líneas finas (0,72 pt) y textos que pisan el texto «Ra …» dibujado. Las posiciones de los
símbolos salen de posiciones_simbolos.ps1. Compara la caja de antes (aproximada) con la medida.
Uso: evaluar_modelo_simbolos.py <carpeta de planos> <simbolos.csv>"""
import glob
import os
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


def toca(a, b):
    return a[0] < b[1] and a[1] > b[0] and a[2] < b[3] and a[3] > b[2]


def antes(x, y, pts):
    return (x - 0.1, x + 1.6, y - 0.1, y + 0.7)


def medida(x, y, pts):
    sobre_superficie = len(pts) >= 2 and abs(pts[-1][0] - pts[0][0]) < 0.05 and abs(pts[-1][1] - pts[0][1]) < 0.05
    girado = sobre_superficie and EN_ARISTA_INFERIOR.get((round(x, 2), round(y, 2)), False)
    return (x - 2.52, x - 1.22, y - 1.07, y - 0.81) if girado else (x + 1.06, x + 2.36, y + 0.80, y + 1.06)


EN_ARISTA_INFERIOR = {}
geom = {}
for plano, p in {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(sys.argv[1], '*', '*', '*.pdf'))}.items():
    pg = fitz.open(p)[0]
    lineas, textos = [], []
    for d in pg.get_drawings():
        if abs((d.get('width') or 0) - 0.72) < 0.02:
            for it in d['items']:
                if it[0] == 'l':
                    lineas.append((it[1].x / PT, 29.7 - it[1].y / PT, it[2].x / PT, 29.7 - it[2].y / PT))
    for b in pg.get_text('dict')['blocks']:
        for ln in b.get('lines', []):
            for sp in ln['spans']:
                t = sp['text'].strip()
                if t:
                    x0, y0, x1, y1 = sp['bbox']
                    textos.append((t, (x0 / PT + 0.035, x1 / PT - 0.035, 29.7 - y1 / PT + 0.106, 29.7 - y0 / PT - 0.106)))
    geom[plano] = (lineas, textos)

filas = g['leer_csv'](sys.argv[2])
# Girado: en los planos generados, el símbolo apoyado en la superficie bajo la silueta inferior (su texto queda por
# debajo de la posición). Para no usar la verdad, se decide con la vista: la arista está en la mitad inferior de la vista
# si el texto de la silueta… aquí se toma de la geometría del PDF: hay contorno de la pieza por encima y no por debajo.
for plano, x, y, pts, texto in filas:
    if not (len(pts) >= 2 and abs(pts[-1][0] - pts[0][0]) < 0.05):
        continue
    lineas = geom[plano][0]
    arriba = any(abs(s[0] - s[2]) < 0.01 and min(s[1], s[3]) > y + 0.05 and min(s[1], s[3]) < y + 3 and abs(s[0] - pts[0][0]) < 2 for s in lineas)
    EN_ARISTA_INFERIOR[(round(x, 2), round(y, 2))] = arriba

res = {'antes': [0, 0, 0], 'medida': [0, 0, 0]}   # aciertos, de más, se escapan (por símbolo)
for plano, x, y, pts, texto in filas:
    if plano not in geom or abs(x - 21.499) < 0.01 and abs(y - 5.6) < 0.01:
        continue   # el símbolo general de la nota no tiene directriz ni cotas cerca
    lineas, textos = geom[plano]
    reales = [c for t, c in textos if t == texto]
    if not reales:
        continue
    real = min(reales, key=lambda c: ((c[0] + c[1]) / 2 - x) ** 2 + ((c[2] + c[3]) / 2 - y) ** 2)
    propias = {s for s in lineas if any(abs(s[0] - a) < 0.02 and abs(s[1] - b) < 0.02 or abs(s[2] - a) < 0.02 and abs(s[3] - b) < 0.02 for a, b in pts)}
    def pisado(c):
        return any(toca_seg(c, s) for s in lineas if s not in propias) or any(toca(c, o) for t, o in textos if o != real)
    verdad = pisado(real)
    if verdad and '--lista' in sys.argv:
        print('   pisado:', plano, texto)
    for nombre, f in (('antes', antes), ('medida', medida)):
        m = pisado(f(x, y, pts))
        if m and verdad:
            res[nombre][0] += 1
        elif m:
            res[nombre][1] += 1
        elif verdad:
            res[nombre][2] += 1
print('símbolos con algo encima del texto según el PDF:', sum(1 for _ in ()) or '(ver aciertos + se escapan)')
for k, (a, m, e) in res.items():
    print(f'{k}: aciertos {a}, de más {m}, se escapan {e}')
