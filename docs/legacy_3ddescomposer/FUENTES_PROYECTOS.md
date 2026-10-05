# FUENTES_PROYECTOS.md — registro de fuentes fiables (87ª-tervicies, 2026-07-27)

| # | Fuente | Acceso | Integración |
|---|---|---|---|
| 1 | **Autodesk oficial** — vía RÁPIDA: «Inventor Sample Files» de Autodesk Support (⭐ Inventor 2022 Sample Files.zip ~480 MB + Car_Seat/Fishing_Rod/Inkjet_Printer/BrewMain, todos con .idw; SIN login) → extraer a `...\Inventor 2027\Samples\` o `AutodeskEdu_staging\`. Education/Certification (login) = ampliación | PÚBLICO (Support) / login (Edu) | `--indexar`→`--decisiones`→`--minar-decisiones --fuente AutodeskEdu`→`--fusionar-politicas`. ¡.idw = VALOR PLENO! ⚠️ El ZIP «Punchtool» NO vale (punzones sin planos, verificado 87ª-quatervicies) |
| 2 | **SolidWorks Education/CSWA-CSWP** (solidworks.com/certification, /education) | LOGIN → manual | Solo censo hasta el lector SolidWorks (PENDIENTES §F19); PDFs → `--evaluar-documentacion --fuente SolidWorksEdu` |
| 3 | **Siemens NX Academic** (siemens.com/learning-advantage, plm.automation.siemens.com/global/en/academic) | LOGIN → manual | Como #2 (sin lector NX); PDFs por el cauce documental |
| 4 | **NASA NTRS** (ntrs.nasa.gov) — **API INTEGRADA** | `--descubrir-documentacion "<query>" --repositorio nasa` | Pre-score EN/ES; PDFs públicos → cauce documental `--fuente NASA` |
| 4b | NIST (nist.gov/services-resources/software) · DTIC (discover.dtic.mil) | APIs distintas | PENDIENTES §F22 |
| 5 | **RIUNET (UPV)** · **UPCommons (UPC)** — **INTEGRADAS** (DSpace 7) | `--repositorio riunet|upcommons` | Operativas (corpus real: 5 PDF) |
| 5b | UPM (oa.upm.es) — EPrints, API distinta · repos latinoamericanos | PENDIENTES §F22 | — |

**Regla común**: cada fuente = su `--fuente <corpus>` (Source Manager) → la raíz del delineante
JAMÁS se toca; consenso vía `--fusionar-politicas`. Licencias/términos de cada portal: revisar
antes de usar para entrenamiento (los oficiales #1-#3 suelen restringir redistribución).
