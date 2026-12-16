# AI for intelligent automation of manufacturing drawings

**Versión en español:** [README.md](README.md)

Final year project by **Xavier Camarasa**. It is a single project that counts for both of my universities:

| University | Programme | Project |
|---|---|---|
| **Universitat Politècnica de València (UPV)**, Valencia (Spain) | Bachelor's Degree in Computer Engineering | Bachelor's thesis (TFG) |
| **Technological University of the Shannon (TUS)**, Ireland | Software Design with AI and Cloud Computing | Final Year Project |

**Repository:** https://github.com/Xkmarasa/TFG (private)

A system for Autodesk Inventor that **generates dimensioned manufacturing drawings** of mechanical parts from the 3D model and **reviews existing drawings**. It justifies every dimension and every warning with the rule and the UNE-EN ISO standard behind it, measures the quality of each drawing and adapts to **each company's drafting style**, learned from a few of its drawings. Everything runs locally.

The project has **two separate parts**:

| | Academic part | Commercial part |
|---|---|---|
| **What it is** | Exploration, data extraction and decision-making | The final product |
| **Purpose** | This is what UPV and TUS assess | The industrial application of the results |
| **Licences** | Inventor education licence, for research only | Commercial licence; only own code and data, or data whose licence allows commercial use |
| **Where** | [Academic part](#academic-part-exploration-data-extraction-and-decision-making) | [Commercial part](#commercial-part-the-final-product) |

Both parts share the core of the system: the drawing generator and the drawing-intent layer. The academic part investigates and decides how each part should be dimensioned. The product compiles that same core using only my own code and packages it for a customer. Since 2026-10-25 development has focused mainly on the product, and every step is also recorded in the academic part (log and thesis), presented as an industrial application of the work.

**Language note:** the code comments, commit messages and most documents are in Spanish. This file is the English entry point; the tables below describe what each document contains.

## Status and progress tracking

| Document | Contents |
|---|---|
| [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md) | **Current status**, the author's tasks, pending development and **how to continue** (§6) |
| [docs/INFORME_ESTADO_2026-10-19.md](docs/INFORME_ESTADO_2026-10-19.md) (and `.docx`) | Status report at 2026-10-19, section by section: where each part stands, what has been achieved and what is missing |
| [docs/memoria/Bitacora_TFG.docx](docs/memoria/Bitacora_TFG.docx) | **Technical log**: every step, with its decisions, problems and tests |
| [docs/DUDAS_TUTOR.md](docs/DUDAS_TUTOR.md) | Open decisions for the supervisor |
| [docs/DOSIER_ANALISIS_EXTERNO.md](docs/DOSIER_ANALISIS_EXTERNO.md) | Self-contained summary of the project and the product, for an external review |

## Academic part: exploration, data extraction and decision-making

This is the work assessed by both universities. It studies how a draughtsperson decides which dimensions and views a drawing needs, and whether a program can make those decisions and justify them.

- **Exploration:** state of the art, public sources of models and drawings, and A/B experiments with the same random seeds to compare every change to the generator (`experiments/`). This includes the machine-learning experiments (feature recognition and dimension decisions).
- **Data extraction:** reading 3D models and drawings through the Inventor API (readers for shafts, flanges, bushes, plates, brackets and sheet-metal parts). An own synthetic dataset of 240 parts in five families, and a reference benchmark with recorded provenance.
- **Decision-making:** the drawing-intent layer splits every decision into three types (standard constraint, professional heuristic and company style). Each rule is recorded in a catalogue with the standard that supports it.
- **Three-level validation:** against the standards (the rules), against independent reference drawings (comparison) and by people (blind review by professionals).

| Folder | Contents |
|---|---|
| `dataset/` | Own synthetic dataset and external references (the latter kept out of git and used for research only) |
| `benchmark/` | Reference benchmark, results and time measurements |
| `experiments/` | Report of every A/B test and evaluation; changes waiting to be validated |
| `scripts/` | Command-line tools: reading, validation, verification, machine learning, part families… |
| `src/drawing_ai/validation/` | Thesis validation (not included in the product) |
| `cad/tools/SyntheticGen` | Generator, part readers, drawing reviewer, quality control and style (C#, Inventor) |
| `cad/src/Core`, `cad/src/Inventor` | Code reused from 3DDescomposer: **only** in the research build |
| `docs/memoria/`, `docs/normativa/` | Thesis, log, reference dimensioning specification and rule catalogue |

| Document | Contents |
|---|---|
| [docs/memoria/Memoria_TFG.docx](docs/memoria/Memoria_TFG.docx) | **Thesis** (living draft, generated from `docs/memoria/capitulos/*.md`) |
| [docs/estado_del_arte.md](docs/estado_del_arte.md), [docs/referencias.bib](docs/referencias.bib) | State of the art and bibliography |
| [docs/DRAWING_INTENT.md](docs/DRAWING_INTENT.md), [docs/ARBOL_DECISION_ACOTACION.md](docs/ARBOL_DECISION_ACOTACION.md) | Drawing intent (constraint, heuristic, style) and how the program decides |
| [docs/criterios_acotacion_sinteticos.md](docs/criterios_acotacion_sinteticos.md) | Dimensioning rules and generator architecture |
| [docs/normativa/](docs/normativa/) | Reference dimensioning specification (§N) and rule catalogue |
| [docs/VALIDACION_TRES_NIVELES.md](docs/VALIDACION_TRES_NIVELES.md) | Validation against standards, against references and by people |
| [docs/CONTACTO_EVALUADORES.md](docs/CONTACTO_EVALUADORES.md), [docs/PROTOCOLO_MEDIDA_TIEMPO.md](docs/PROTOCOLO_MEDIDA_TIEMPO.md) | Evaluation with professionals and measurement of time saved |
| [docs/PLANTILLA_FAMILIA.md](docs/PLANTILLA_FAMILIA.md) | How to add a new part family |
| [dataset/synthetic/README.md](dataset/synthetic/README.md), [dataset/externo/README.md](dataset/externo/README.md) | Own synthetic dataset and external references (research only) |
| [benchmark/README.md](benchmark/README.md) | Validation reference benchmark |

## Commercial part: the final product

This is the industrial application of the work: an **Inventor add-in** that generates and reviews the drawings of one of the customer's part families, with their title block, standards and style, and delivers with each drawing a report that justifies every dimension.

**How it is kept separate from the academic part:**

- The product is built with `cad/tools/Construir-Producto.ps1` (`dotnet build -p:Producto=true`). That build removes the 3DDescomposer code and the research tools, and **fails** if anything in the product needs them again. It does not redistribute any Autodesk libraries either.
- The product's Python package (`scripts/construir_paquete_python.py`) contains only the justification report, style learning, feature recognition and the drawing reviewer. It leaves out the thesis validation.
- Anything that leaves the project (demonstrations, sales material, deliveries) is rebuilt **from scratch with a commercial Inventor licence**, never from files made with the education licence.
- Product tests and demonstrations use only data whose licence allows commercial use, recorded in its `fichas.json`. The product's models are trained only on own data or on data from customers under contract.
- Prices, customers and strategy are kept only in [docs/PLAN_COMERCIAL.md](docs/PLAN_COMERCIAL.md), never in the thesis.

| Folder | Contents |
|---|---|
| `cad/tools/SyntheticGen.AddIn` | The Inventor add-in used by the customer |
| `cad/tools/SyntheticGen.Intenciones` | Intent layer, style profile and text reading (C#, no Inventor needed); shared with the academic part |
| `cad/tools/Planos.Geometria` | The product's own drawing-sheet geometry (no Inventor needed) |
| `cad/tools/Licencias` | Signed licences and trial period |
| `cad/tools/Construir-Producto.ps1`, `cad/tools/Instalar-Producto.ps1` | Product build and installation |
| `dist/producto` | Product package (generated; kept out of git) |

| Document | Contents |
|---|---|
| [docs/producto/GUIA_DE_USO.md](docs/producto/GUIA_DE_USO.md) | Product user guide for the customer |
| [docs/producto/PROTECCION_CODIGO.md](docs/producto/PROTECCION_CODIGO.md) | Protection of the product code |
| [docs/PLAN_COMERCIAL.md](docs/PLAN_COMERCIAL.md) | Thesis, capabilities V1–V11, phases and conditions for selling the add-in |
| [docs/HERRAMIENTAS_COMERCIALES_2026.md](docs/HERRAMIENTAS_COMERCIALES_2026.md) | Competitors |
| [docs/AUDITORIA_PROPIEDAD.md](docs/AUDITORIA_PROPIEDAD.md) | Ownership of the code, data, models and dependencies |
| `Drawing Automation Pitch.pptx` | Sales presentation |

## Use of artificial intelligence (Claude)

The project is developed with the help of **Claude Code** (Anthropic) as a programming, experimentation and documentation assistant. **Its use is permitted for this project** and is declared openly here.

**What Claude does:**

- writes and tests code: the C# of the generator and the add-in, and the Python for the reports, style and validation;
- runs the Inventor batches and the A/B experiments, including unattended runs (see below);
- drafts the documentation (log, thesis and status) following the rules in `CLAUDE.md`.

**What the author does:**

- decides the scope, priorities and direction of the project. These decisions are dated in `CLAUDE.md` and in the log;
- carries out the tasks that need human judgement or contact with people: meeting the supervisors, dimensioning the reference drawings by hand, checking the rules against the UNE standards, and finding references and reviewers (tasks A1–A16 in [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md), §2).

**How it is controlled:**

- `CLAUDE.md` holds the instructions Claude follows in every session and is kept in the repository so that anyone can read them.
- Every change to the generator must pass the tests and an A/B comparison with the same seeds before it is adopted.
- Every step is recorded in the log (`docs/memoria/bitacora.json`), with its decisions and tests.
- Anything not yet known is marked **[PENDIENTE: …]** (pending). References, figures and the author's data are never invented.

### Unattended work (overnight or away from home)

So that Claude can keep working with Inventor while the laptop lid is closed or nobody is watching (checked on 2026-09-28):

1. **Closing the lid = "Do nothing"**, on mains power and on battery. The user runs this, because it is a system setting:
   ```bash
   powercfg /setacvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0
   ```
   ```bash
   powercfg /setdcvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0
   ```
   ```bash
   powercfg /setactive SCHEME_CURRENT
   ```
2. **Sleep after inactivity: "Never"** (already set). The Claude session also asks to keep the computer awake while it works.
3. **Check:** `powercfg /qh SCHEME_CURRENT SUB_BUTTONS LIDACTION` must show `0x00000000` for both mains and battery power.
4. **Precautions:**
   - Preferably **plugged in and on a desk**. The battery (≈36.6 Wh) lasts about **1.5–2.5 h** with Inventor at full load.
   - **Never running inside a closed bag**: risk of overheating.
   - Inventor must stay open; the batches save each part when it is finished and can be resumed.
5. **When finished:** set closing the lid back to "Sleep" (on mains and on battery; requested by the author on 2026-09-30):
   ```bash
   powercfg /setacvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 1
   ```
   ```bash
   powercfg /setdcvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 1
   ```
   ```bash
   powercfg /setactive SCHEME_CURRENT
   ```

## Structure

```text
cad/
  tools/SyntheticGen            [core] generator, part readers, drawing reviewer, quality control, style (C#, Inventor)
  tools/SyntheticGen.Intenciones [core] intent layer, style profile, text reading (C#, no Inventor)
  tools/Planos.Geometria        [product] the product's drawing-sheet geometry (own code, no Inventor)
  tools/SyntheticGen.AddIn      [product] Inventor add-in
  tools/Licencias               [product] signed licences and trial period
  tools/SyntheticGen.Tests      tests for the intent layer and the geometry
  tools/Construir-Producto.ps1  [product] builds the product into dist/producto (without 3DDescomposer code)
  tools/Instalar-Producto.ps1   [product] installs the product add-in (also shipped inside dist/producto)
  src/Core, src/Inventor        [academic] code reused from 3DDescomposer: thesis research only
src/drawing_ai/                 Python: reports, style, review, feature recognition (ml) [core];
                                thesis validation (validation) [academic];
                                local assistant that explains the report (asistente) [product, not packaged yet]
scripts/                        command-line tools (reports, style, review, families, validation, verification…)
tests/                          Python tests
dataset/                        [academic] own synthetic dataset; external references (out of git, research only)
benchmark/                      [academic] reference benchmark, results and times
experiments/                    [academic] report of every A/B test and evaluation; changes waiting to be validated
docs/                           documentation, thesis and log; docs/producto [product]
dist/producto                   [product] product package (generated; out of git)
```

## ⚠️ Living documentation: updated AT THE SAME PACE as the project

**Project rule:** no step is finished until its documentation is up to date. After every significant step (code change, experiment, decision, problem solved or result measured):

1. **Log:** add or complete entry E-NNN in `docs/memoria/bitacora.json` (context, steps, decisions and their justification, problems and solutions, tests and results, references, figures) and regenerate `Bitacora_TFG.docx`.
2. **Thesis:** update the matching chapter in `docs/memoria/capitulos/*.md` and regenerate `Memoria_TFG.docx`:
   - development → ch. 5;
   - results → ch. 6;
   - design → ch. 4;
   - scope decisions → ch. 3;
   - conclusions → ch. 7;
   - future work → ch. 8;
   - sources → ch. 9.

   Anything not yet known is marked **[PENDIENTE: …]** (highlighted in red) and **never invented**.
3. **Status:** update `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` (results, author's tasks, pending development).
4. If the rules or the architecture change, also update `docs/criterios_acotacion_sinteticos.md`. Prices, customers and commercial strategy go only in `docs/PLAN_COMERCIAL.md`.
5. If anything in this README changes, update [README.md](README.md) (Spanish) as well.

Commands to regenerate the two Word documents:

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1
```

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1
```

## Constraints

- Zero cost in the academic part: Inventor education licence, free software and UPV and TUS resources.
- The Inventor education licence is for research only. Third-party data (`dataset/externo`) may be used for research. For product tests or demonstrations, only data whose licence allows commercial use (public domain, CC BY, CC BY-SA…) may be used, recorded in its `fichas.json`; never the Autodesk samples. The product's models are trained only on own data or on data from customers under contract.
- No company drawings or data are used without written permission. The drawings from the company in the previous project, and everything derived from them, are excluded. Only code was reused from the previous project (3DDescomposer), for research only, and its origin is documented.
