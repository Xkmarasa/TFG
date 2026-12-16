"""Asistente local que explica el informe de justificación de un plano en lenguaje natural.

Usa un modelo de lenguaje pequeño que corre en el propio ordenador a través de Ollama (por defecto Qwen3.5-2B, licencia
Apache 2.0; MiniCPM5-2B, también Apache 2.0, como alternativa): ni el plano ni el informe salen de la máquina. En la
evaluación con seis casos en un procesador sin gráfica, Qwen3.5-2B escribió mejor en español, fue más breve y tardó 74 s
de media frente a 121 s. El modelo solo redacta; los datos los pone el informe
(``drawing_ai.informes.justificacion``), y ``verificar`` comprueba después que la respuesta no cite reglas ni medidas
que el informe no contiene.

Solo usa la biblioteca estándar (``urllib``): no añade dependencias al producto.
"""
from __future__ import annotations

import json
import re
import time
import urllib.error
import urllib.request

MODELO = "qwen3.5:2b"
URL = "http://localhost:11434"
NIVELES = {"A": "A (lo exige la pieza o la norma)", "B": "B (práctica habitual)", "C": "C (estilo de la empresa)"}
DECISIONES = {"existencia": "existencia", "representacion": "representación", "vista": "vista",
              "referencia": "referencia", "colocacion": "colocación"}

SISTEMA = """Eres el asistente de un programa que genera planos de fabricación. Explicas a un técnico, en español y con \
frases cortas, por qué el plano es como es.
Reglas:
1. Usa solo los datos del INFORME. No añadas medidas, normas ni reglas que no aparezcan en él.
2. Cuando expliques una cota, cita su regla entre corchetes, por ejemplo [R-P2].
3. Si te preguntan algo que el informe no dice, responde exactamente: «No consta en el informe».
4. Niveles de decisión: A = lo exige la pieza o la norma; B = práctica habitual; C = estilo de la empresa.
5. Nombra las normas tal como aparecen, pero no expliques qué dicen: su contenido no está en el informe.
6. Sé breve: como mucho 120 palabras, sin negritas ni títulos.
7. Responde siempre en español."""

PREGUNTA_DEFECTO = ("Explica este plano en pocas frases: qué se acota, por qué se acota así y si hay algo que revisar "
                    "antes de aprobarlo.")


class ErrorAsistente(RuntimeError):
    """El servidor local del modelo no responde o devuelve algo inesperado."""


def contexto(inf: dict, cota: str | None = None, max_cotas: int = 40) -> str:
    """Texto compacto con lo que el modelo necesita del informe. Con ``cota`` solo incluye esa cota (más el resumen)."""
    r = inf.get("resumen") or {}
    lineas = [f"PIEZA: {inf.get('pieza')} · familia: {inf.get('familia')} · valoración del plano: {r.get('nota')}"]
    if r.get("qa_puntuacion") is not None:
        lineas.append(f"Control de calidad: puntuación {r.get('qa_puntuacion')}, errores {r.get('qa_errores')}, "
                      f"avisos {r.get('qa_avisos')}.")
    vistas = inf.get("vistas") or []
    if vistas:
        lineas.append("VISTAS:")
        lineas += [f"- {v.get('rol')}{' (corte)' if v.get('corte') else ''}: {v.get('motivo') or 'sin motivo registrado'}"
                   for v in vistas]
    cotas = [c for c in inf.get("cotas") or [] if cota is None or str(c.get("id")) == str(cota)]
    if cota is not None and not cotas:
        raise ValueError(f"el informe no tiene la cota {cota}")
    lineas.append(f"COTAS ({len(cotas)}{', se muestran ' + str(max_cotas) if len(cotas) > max_cotas else ''}):")
    for c in cotas[:max_cotas]:
        niveles = ", ".join(f"{DECISIONES.get(k, k)}={v}" for k, v in (c.get("niveles") or {}).items())
        partes = [f"- {c.get('id')}: «{c.get('texto') or ''}» ({c.get('tipo')}) del elemento {c.get('elemento')} "
                  f"en la vista {c.get('vista')}.",
                  f"Regla [{c.get('regla')}]: {c.get('regla_texto') or 'sin descripción'}." if c.get("regla") else "Sin regla registrada.",
                  f"Norma: {c.get('norma')}." if c.get("norma") else "",
                  f"Decisiones: {niveles}." if niveles else "",
                  f"Estado: {c.get('estado')}." if c.get("estado") else "",
                  ("Avisos: " + "; ".join(c["avisos"]) + ".") if c.get("avisos") else ""]
        lineas.append(" ".join(p for p in partes if p))
    avisos = (inf.get("registro") or {}).get("avisos") or []
    pendientes = inf.get("pendientes") or []
    if avisos or pendientes:
        lineas.append("AVISOS DEL INFORME:")
        lineas += [f"- {a}" for a in avisos]
        lineas += [f"- Cota prevista sin validar: {p.get('id')} ({p.get('feature')}): {p.get('motivo')}" for p in pendientes]
    return "\n".join(lineas)


