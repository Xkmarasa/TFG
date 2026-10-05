# PLANTILLA_DOCUMENTO.md — formato obligatorio

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

> Copiar esta estructura en cada documento de los cinco volúmenes. Un documento que no la cumpla no
> está terminado. Las secciones sin contenido aún se marcan `— (pendiente)`, nunca se borran.

---

# <Nombre del componente>

Volumen: <I-V> · Estado: ✅/◐/⛔ · Código real: `<ruta en src/ o "—">`

## 1. Objetivo
Qué hace, en una frase, y a qué pregunta del sistema responde.

## 2. Responsabilidades
Lista de responsabilidades ÚNICAS. Lo que NO es responsabilidad suya, explícito.

## 3. Entradas
Tipos exactos que consume (con su documento de origen).

## 4. Salidas
Tipos exactos que produce (con su documento de destino).

## 5. Arquitectura
Dónde vive (capa: Core puro / Inventor ejecutor / App), dependencias, por qué ahí.

## 6. Modelo de datos
Los `record`/DTO que define, campo a campo, con unidades.

## 7. Algoritmo
Descripción del algoritmo interno, paso a paso.

## 8. Pseudocódigo
Pseudocódigo o firma real del método principal.

## 9. Diagramas
Flujo / UML (mermaid). Al menos uno por documento.

## 10. Interfaces
Firmas públicas (métodos, propiedades). Contratos.

## 11. Ejemplos
Un ejemplo REAL (entrada → salida), preferiblemente de un plano de los 227.

## 12. Integración
Con qué otros componentes habla, en qué punto del pipeline, qué eventos/artefactos.

## 13. Casos límite
Qué pasa con entrada vacía, ilegible, sin señal. Nunca inventar (null ≠ 0).

## 14. Errores
Excepciones, blindaje (COM → null), degradación.

## 15. Métricas
Cómo se mide su calidad/coincidencia. Peso en el coste (D7: número solo con medida).

## 16. Roadmap
Qué falta, qué lo bloquea (corrida / dato / volumen / decisión).

## 17. Referencias
Enlaces a otros documentos, a `src/`, a las tandas del HISTORIAL, a los planes de origen.
