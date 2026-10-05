# FICHAS DE LOS 5+1 CANARIOS — el experimento de la 11ª entrega (99ª, 2026-08-03)

> **El lado MOTOR está pre-rellenado desde las corridas reales** (A = `20260803_111747`, estado
> experimental sin tabla · B = `20260803_113530`, P1.b anillo). **El lado del DELINEANTE (§1
> humano y §7) es tuyo** — y la §7 es la que importa: no «¿dónde está mal esta cota?» sino
> **«antes de colocar nada, yo habría…»**. ~~El humano del canario está pendiente de re-extraer
> con orientaciones.~~ ✅ **RE-EXTRAÍDO (30ª, 06-08)** — deuda declarada desde la 28ª, cerrada;
> copia de los ficheros anteriores en `backup/decisions_humanas_20260806/`.
>
> ## ⭐⭐ LAS ORIENTACIONES DEL HUMANO, POR FIN LEGIBLES (canario 14142)
>
> | Plano | Humano: nº y CUÁLES | Motor |
> |---|---|---|
> | **P008** (chapa Bent) | **4** — `Bottom · Front · X- · Z-` | 2 — `Front · Right` |
> | **P018** | 3 — `Front · Right · Y+` | — |
> | **P004** (Bent) | 3 — `Front · Left · Y-` | — |
> | **P002** (Bent, rolada) | 3 — `Back · Front · Y-` | — |
> | **P011** (Bent) | 2 — `Right · Y-` | 2 — `Front · Right` |
> | **P014** | 1 — `Z-` | — |
> | E01 · E02 · Conjunto | 2 — `Front · Top` | — |
> | E03 | 2 — `Bottom · Front` | — |
>
> 🔴 **CUIDADO AL LEER ESTA TABLA — son DOS VOCABULARIOS, no dos estilos de dibujo.** La lectura
> tentadora («el delineante usa vistas que el motor ni sabe nombrar») **es FALSA**, y estuvo a
> punto de dirigir un diseño. La causa está en `SnapshotReader.OrientationOf`: Inventor solo
> devuelve `kFrontViewOrientation`&co. para vistas con orientación EXPLÍCITA; para una vista
> **PROYECTADA** —que es como el delineante hace su 2ª y 3ª ortogonal— devuelve
> `kArbitraryViewOrientation` y el lector cae al **eje dominante de la mirada**. El motor crea
> cada ortogonal como vista BASE, así que sale 100 % canónico (45 de 45) frente al 35 % del
> humano. **Comparar `Front,Right` contra `Right,Y-` cara a cara no significa nada.**
>
> ✅ **El terreno donde SÍ son comparables es el EJE de modelo** (convención ya compartida por
> `HoleViewSelector`/`BendViewSelector`: Z⇒Top · Y⇒Front · X⇒Right), implementado en
> `Core/Drafting/ViewOrientationVocabulary` con sus tests. Bajados al eje:
> · **P011**: motor `Front·Right` y humano `Right·Y-` **cubren LOS MISMOS DOS EJES (X e Y)** —
>   no eran dos planos distintos, era el mismo reparto con dos nombres.
> · **P008**: 4 ortogonales humanas pero **solo 3 EJES** (`Bottom` y `Z-` comparten el Z) — el
>   recuento crudo exageraba la distancia con el motor.
> ⚠️ **El signo NO se afirma** (D7): que una proyectada mire `X+` o `X-` depende del lado al que
> se arrastró, y deducir de ahí «es la Right y no la Left» sería inventar.

---

## P010 — Tapa secundaria (chapa) · EL PLANO DE LA COMPOSICIÓN

1. **COMPOSICIÓN** motor: Desarrollo + Isométrica plegada (chapa) · humano: ⬜ *(re-extraer)* · ¿coinciden?: ⬜
2. **VISTAS** declaradas: (chapa: sin ViewPlan de taladros) · Required ⬜ · Forbidden ⬜
3. **COTAS** motor: retrieved=13 · borradas: 1× referencia '(469,00)' · 1× degenerada · finales 16 (5 a detalle) — *el motor GENERA más de lo que recupera*
4. **DETALLES** A: distancias 46,8·65,4·47,5 cm (esquina lejana) → **B: 7,1·12,3·10,8** (anillo) · zona humana ⬜
5. **HOJA**: InfoZone AUSENTE (franja huérfana) · el layout la ocupó y cruzó (94→75 sin tabla)
6. **LAYOUT** A: score 75 · cruces 10 · solapes 2 · leader_max 101,7* · sep 9,8 → **B: 84 · 6 · leader 185,7†· sep 0,6 ⚠️**
   *(† la vuelta final de B mide distinto por composición distinta — ver corridas)*
7. **DECISIÓN DEL DELINEANTE**: ⬜ *«Antes de colocar nada habría…»*

## P004 — hoja/escala

