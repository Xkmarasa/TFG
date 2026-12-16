"""Pruebas del asistente local (drawing_ai.asistente) con un servidor de Ollama simulado: no necesitan el modelo."""
import json
import os
import sys
import threading
from http.server import BaseHTTPRequestHandler, HTTPServer

import pytest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.asistente import ErrorAsistente, contexto, explicar, verificar  # noqa: E402

INFORME = {
    "pieza": "PLA-S-0001", "familia": "placas",
    "resumen": {"nota": "Sin incidencias graves", "qa_puntuacion": 100, "qa_errores": 0, "qa_avisos": 0},
    "vistas": [{"rol": "Alzado", "corte": False, "motivo": "muestra el contorno y los taladros"}],
    "cotas": [
        {"id": "L1", "texto": "120", "tipo": "lineal", "elemento": "contorno", "vista": "Alzado", "regla": "R-P1",
         "regla_texto": "Dimensiones totales de la placa", "norma": "UNE-EN ISO 129-1",
         "niveles": {"existencia": "A", "colocacion": "C"}, "estado": "Validada", "avisos": []},
        {"id": "D1", "texto": "Ø10", "tipo": "diametro", "elemento": "taladro", "vista": "Alzado", "regla": "R-P3",
         "regla_texto": "Taladros con su diámetro", "norma": None, "niveles": {"existencia": "A"},
         "estado": "Validada", "avisos": ["texto cerca de una línea"]},
    ],
    "registro": {"avisos": ["UNE-EN ISO 1302: la ISO 1302:2002 está anulada en ISO."]},
    "pendientes": [],
}


class _Simulado(BaseHTTPRequestHandler):
    respuesta = "Se acota el contorno [R-P1] con 120 mm."
    recibido: dict = {}

    def do_POST(self):  # noqa: N802 (nombre de la API de http.server)
        n = int(self.headers.get("Content-Length", 0))
        _Simulado.recibido = json.loads(self.rfile.read(n))
        cuerpo = json.dumps({"message": {"role": "assistant", "content": _Simulado.respuesta}}).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(cuerpo)))
        self.end_headers()
        self.wfile.write(cuerpo)

    def log_message(self, *a):
        pass


@pytest.fixture()
def servidor():
    srv = HTTPServer(("127.0.0.1", 0), _Simulado)
    hilo = threading.Thread(target=srv.serve_forever, daemon=True)
    hilo.start()
    yield f"http://127.0.0.1:{srv.server_address[1]}"
    srv.shutdown()


def test_contexto_lleva_reglas_vistas_y_avisos():
    ctx = contexto(INFORME)
    assert "PLA-S-0001" in ctx and "[R-P1]" in ctx and "[R-P3]" in ctx
    assert "muestra el contorno" in ctx and "ISO 1302" in ctx
    assert "existencia=A" in ctx and "colocación=C" in ctx


def test_contexto_de_una_cota():
    ctx = contexto(INFORME, cota="D1")
    assert "Ø10" in ctx and "R-P1" not in ctx
    with pytest.raises(ValueError):
        contexto(INFORME, cota="X9")


def test_verificar_detecta_reglas_y_numeros_inventados():
    ctx = contexto(INFORME)
    assert verificar("El contorno mide 120 [R-P1] y el taladro Ø10 [R-P3].", ctx) == []
    avisos = verificar("Según [R-E7], la placa mide 250 mm.", ctx)
    assert any("R-E7" in a for a in avisos) and any("250" in a for a in avisos)
    # «Ø10» en el informe y «10 mm» en la respuesta son el mismo número
    assert verificar("El taladro mide 10 mm de diámetro [R-P3].", ctx) == []


def test_verificar_avisa_si_atribuye_contenido_a_una_norma():
    ctx = contexto(INFORME)
    avisos = verificar("La norma UNE-EN ISO 129-1 establece que los taladros van en corte [R-P3].", ctx)
    assert any("Atribuye contenido a una norma" in a for a in avisos)
    assert not any("norma" in a for a in verificar("La cota sigue la UNE-EN ISO 129-1 [R-P1].", ctx))


def test_explicar_con_servidor_simulado(servidor):
    _Simulado.respuesta = "<think>razono</think>Se acota el contorno [R-P1] con 120 mm y un espesor de 8 mm."
    r = explicar(INFORME, url=servidor)
    assert r["respuesta"].startswith("Se acota el contorno")           # sin el razonamiento interno
    assert any("«8»" in a for a in r["avisos"])                        # el 8 no está en el informe
    enviado = _Simulado.recibido
    assert enviado["stream"] is False and enviado["options"]["num_ctx"] == 8192
    assert "INFORME:" in enviado["messages"][1]["content"]


def test_error_claro_si_no_hay_servidor():
    with pytest.raises(ErrorAsistente, match="Ollama"):
        explicar(INFORME, url="http://127.0.0.1:9", timeout=2)
