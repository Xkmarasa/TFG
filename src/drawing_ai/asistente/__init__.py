"""Asistente local (modelo pequeño en Ollama) que explica el informe de justificación de un plano."""
from .explicar import ErrorAsistente, contexto, explicar, preguntar, verificar

__all__ = ["ErrorAsistente", "contexto", "explicar", "preguntar", "verificar"]