1-2. COMPOSICIÓN/VISTAS: ⬜ humano | 3. COTAS: retrieved=0 (¡todo generado!) | 4. DETALLES: — |
5. HOJA: ⬜ | 6. LAYOUT: 94 · 1 cruce · leader_max 77,7 · sep 17,4 | 7. ⬜

## P011 y P016 — donde QUITAR la tabla llevó a 100

- P011: score **100** · 0 cruces · sep 107,4 (¡holgura enorme sin tabla!) · retrieved=0
- P016: score **100** · 0 cruces · sep 38,7 · retrieved=6 · borrada 1 referencia
- Pregunta §7 para ambos: ⬜ *¿qué hacía la tabla ahí — y qué haría el delineante con esa franja?*

## P019 — el limpio

6. LAYOUT: 100 · 0 cruces · 0 solapes · sep 27,3 · retrieved=8 sin borrados. §7: ⬜ *¿qué decidió
bien el sistema sin saberlo?*

## P100 — el de taladros (y la joya de la REPETICIÓN)

2. VISTAS: `[ViewPlan] Required:Top (1/1 taladros redondos)` — declarado, no impuesto
3. **COTAS: retrieved=21 · borradas: 14× «repetida entre vistas» + 6× referencia** — ⭐ el 67 % de
   lo recuperado se tira por repetición: LA evidencia por-plano de `RepetitionPolicy` (el humano
   repite 37 %; aquí el motor elimina TODA repetición)
6. LAYOUT: 100 · 0 cruces · leader 56,6 · sep 10,8. §7: ⬜ *¿cuáles de esas 14 repetidas habría
   CONSERVADO el delineante, y en qué vista?*

### 🧭 P100 = CANARIO DE COMPOSICIÓN (17ª entrega) — el triple cruce

| | Motor HOY (`_134224`/`_142824`) | CompositionPlan (expresable ya, caso de suite) | Delineante |
|---|---|---|---|
| Composición | F+L+S+T + iso (rejilla completa; mutations=0 — nadie decidió, nadie recortó) | `Primary=Superior` · `Secondary=Frontal+Lateral(+Trasera?)` · `Aux=Isometrica` | ⬜ **SIN DATO**: 0 ficheros `*P100*` en `227_idw` — la columna la llena tu §7, no un fichero |
| Por qué cada vista | — (solo `[ViewPlan] Required:Top` declarado) | `Superior=define_holes` · `Frontal=define_form` · `Lateral=define_thickness` · `Isometrica=visual_reference` · Trasera **sin propósito asignable** → candidata a `Suppressed` SIN conflicto (nadie la exige) | ⬜ |
| Dominancia | ninguna (4 celdas iguales — la revisión humana ya dijo que la redonda debería mandar) | `WithPrimary("Superior")` — sin una sola coordenada | ⬜ |
| Cotas | 21 retrieved → 10 finales (14 repetidas fuera — 67 %) | (DimensionPlan, paso 10 del orden) | ⬜ ¿cuáles de las 14 conservaría y dónde? |

**🧮 Primera matriz REAL de P100** (corrida `20260804_091335`, `[Cobertura]` observacional):
`caracteristicas=4 · cubiertas=1 · sin_cubrir=3 [agujero Ø300 → Superior (Ø+posición) ·
envolvente X (316) · envolvente Z (316)]`. ⚠️ **Lectura con su refutación al lado**: el QA real
dice `cobertura_agujeros_pct: 100` — el «Ø300 sin cubrir» de la matriz v1 era el emparejamiento
solo-Ø ciego a las cotas RADIALES (R150). Corregido el mismo día (v1.1: valor o mitad-como-radio,
la evidencia lo declara); las filas de envolvente quedan como señal REAL a verificar en la
próxima corrida con la heurística nueva.

**🧭 Veredicto `[DimensionPlan]` de P100** (corrida `20260804_095532`, v1.1): re-lectura
confirmada — el Ø300 empareja como radio (parcial; falta solo la POSICIÓN, el bloqueo F5) y las
**envolventes X/Z (316 mm) siguen sin cota de tamaño total = 3 required planificadas**. Supresión
por información: `Superior: 4 cotas · NO suprimible (el agujero la exige)` ·
`Trasera: 1 cota · suprimible` · `Frontal: 3 cotas · suprimible` · `Lateral: 2 · suprimible` —
⚠️ con el límite declarado: la matriz aún no modela el espesor/forma de pieza no-chapa como
exigencia de vista, así que estos «suprimible» son de INFORMACIÓN MODELADA, no veredictos
ejecutables; tu §7 sigue siendo la columna que falta.

**Las preguntas de composición abiertas para el §7** (el humano las responde, el modelo ya puede
representarlas): ¿vista principal? · ¿qué vistas hacen falta para fabricar el anillo? · ¿cuáles
son solo auxiliares? · ¿qué detalles merecen ampliación? · ¿qué vistas sobran? · ¿dónde van las
ranuras? · ¿qué información dimensional pertenece a cada vista?
