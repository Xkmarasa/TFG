"""Compara la legibilidad de dos revisiones (--revisar) de los mismos planos: puntuación y errores por familia, y los
planos que cambian con sus errores nuevos o desaparecidos. Uso: comparar_rev.py <rev_antes> <rev_despues>"""
import collections
import glob
import json
import os
import sys

A, B = sys.argv[1], sys.argv[2]


def leer(d):
    r = {}
    for f in glob.glob(os.path.join(d, '*.revision.json')):
        j = json.load(open(f, encoding='utf-8'))
        leg = j['hojas'][0]['legibilidad']
        r[j['plano']] = (leg['Puntuacion'], leg['Errores'], [i for i in leg['Incidencias'] if i.startswith('Error')])
    return r


a, b = leer(A), leer(B)
fam = collections.defaultdict(collections.Counter)
cambios = []
for p in sorted(set(a) & set(b)):
    k = fam[p[:3]]
    (pa, ea, ia), (pb, eb, ib) = a[p], b[p]
    k['planos'] += 1; k['antes'] += pa; k['despues'] += pb; k['err_a'] += ea; k['err_b'] += eb
    k['con_a'] += ea > 0; k['con_b'] += eb > 0
    k['mejor'] += pb > pa; k['peor'] += pb < pa
    if ia != ib:
        cambios.append((p, pa, pb, [x[:110] for x in ib if x not in ia], [x[:110] for x in ia if x not in ib]))
print('| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |')
print('|---|---|---|---|---|---|')
t = collections.Counter()
for n, k in sorted(fam.items()):
    t.update(k)
    print(f"| {n} | {k['planos']} | {k['antes'] / k['planos']:.1f} → {k['despues'] / k['planos']:.1f} | {k['err_a']} → {k['err_b']} | {k['con_a']} → {k['con_b']} | {k['mejor']} / {k['planos'] - k['mejor'] - k['peor']} / {k['peor']} |")
print(f"| **Total** | {t['planos']} | {t['antes'] / t['planos']:.1f} → {t['despues'] / t['planos']:.1f} | {t['err_a']} → {t['err_b']} | {t['con_a']} → {t['con_b']} | {t['mejor']} / {t['planos'] - t['mejor'] - t['peor']} / {t['peor']} |")
print()
for c in cambios:
    print(c[0], c[1], '→', c[2], 'nuevos:', c[3], 'quitados:', c[4])
