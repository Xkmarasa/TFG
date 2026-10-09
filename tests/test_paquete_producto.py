"""El paquete Python del producto (E-071) se monta y pasa sus comprobaciones: sin validación del TFG, sin PyMuPDF, sin
datos de terceros y con todos sus módulos importables en un intérprete aislado."""
import os
import subprocess
import sys

RAIZ = os.path.join(os.path.dirname(__file__), "..")


def test_paquete_python_del_producto(tmp_path):
    destino = tmp_path / "python"
    r = subprocess.run([sys.executable, os.path.join(RAIZ, "scripts", "construir_paquete_python.py"), str(destino)],
                       capture_output=True, text=True, encoding="utf-8")
    assert r.returncode == 0, r.stderr
    assert (destino / "scripts" / "informes" / "informe_justificacion.py").exists()
    assert (destino / "docs" / "normativa" / "catalogo_reglas.json").exists()
    assert not (destino / "src" / "drawing_ai" / "validation").exists()
    assert not list(destino.rglob("__pycache__"))
