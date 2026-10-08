# Registros de tiempo (V1)

Protocolo: `docs/PROTOCOLO_MEDIDA_TIEMPO.md`.

- `registro_plantilla.csv`: cabecera que debe tener cada archivo de registros (separador `;`, decimales con punto o coma).
- `registros/`: un CSV por sesión o por evaluador.

Los registros de un piloto con una empresa no se guardan aquí: van en una carpeta local fuera del repositorio.

Resumen: `python scripts/validacion/tiempos.py` → `benchmark/results/tiempos.md`.
