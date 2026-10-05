# COSECHA_DOCUMENTAL.md — estado del corpus documental por familia

> Registro vivo de la adquisición PDME (87ª-octodecies/novodecies, 2026-07-27). Staging:
> `C:\Users\jordinana\Desktop\Camarasa\TFG_staging\<Familia>\<Proyecto>\`. Candidatos por familia en
> `cand_<Familia>.csv` (pre-score ≥80). El descargador acepta `--familia` para acumular por familia.

## Estado por familia

| Familia | Candidatos ≥80 | Descargados | Notas |
|---|---|---|---|
| DisenoMecanico | 6 (consulta «máquina») | **1 REAL**: «Prensa de dos rodillos para briquetas» (16,8 MB, 320 págs, 23 normas, score 55/Revisar) | El resto EMBARGADO |
| Estructuras | 6 (consulta «estructura metálica nave») | 0 | Embargos; RIUNET 2018-2021 mayormente restringido |
| Tolvas | pocos ≥80 (nicho) | 0 | Hay material en Revisar (silo atornillado 2004, UPCommons) — bajar el umbral a ≥20 aquí |
| Depositos | pendiente re-consulta | 0 | La sesión sufrió el bloqueo del CSV (abajo) |

## Realidad del ACCESO RESTRINGIDO (esperada y gestionada)

- **La mayoría de TFG recientes están embargados** (RIUNET/UPCommons devuelven HTML de login con
  HTTP 200): la firma `%PDF` del descargador los descarta LIMPIAMENTE (0 ficheros corruptos).
- Tasa observada: ~1 PDF real por cada ~15 candidatos. **Consultas 2000-2015 abren más.**
- La licencia de cada ítem descargado debe revisarse antes de usarlo para entrenar.

## Incidencia operativa (aprendida)

`documentacion-candidatos.csv` (raíz) se REESCRIBE en cada `--descubrir-documentacion`; si está
abierto en Excel/otro proceso, la escritura falla y el CSV VIEJO contamina la siguiente descarga
(pasó: 4 familias bajaron el mismo TFG; deduplicado). **Cerrar el CSV antes de descubrir**, o pasar
las cosechas por `cand_<Familia>.csv` del staging.

## Cómo continuar la acumulación (receta por familia)

```
--descubrir-documentacion "<consulta familia>" --repositorio riunet|upcommons --max 10
   → filtrar ≥80 (o ≥20 en familias nicho) → cand_<Familia>.csv
--descargar-documentacion cand_<Familia>.csv TFG_staging --familia <Familia>
--evaluar-documentacion TFG_staging --fuente Universidades
--fusionar-politicas politicas.json TFG_staging/politicas.json
```
Meta: ≥8 proyectos aceptados por familia (MinSupport del miner) para políticas documentales estables.

## Cosecha AutodeskEdu (87ª-quatervicies)

| Estado | Detalle |
|---|---|
| Punchtool ZIP | ❌ descartado (16 punzones .ipt, 0 planos) |
| ZIPs correctos | ⭐ Inventor 2022 Sample Files (~480 MB) + Car_Seat + Fishing_Rod + Inkjet_Printer + BrewMain — PENDIENTE de descarga del usuario (público, sin login) |
| Cadena | Lista: indexar → decisiones → minar --fuente AutodeskEdu → fusionar vs canon |

**Actualización (87ª-quatervicies-bis)**: Samples EXTRAÍDOS y censados — 861 MB, 9 proyectos,
**4 Aceptar** (autodesk_inventor_2022_samples calidad 100: 251 iam + 971 ipt + 68 planos ·
Brewmain 90 · Fishing Rod 90 · Inkjet Printer 90). Corpus AutodeskEdu LISTO para `--decisiones`.