def _limpiar(texto: str) -> str:
    """Quita el razonamiento interno que algunos modelos devuelven entre <think> y </think>."""
    return re.sub(r"<think>.*?</think>", "", texto, flags=re.S).strip()


def preguntar(ctx: str, pregunta: str, modelo: str = MODELO, url: str = URL, timeout: float = 600,
              max_tokens: int = 500) -> str:
    """Envía el informe y la pregunta al modelo local (API /api/chat de Ollama) y devuelve el texto de la respuesta."""
    cuerpo = {
        "model": modelo,
        "messages": [{"role": "system", "content": SISTEMA},
                     {"role": "user", "content": f"INFORME:\n{ctx}\n\nPREGUNTA: {pregunta}"}],
        "stream": False,
        # Qwen3.5 y MiniCPM5 razonan antes de contestar si se les deja; para explicar un informe no hace falta y en un procesador
        # sin gráfica el razonamiento consume todos los tokens y deja la respuesta vacía.
        "think": False,
        # Contexto mayor que los 4.096 tokens por defecto de Ollama; temperatura baja para que no improvise.
        "options": {"temperature": 0.2, "num_ctx": 8192, "num_predict": max_tokens},
    }
    peticion = urllib.request.Request(url.rstrip("/") + "/api/chat", data=json.dumps(cuerpo).encode("utf-8"),
                                      headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(peticion, timeout=timeout) as resp:
            datos = json.loads(resp.read().decode("utf-8"))
    except urllib.error.URLError as e:
        raise ErrorAsistente(f"no responde el modelo local en {url} ({e.reason}). ¿Está Ollama en marcha y descargado "
                             f"el modelo «{modelo}»?") from e
    mensaje = (datos.get("message") or {}) if isinstance(datos, dict) else {}
    texto = mensaje.get("content")
    if not texto and mensaje.get("thinking"):
        raise ErrorAsistente("el modelo gastó todos los tokens razonando y no llegó a responder; sube max_tokens o usa "
                             "un modelo sin razonamiento")
    if not texto:
        raise ErrorAsistente(f"respuesta inesperada del modelo local: {str(datos)[:200]}")
    return _limpiar(texto)


_REGLA = re.compile(r"\bR-[A-Z]{1,3}\d+[a-z]?\b")
# Solo letras ASCII delante: «Ø160» o «R8» sí cuentan como el número 160 u 8 (\w incluiría la Ø y lo saltaría).
_NUMERO = re.compile(r"(?<![A-Za-z0-9_-])\d+(?:[.,]\d+)?")
# «la norma X establece…», «según la ISO 1302, …»: el informe nombra las normas pero no dice qué contienen.
_NORMA_DICE = re.compile(r"(?:norma|UNE|ISO|DIN)[^.;\n]{0,60}?\b(establece|indica|exige|dice|obliga|define|especifica|"
                         r"prescribe|trata|regula)\b", re.I)


def verificar(respuesta: str, ctx: str) -> list[str]:
    """Comprueba que la respuesta no cite reglas ni números que no estén en el texto que se le dio al modelo.

    No juzga si la explicación es buena; solo detecta lo que no puede venir del informe, que es lo que más daño haría
    en un plano.
    """
    avisos = []
    reglas_ctx = set(_REGLA.findall(ctx))
    for r in sorted(set(_REGLA.findall(respuesta)) - reglas_ctx):
        avisos.append(f"Cita la regla {r}, que no está en el informe.")
    sin_reglas = _REGLA.sub(" ", respuesta)
    numeros_ctx = {n.replace(",", ".") for n in _NUMERO.findall(_REGLA.sub(" ", ctx))}
    for n in sorted({n.replace(",", ".") for n in _NUMERO.findall(sin_reglas)} - numeros_ctx, key=float):
        avisos.append(f"Menciona «{n}», que no aparece en el informe: compruébalo.")
    for m in _NORMA_DICE.finditer(respuesta):
        frase = respuesta[max(0, m.start() - 20):m.end() + 40].replace("\n", " ").strip()
        avisos.append(f"Atribuye contenido a una norma («…{frase}…»); el informe no lo dice: compruébalo.")
    return avisos


def explicar(inf: dict, pregunta: str | None = None, cota: str | None = None, modelo: str = MODELO, url: str = URL,
             timeout: float = 600) -> dict:
    """Explica el informe (o una cota) con el modelo local y devuelve la respuesta con sus avisos de verificación."""
    ctx = contexto(inf, cota)
    t0 = time.perf_counter()
    respuesta = preguntar(ctx, pregunta or PREGUNTA_DEFECTO, modelo=modelo, url=url, timeout=timeout)
    return {"pieza": inf.get("pieza"), "cota": cota, "pregunta": pregunta or PREGUNTA_DEFECTO, "modelo": modelo,
            "respuesta": respuesta, "avisos": verificar(respuesta, ctx),
            "segundos": round(time.perf_counter() - t0, 1)}
