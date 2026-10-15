"""Evalúa, sin Inventor, un modelo de zonas de etiquetas de corte (E-092) contra la geometría de los PDF (PyMuPDF; solo
investigación). Para cada plano: extremos de la línea de corte (trazos de 3,42 pt), etiquetas reales («X / .Zn»), líneas
de cota (0,72 pt) y textos. La «verdad» es lo que toca la etiqueta real (su caja sin los márgenes de la fuente); el
modelo, lo que tocan sus cajas. Uso: evaluar_modelo_etiquetas.py <carpeta de planos generados>"""
import glob
import os
import re
import sys

import fitz

PT = 1190.55 / 42.0
ETQ = re.compile(r'[A-Z] / \.[A-Z]\d+')


def cm(x, y):
    return x / PT, 29.7 - y / PT


def toca_seg(c, s):
    """¿El segmento s=(x1,y1,x2,y2) toca la caja c=(x0,x1,y0,y1)? (recorte de Liang-Barsky)"""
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


def toca_caja(a, b):
    return a[0] < b[1] and a[1] > b[0] and a[2] < b[3] and a[3] > b[2]


def modelo(a, b, centro, P):
    """Port de Planos.Geometria.EtiquetaCorte.Cajas con los parámetros P."""
    cajas = []
    horizontal = abs(b[0] - a[0]) >= abs(b[1] - a[1])
    lados = []
    if centro is not None:
        perp = centro[1] - (a[1] + b[1]) / 2 if horizontal else centro[0] - (a[0] + b[0]) / 2
        if abs(perp) > 1.0:
            lados.append(1 if perp > 0 else -1)
    if not lados:
        lados = P['dudoso_h'] if horizontal else P['dudoso_v']
    for q, otro in ((a, b), (b, a)):
        hacia = (1 if otro[0] > q[0] else -1) if horizontal else (1 if otro[1] > q[1] else -1)
        for s in lados:
            if horizontal:
                xa, xb = q[0] + hacia * P['h_a'][0], q[0] + hacia * P['h_a'][1]
                ya, yb = q[1] + s * P['h_p'][0], q[1] + s * P['h_p'][1]
            else:
                xa, xb = q[0] + s * P['v_p'][0], q[0] + s * P['v_p'][1]
                ya, yb = q[1] + hacia * P['v_a'][0], q[1] + hacia * P['v_a'][1]
            cajas.append((min(xa, xb), max(xa, xb), min(ya, yb), max(ya, yb)))
    return cajas


def planos(carpeta):
    for pdf in sorted(glob.glob(os.path.join(carpeta, '*', '*', '*.pdf'))):
        pg = fitz.open(pdf)[0]
        gruesos, lineas = [], []
        for d in pg.get_drawings():
            w = d.get('width') or 0
            for it in d['items']:
                if it[0] != 'l':
                    continue
                (x1, y1), (x2, y2) = cm(it[1].x, it[1].y), cm(it[2].x, it[2].y)
                if abs(w - 3.42) < 0.05:
                    gruesos.append((x1, y1, x2, y2))
                elif abs(w - 0.72) < 0.02:
                    lineas.append((x1, y1, x2, y2))
        if len(gruesos) < 2:
            continue
        spans = []
        for b in pg.get_text('dict')['blocks']:
            for l in b.get('lines', []):
                for sp in l['spans']:
                    t = sp['text'].strip()
                    if t:
                        x0, y0, x1, y1 = sp['bbox']
                        (ax, ay), (bx, by) = cm(x0 + 1, y1 - 3), cm(x1 - 1, y0 + 3)   # sin los márgenes de la fuente
                        spans.append((t, (ax, bx, ay, by)))
        etiquetas = [c for t, c in spans if ETQ.fullmatch(t)]
        textos = [(t, c) for t, c in spans if not ETQ.fullmatch(t) and not re.fullmatch(r'[A-Z]-[A-Z]', t)]
        vista = [c for t, c in spans if re.fullmatch(r'[A-Z]-[A-Z]', t)]
        centro = ((vista[0][0] + vista[0][1]) / 2, (vista[0][2] + vista[0][3]) / 2 + 2.0) if vista else None
        # extremos: los dos tramos gruesos colineales más alejados
        g = sorted(gruesos, key=lambda s: (round(s[0], 1), round(s[1], 1)))
        a, b = g[0], g[-1]
        pts = [(a[0], a[1]), (a[2], a[3]), (b[0], b[1]), (b[2], b[3])]
        pa, pb = max(((p, q) for p in pts for q in pts), key=lambda pq: (pq[0][0] - pq[1][0]) ** 2 + (pq[0][1] - pq[1][1]) ** 2)
        yield os.path.basename(pdf)[:-4], pa, pb, centro, etiquetas, textos, lineas


def tocados(cajas, textos, lineas):
    t = {txt for txt, c in textos for k in cajas if toca_caja(c, k)}
    l = sum(1 for s in lineas for k in cajas if toca_seg(k, s))
    return t, l


if __name__ == '__main__':
    P = dict(dudoso_h=[-1], dudoso_v=[1], h_a=(-0.6, 1.55), h_p=(1.15, 1.7), v_a=(0.15, 0.85), v_p=(1.05, 3.25))
    for clave, valor in (a.split('=') for a in sys.argv[2:]):
        P[clave] = eval(valor)
    verdad = modelo_fp = modelo_fn = 0
    for nombre, pa, pb, centro, etiquetas, textos, lineas in planos(sys.argv[1]):
        tv, lv = tocados(etiquetas, textos, lineas)
        tm, lm = tocados(modelo(pa, pb, centro, P), textos, lineas)
        real = bool(tv or lv)
        marcado = bool(tm or lm)
        verdad += real
        modelo_fp += marcado and not real
        modelo_fn += real and not marcado
        if real or marcado:
            print(f'{nombre}: verdad textos={sorted(tv)} líneas={lv} | modelo textos={sorted(tm)} líneas={lm}')
    print(f'planos con algo sobre una etiqueta: {verdad}; el modelo marca de más {modelo_fp} y se le escapan {modelo_fn}')
