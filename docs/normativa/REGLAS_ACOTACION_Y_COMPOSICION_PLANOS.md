# Especificación de acotación y legibilidad para planos de fabricación de maquinaria
## Sistema de automatización de planos — TFG / entorno industrial español

> **Nota del proyecto (2026-10-14).** Es la especificación de referencia que citan el código y la memoria con sus apartados (§N). Dos apartados no se aplican: el **§56** (usar como banco de referencia los 227 planos de la empresa del proyecto previo) está excluido por las reglas del proyecto, que prohíben esos planos y cualquier dato derivado de ellos; las referencias se construyen con planos propios, públicos con licencia compatible o de una empresa con autorización escrita. El **§79** describe la arquitectura de 3DDescomposer, de la que solo se reutilizó código para la investigación; el producto usa código propio. Lo implementado regla a regla está en `docs/criterios_acotacion_sinteticos.md` y en la memoria (capítulos 4 a 6).

**Versión:** 1.0  
**Ámbito:** piezas de fabricación, piezas mecanizadas, chapa, piezas soldadas y elementos de maquinaria.  
**Objetivo:** definir reglas que permitan a un sistema automático **decidir qué cotas necesita una pieza, en qué vista deben aparecer, cómo agruparlas y dónde colocarlas**, además de permitir comprobar planos existentes.

---

# 1. Objetivo del sistema

El objetivo no es simplemente generar todas las dimensiones existentes en el modelo 3D.

El sistema debe producir un plano que:

1. Defina inequívocamente la pieza.
2. Permita fabricarla.
3. Permita inspeccionarla.
4. Permita montarla cuando sea necesario.
5. Utilice el menor número razonable de cotas.
6. Coloque cada cota en la vista donde resulte más comprensible.
7. Mantenga una jerarquía visual clara.
8. Evite cruces, solapes y acumulaciones.
9. Mantenga separadas las cotas de diferentes funciones.
10. Sea coherente con las prácticas de delineación industrial.
11. Sea verificable automáticamente.

Principio rector:

> **Una buena acotación no es la que contiene más información, sino la que transmite toda la información necesaria con la menor ambigüedad y la mejor legibilidad.**

---

# 2. Fuentes normativas y de conocimiento

El sistema debe distinguir entre:

- **Regla normativa:** requisito o principio derivado de una norma.
- **Regla de empresa:** criterio definido por la empresa.
- **Heurística de delineación:** buena práctica visual.
- **Heurística aprendida:** patrón extraído de planos reales.
- **Regla experimental:** regla en calibración que todavía no debe considerarse normativa.

## 2.1 Normas principales

Como base consultar siempre la edición vigente de las normas aplicables:

### Acotación y presentación

- **ISO 129-1** — Indicación de cotas y tolerancias en dibujos técnicos.
- **ISO 128** — Principios generales de representación en dibujos técnicos.
- **ISO 5457** — Formatos y disposición de elementos gráficos.
- **ISO 7200** — Campos de datos en cajetines y documentos técnicos.

### Tolerancias geométricas / GPS

- **ISO 1101** — Tolerancias geométricas.
- **ISO 5459** — Datums y sistemas de referencia.
- **ISO 5458** — Tolerancia de posición.
- **ISO 14405** — Especificación de tamaños.
- **ISO 8015** — Principios fundamentales del sistema GPS.
- **ISO 2768** — Tolerancias generales, cuando sean aplicables y según la política vigente de la empresa.
- **ISO 286** — Sistema ISO de tolerancias y ajustes.

### Geometría específica

Consultar además la norma específica cuando exista para:

- roscas,
- chavetas/chaveteros,
- perfiles,
- soldaduras,
- chapa,
- rugosidad,
- bordes,
- rodamientos,
- elementos normalizados.

## 2.2 Fuentes externas

El sistema puede utilizar:

- catálogos técnicos de fabricantes;
- manuales de CAD;
- libros de dibujo técnico;
- planos industriales públicos;
- planos de referencia proporcionados por la empresa;
- documentación de fabricación;
- normativa UNE/EN/ISO aplicable.

### Fuentes especialmente útiles

- ISO Online Browsing Platform / ISO.
- UNE / AENOR para versiones UNE-EN-ISO aplicables en España.
- Autodesk Inventor Help.
- Catálogos técnicos de fabricantes industriales.
- Bibliotecas de planos reales de fabricantes, universidades o repositorios con licencia compatible.

**Importante:** no asumir que un ejemplo encontrado en Internet es normativo. Utilizarlo como evidencia de práctica, no como fuente normativa.

---

# 3. Arquitectura conceptual

El proceso completo debería ser:

```text
MODELO 3D
   |
   v
[1] Reconocimiento geométrico
   |
   v
[2] Reconocimiento de features
   |
   v
[3] Análisis funcional
   |
   v
[4] Selección de datums / referencias
   |
   v
[5] Generación de DimensionIntent
   |
   v
[6] Selección de vistas
   |
   v
[7] Asignación de cotas a vistas
   |
   v
[8] Agrupación de cotas
   |
   v
[9] Placement / composición
   |
   v
[10] Validación geométrica
   |
   v
[11] Validación visual
   |
   v
[12] Validación normativa
   |
   v
PLANO
```

La separación entre **qué acotar** y **cómo presentar lo acotado** es obligatoria.

---

# 4. Modelo de intención de cota

Cada cota debe existir como una entidad semántica antes de ser colocada en Inventor.

Ejemplo conceptual:

```csharp
DimensionIntent
{
    Id,
    FeatureId,

    Type,
    // Linear
    // Diameter
    // Radius
    // Angular
    // Depth
    // Position
    // Pattern
    // Chamfer
    // Thread
    // Tolerance
    // General

    Value,
    Tolerance,

    DatumReferences,

    FunctionalImportance,
    ManufacturingImportance,
    InspectionImportance,

    Required,
    Driving,
    Redundant,

    PreferredView,
    AllowedViews,

    GroupId,
    Priority,

    PlacementZone,
    Orientation,

    PresentationReason
}
```

La dimensión no debe crearse directamente en el dibujo.

Primero debe existir la **intención**.

---

# 5. Clasificación de las cotas

## P0 — Funcionales

Definen:

- superficies de montaje;
- posiciones críticas;
- agujeros de fijación;
- alojamientos;
- ejes;
- distancias de montaje;
- interfaces con otras piezas.

## P1 — Fabricación

Definen:

- dimensiones necesarias para mecanizar;
- longitudes;
- anchuras;
- espesores;
- profundidades;
- radios;
- chaflanes;
- posiciones de mecanizado.

## P2 — Inspección

Definen o controlan:

- características que deben verificarse;
- tolerancias;
- datums;
- posición;
- perpendicularidad;
- paralelismo;
- planitud;
- concentricidad/coaxialidad;
- runout.

## P3 — Informativas

Información útil pero no estrictamente necesaria para fabricar.

Estas cotas no deben desplazar ni competir visualmente con P0/P1.

---

# 6. Principio de vista principal

La vista principal debe ser la que comunique mejor la función y la geometría de la pieza.

No elegir automáticamente la vista:

> "que tenga más geometría".

Preferir la vista que:

1. represente la posición funcional;
2. minimice líneas ocultas;
3. muestre la mayor cantidad de features relevantes;
4. permita acotar sin ambigüedad;
5. reduzca la necesidad de vistas auxiliares;
6. represente la orientación natural de fabricación/montaje.

---

# 7. Regla de pertenencia de una cota a una vista

Cada cota debe tener una:

```text
PrimaryView
```

y opcionalmente:

```text
SecondaryAllowedViews
```

La vista preferida debe ser aquella en la que la característica aparece en su forma geométrica más clara.

## Ejemplos

### Agujero circular

Preferir una vista donde se vea como círculo.

### Agujero lateral

Si en la vista frontal solo aparece como línea:

```text
──────
```

y en la lateral como círculo:

```text
  ○
```

la cota del diámetro debería preferentemente aparecer en la vista lateral.

### Profundidad

Preferir una vista/sección donde la profundidad sea inequívoca.

### Longitud

Preferir una vista donde la longitud se vea directamente.

---

# 8. Regla de una característica, una vista natural

Siempre que sea posible:

> **Una característica debe acotarse en la vista que mejor la representa geométricamente.**

Evitar:

- acotar agujeros en vistas donde son líneas;
- acotar radios en vistas que oculten el centro;
- acotar profundidades sin sección cuando exista ambigüedad;
- utilizar una vista auxiliar únicamente porque permite colocar una cota en un espacio libre.

---

# 9. No acotar sobre geometría innecesariamente compleja

Una cota debe colocarse en una zona donde el lector pueda identificar inmediatamente:

```text
qué mide
desde dónde mide
hasta dónde mide
```

Evitar colocar una cota:

- atravesando detalles;
- sobre líneas ocultas;
- sobre muchas aristas;
- atravesando texto;
- sobre un patrón de agujeros;
- en una zona con mucha densidad gráfica.

---

# 10. Jerarquía de colocación

Para cada vista definir zonas:

```text
       EXTERIOR SUPERIOR
              |
     +-------------------+
     |                   |
IZQ  |       VISTA       | DER
     |                   |
     +-------------------+
              |
       EXTERIOR INFERIOR
```

Preferencia general:

### Cotas horizontales

Colocarlas preferentemente:

1. debajo de la vista;
2. encima si el espacio inferior está ocupado;
3. lateralmente solo si la geometría lo requiere.

### Cotas verticales

Colocarlas preferentemente:

1. lateral de la vista;
2. lado libre;
3. lado opuesto si existe congestión.

No mezclar aleatoriamente cotas horizontales y verticales alrededor de la pieza.

---

# 11. Capas de cotas

Las cotas deben organizarse por distancia a la geometría.

Ejemplo:

```text
PIEZA
────────────────────
   20
      50
         100
```

Conceptualmente:

### Capa 1

Cotas directamente asociadas a features cercanas a la geometría.

### Capa 2

Cotas entre features.

### Capa 3

Dimensiones generales.

Esto evita que las líneas de cota formen una red caótica.

---

# 12. Regla de separación

Debe existir separación visual suficiente entre:

- geometría;
- líneas auxiliares;
- líneas de cota;
- otras líneas de cota;
- texto;
- símbolos.

La separación exacta debe ser configurable por plantilla/empresa.

No utilizar valores fijos universales si la norma o el estándar interno especifica otros.

Parámetros:

```text
DimensionOffset
DimensionLayerSpacing
ExtensionLineClearance
TextClearance
ArrowClearance
```

---

# 13. Cotas paralelas

Si varias cotas tienen la misma orientación:

```text
       100
   ┌───────────┐
50 │           │
   │           │
   └───────────┘
       30
```

deben agruparse visualmente.

Evitar:

```text
     30

100          50

     20
```

si una organización más clara es posible.

---

# 14. Cotas encadenadas

Usarlas cuando la cadena representa una lógica de fabricación válida.

Ejemplo:

```text
|←20→|←50→|←30→|
```

Evitar cadenas cuando:

- acumulan tolerancias innecesariamente;
- existe un datum funcional mejor;
- dificultan la inspección;
- generan demasiadas líneas.

---

# 15. Cotas desde una misma referencia

Cuando varias características dependen de una misma referencia:

```text
A |----●
  |--------●
  |-------------●
```

puede utilizarse una organización común.

Esto resulta especialmente apropiado para:

- patrones de agujeros;
- posiciones de mecanizado;
- elementos de montaje;
- series repetitivas.

---

# 16. Evitar líneas de cota cruzadas

Regla de QA:

```text
DimensionLine ∩ DimensionLine = ERROR
```

salvo casos específicamente permitidos por la representación elegida.

También penalizar:

```text
DimensionLine ∩ ExtensionLine
```

cuando el cruce no sea inevitable.

---

# 17. Evitar líneas auxiliares excesivamente largas

Una línea auxiliar no debería atravesar innecesariamente:

- toda la vista;
- otras vistas;
- bloques de cotas;
- anotaciones;
- cajetín.

Preferir recorridos cortos y limpios.

---

# 18. No cruzar vistas

Una cota perteneciente a una vista no debería:

- atravesar otra vista;
- atravesar su geometría;
- invadir el espacio de otra vista.

El espacio entre vistas debe mantenerse disponible.

---

# 19. Zona de exclusión de vistas

Cada vista debe tener una región de seguridad:

```text
ViewBoundingBox
+
ViewClearance
```

Las cotas no deben ocupar esta zona salvo que estén explícitamente asociadas a esa vista.

Esto debe ser parte del algoritmo de placement.

---

# 20. Evitar superposición con texto

Nunca permitir:

```text
DimensionText ∩ DimensionText
DimensionText ∩ Geometry
DimensionText ∩ CenterMark
DimensionText ∩ Balloon
DimensionText ∩ WeldSymbol
```

El sistema debe mover la cota, no simplemente aceptar la posición calculada por Inventor.

---

# 21. Texto de cota

El texto debe:

- ser legible;
- tener orientación coherente;
- no estar invertido;
- no quedar demasiado cerca de otras entidades;
- no ocultar geometría importante.

La posición del texto debe tratarse como una decisión independiente de la posición de la línea de cota.

---

# 22. Flechas

Evitar que las flechas:

- choquen con otras flechas;
- atraviesen texto;
- queden en zonas de alta densidad;
- apunten ambiguamente a otra característica.

Si el espacio es insuficiente, evaluar:

1. mover texto;
2. cambiar lado;
3. colocar texto exterior;
4. modificar orientación;
5. utilizar una representación alternativa permitida;
6. crear detalle/sección.

No reducir automáticamente el tamaño hasta hacer ilegible el plano.

---

# 23. Cotas interiores vs exteriores

### Interior

Preferirlas cuando:

- existe espacio suficiente;
- no generan congestión;
- el elemento es claramente identificable.

### Exterior

Preferirlas cuando:

- el interior está ocupado;
- hay muchos agujeros;
- existen aristas;
- la lectura interior sería confusa.

Regla:

> La legibilidad tiene prioridad sobre la proximidad física de la cota a la geometría.

---

# 24. Agrupación de cotas

Crear grupos semánticos:

```text
DimensionGroup
{
    FeatureType,
    Direction,
    Datum,
    Function
}
```

Ejemplos:

```text
GROUP A:
Dimensiones generales

GROUP B:
Agujeros de fijación

GROUP C:
Ranura

GROUP D:
Detalles de fabricación

GROUP E:
Tolerancias geométricas
```

No mezclar todos los tipos sin criterio.

---

# 25. Agujeros

Para un conjunto:

```text
4X ⌀10
```

agrupar:

- cantidad;
- diámetro;
- patrón;
- posición.

Evitar cuatro llamadas independientes si una indicación colectiva define correctamente el conjunto.

---

# 26. Patrones circulares

Agrupar:

```text
N × diámetro
+
posición del patrón
+
centro
+
ángulo, cuando sea necesario
```

Evitar una cota independiente para cada agujero cuando exista una descripción colectiva inequívoca.

---

# 27. Radios

Los radios deben colocarse:

- próximos al arco;
- sin cruzar otras geometrías;
- preferentemente en la vista donde el arco se vea realmente circular;
- con una línea de llamada clara cuando el espacio sea limitado.

No generar una línea radial enorme atravesando la pieza si existe una solución más limpia.

---

# 28. Arcos mayores de 180°

Evaluar si la característica debe expresarse mediante diámetro en lugar de radio según la norma y el contexto geométrico.

No aplicar:

```text
arc > 180 => siempre Ø
```

como regla aislada.

La decisión debe depender de:

- geometría;
- intención;
- norma;
- legibilidad.

---

# 29. Chaflanes

Agrupar chaflanes iguales cuando sea inequívoco:

```text
4X 2 × 45°
```

en lugar de cuatro llamadas independientes.

No utilizar una agrupación si puede existir ambigüedad sobre qué aristas están afectadas.

---

# 30. Roscas

La llamada debe contener la información necesaria para identificar inequívocamente:

- tipo;
- tamaño;
- paso cuando sea necesario;
- clase/tolerancia cuando corresponda;
- profundidad;
- condición pasante si aplica.

Preferir una anotación específica de rosca frente a intentar reconstruirla con cotas geométricas.

---

# 31. Profundidades

Las profundidades deben colocarse en:

- sección;
- vista apropiada;
- llamada.

No utilizar una longitud exterior para intentar expresar una profundidad interna si existe riesgo de interpretación incorrecta.

---

# 32. Secciones

Crear una sección cuando:

- una característica interna no puede interpretarse claramente;
- una profundidad es importante;
- existen alojamientos;
- existen escalones internos;
- la vista principal requiere demasiadas líneas ocultas;
- una sección reduce considerablemente la densidad de cotas.

Una sección no debe crearse simplemente porque "queda más profesional".

Debe aportar información.

---

# 33. Vistas auxiliares

Crear una vista auxiliar cuando:

- una superficie importante está inclinada;
- la geometría real no puede acotarse correctamente en las vistas principales;
- la vista auxiliar reduce ambigüedad.

Evitar crear vistas únicamente para colocar una cota que podría resolverse razonablemente de otra forma.

---

# 34. Detalles ampliados

Crear detalle cuando:

- el tamaño de un feature es demasiado pequeño;
- existe concentración de cotas;
- hay roscas/alojamientos complejos;
- el texto sería ilegible en la vista principal.

El detalle debe conservar una referencia inequívoca:

```text
Detalle A
```

---

# 35. Dimensiones generales

Las dimensiones generales:

- longitud total;
- anchura total;
- altura total;

deben tener una jerarquía visual propia.

No deberían mezclarse caóticamente con las cotas de features.

Ejemplo conceptual:

```text
          ←──── 300 ────→
       ┌──────────────────┐
       │  ●          ●    │
       │                  │
       │  ●          ●    │
       └──────────────────┘
          ← 100 →  ← 100 →
```

---

# 36. Evitar cotas que puedan deducirse

Si:

```text
300 = 100 + 100 + 100
```

y la tercera dimensión no aporta información independiente, no generar automáticamente las cuatro cotas.

Evaluar:

```text
InformationGain
```

antes de añadir una dimensión.

---

# 37. Redundancia

Crear un grafo de dependencias:

```text
A ── 50 ── B
B ── 30 ── C
A ── 80 ── C
```

Aquí:

```text
50 + 30 = 80
```

por lo que una de las tres relaciones puede ser redundante dependiendo de la intención funcional.

El sistema debe distinguir:

- redundancia matemática;
- redundancia funcional;
- redundancia informativa.

No eliminar automáticamente una cota sin conocer su intención.

---

# 38. Tolerancias

La tolerancia debe asociarse a la función.

No aplicar tolerancias pequeñas indiscriminadamente.

Clasificación:

```text
Critical
Functional
Manufacturing
General
Informational
```

Una tolerancia crítica puede justificar:

- cota específica;
- tolerancia geométrica;
- datum;
- sección;
- detalle.

---

# 39. Datums

Los datums deben representar preferentemente:

- superficies de apoyo;
- referencias de montaje;
- ejes funcionales;
- superficies de localización;
- referencias de inspección.

No elegir un datum únicamente porque sea fácil de detectar geométricamente.

---

# 40. Cotas funcionales y datums

Prioridad:

```text
DATUM
   ↓
FEATURE
   ↓
SIZE
   ↓
LOCATION
   ↓
TOLERANCE
```

Esto permite construir una cadena de intención.

---

# 41. Fabricación vs inspección

El plano debe ser útil para ambos.

Una dimensión puede ser:

```text
ManufacturingCritical = true
InspectionCritical = false
```

o:

```text
ManufacturingCritical = true
InspectionCritical = true
```

No todas las cotas de fabricación necesitan ser cotas de inspección independientes.

---

# 42. Reglas de densidad

Definir métricas por vista:

```text
DimensionCount
DimensionTextCount
GeometryEdgeCount
HiddenLineCount
AnnotationCount
OccupiedArea
FreeArea
CrossingCount
OverlapCount
```

Crear un:

```text
ViewClutterScore
```

pero utilizarlo como métrica interna, no como regla normativa.

---

# 43. Densidad de cotas

Una vista con muchas cotas no es necesariamente incorrecta.

Evaluar:

```text
Density =
AnnotationOccupiedArea / AvailableViewArea
```

y:

```text
CriticalDensity =
CriticalAnnotationArea / AvailableViewArea
```

Una alta densidad puede ser aceptable si las cotas siguen siendo fácilmente interpretables.

---

# 44. Distancia entre vistas

Las vistas deben mantener suficiente separación para:

- cotas;
- líneas auxiliares;
- símbolos;
- anotaciones.

No colocar automáticamente las vistas tan juntas como sea posible.

El layout debe reservar:

```text
ViewSpace
+
DimensionSpace
+
AnnotationSpace
```

---

# 45. Orden recomendado de colocación

No colocar cotas aleatoriamente.

Algoritmo:

```text
1. Colocar vistas.
2. Crear zonas de exclusión.
3. Colocar cotas P0.
4. Colocar cotas P1.
5. Colocar cotas P2.
6. Colocar cotas P3.
7. Agrupar.
8. AutoArrange.
9. Resolver conflictos.
10. Recalcular densidad.
11. Validar.
```

---

# 46. Orden de resolución de conflictos

Cuando una cota entra en conflicto:

```text
1. Mover texto.
2. Mover línea de cota.
3. Cambiar lado.
4. Cambiar capa.
5. Cambiar orientación.
6. Cambiar vista.
7. Crear sección/detalle.
8. Eliminar solamente si es redundante.
```

Nunca:

```text
Eliminar porque no cabe.
```

sin volver a evaluar su necesidad.

---

# 47. Función de coste para placement

Para cada candidato de posición:

```text
Cost =
    w1 * Overlap
  + w2 * Crossing
  + w3 * TextCollision
  + w4 * ViewInterference
  + w5 * DimensionLength
  + w6 * Clutter
  + w7 * UnnaturalGrouping
  + w8 * DistanceFromFeature
```

Minimizar:

```text
Cost
```

sujeto a restricciones normativas.

Las ponderaciones `w1...w8` son heurísticas y deben calibrarse con planos reales.

---

# 48. Restricciones duras y blandas

## Hard constraints

Si se incumplen, el plano falla:

```text
Texto ilegible
Cota ambigua
Feature sin definición necesaria
Cota incorrecta
Tolerancia contradictoria
Solapamiento crítico
Dimensión imposible de interpretar
```

## Soft constraints

Se penalizan:

```text
Cota algo alejada
Grupo ligeramente irregular
Espaciado no óptimo
Orden visual mejorable
Vista ligeramente desequilibrada
```

Esto es importante para el motor de QA.

---

# 49. Puntuación de calidad

No utilizar una única puntuación ciega.

Separar:

```text
CompletenessScore
CorrectnessScore
LegibilityScore
CompositionScore
NormativeScore
FunctionalScore
```

Ejemplo:

```text
QA =
{
    completeness: 96,
    correctness: 100,
    legibility: 91,
    composition: 94,
    normative: 98,
    functional: 97
}
```

Una puntuación global puede existir, pero no debe ocultar un fallo crítico.

---

# 50. Errores críticos

Clasificar como críticos:

```text
MissingCriticalDimension
AmbiguousDimension
WrongFeatureAssociation
WrongDiameter
WrongDepth
WrongTolerance
UnresolvedOverlap
UnreadableText
DimensionAcrossWrongView
FunctionalFeatureWithoutLocation
```

---

# 51. Lectura inversa de planos

El mismo motor debe funcionar en sentido contrario:

```text
PLANO
 ↓
Reconocimiento de vistas
 ↓
Reconocimiento de cotas
 ↓
Asociación cota ↔ geometría
 ↓
Reconocimiento de features
 ↓
Reconstrucción de intención
 ↓
Validación
```

Así el sistema puede analizar planos humanos existentes.

---

# 52. Comprobación de un plano existente

Para cada cota extraída:

```text
Dimension
{
    SourceGeometry,
    TargetGeometry,
    Value,
    Tolerance,
    View,
    Position,
    Orientation
}
```

comprobar:

### A. Valor

¿Coincide con el modelo?

### B. Asociación

¿La cota apunta al elemento correcto?

### C. Necesidad

¿La cota es necesaria?

### D. Redundancia

¿Existe otra cota que define lo mismo?

### E. Vista

¿Está en la vista adecuada?

### F. Legibilidad

¿Está correctamente colocada?

### G. Conflictos

¿Cruza o solapa?

### H. Función

¿Define una característica funcional?

---

# 53. Comparación CAD ↔ plano

Crear un grafo:

```text
CAD Feature
    |
    +-- DimensionIntent
            |
            +-- DrawingDimension
```

Ejemplo:

```text
CAD:
Hole_03
  Diameter = 12
  Center = (40,30)

Intent:
HoleSize
HoleLocationX
HoleLocationY

Drawing:
Ø12
40
30
```

Si falta:

```text
HoleLocationY
```

el sistema debe marcar:

```text
MissingFunctionalDimension
```

---

# 54. Lectura de planos humanos

No asumir que el plano contiene las mismas cotas que generaría el algoritmo.

Debe reconocer:

- cotas lineales;
- diámetros;
- radios;
- ángulos;
- profundidades;
- roscas;
- tolerancias;
- datums;
- posiciones;
- patrones;
- símbolos;
- referencias;
- secciones;
- detalles.

Después reconstruir una representación semántica.

---

# 55. Evidencia y confianza

Cada inferencia debe tener:

```text
Confidence
```

Ejemplo:

```text
HolePattern:
    confidence = 0.98

FunctionalDatum:
    confidence = 0.71
```

No utilizar inferencias de baja confianza como reglas duras.

---

# 56. Aprendizaje desde planos reales

Los 227 conjuntos de referencia deben utilizarse como:

```text
ReferenceBank
```

pero separar:

```text
NormativeRules
CompanyRules
ObservedPatterns
```

Un patrón observado en 100 planos no se convierte automáticamente en norma.

---

# 57. Qué extraer de cada plano de referencia

Guardar:

```text
DrawingID
PartType
Material
ManufacturingProcess
Views
ViewPositions
ViewScales

Dimensions
DimensionTypes
DimensionPositions
DimensionOrientations
DimensionGroups

Features
HolePatterns
Threads
Radii
Chamfers
Slots

Datums
GD&T

SheetSize
Margins

AnnotationDensity
OverlapCount
CrossingCount
```

---

# 58. Métricas para aprender "cómo acota un delineante"

Para cada cota:

```text
DistanceToFeature
DistanceToView
DistanceToOtherDimension
Angle
Orientation
Layer
Group
View
```

Para cada plano:

```text
Crossings
Overlaps
AverageDimensionDistance
DimensionDensity
ViewBalance
AnnotationBalance
```

Esto permite aprender patrones reales.

---

# 59. Aprender distribución, no copiar coordenadas

No almacenar simplemente:

```text
X = 184.3
Y = 97.2
```

porque depende del formato y escala.

Normalizar:

```text
RelativeX
RelativeY
RelativeToViewWidth
RelativeToViewHeight
DistanceToView
DistanceToNearestDimension
```

Así el conocimiento puede transferirse entre A3, A2, A1 y A0.

---

# 60. Patrones de composición

Detectar patrones:

### Patrón A — Dimensiones inferiores

```text
        VISTA
   ┌─────────────┐
   │             │
   └─────────────┘
      50   100
```

### Patrón B — Dimensiones laterales

```text
  50 │ ┌───────┐
 100 │ │       │
 150 │ │       │
     │ └───────┘
```

### Patrón C — Dos familias

```text
      100
  50  ┌───────┐
  80  │       │
 120  └───────┘
```

### Patrón D — Feature group

```text
       ●     ●
      ↕       ↕
     40       80

      ← 120 →
```

El algoritmo puede seleccionar el patrón con menor coste.

---

# 61. Regla de consistencia

Dentro de un mismo plano:

- mismas distancias de separación;
- mismo estilo de flechas;
- misma orientación de texto;
- mismo criterio para radios;
- mismo criterio para grupos;
- mismo comportamiento ante cotas pequeñas.

La consistencia entre vistas es una propiedad de calidad.

---

# 62. Consistencia entre planos

A nivel de proyecto:

```text
Part A
Part B
Part C
```

deberían compartir:

- plantilla;
- estilos;
- alturas de texto;
- flechas;
- unidades;
- tolerancias generales;
- criterios de vistas;
- reglas de agrupación.

Esto debe proceder de una configuración de empresa:

```text
CompanyDrawingStandard
```

---

# 63. Configuración recomendada

Crear:

```yaml
DrawingStandard:
  country: ES
  language: es
  unit_system: metric

  standards:
    dimensioning: ISO_129_1
    geometrical_tolerancing: ISO_1101
    datums: ISO_5459
    sizes: ISO_14405
    general_tolerances: ISO_2768

  layout:
    dimension_spacing: company_defined
    view_clearance: company_defined
    text_height: company_defined
    arrow_size: company_defined

  heuristics:
    prefer_functional_datums: true
    avoid_dimension_crossings: true
    group_similar_dimensions: true
    minimize_redundancy: true
    prefer_feature_natural_view: true
```

Los valores concretos deben venir de la plantilla/estándar de la empresa.

---

# 64. Reglas para diseño 3D

El sistema no debe limitarse a dibujar después.

Cuando se diseña el modelo 3D, debe detectar:

```text
Feature
 ↓
¿Tiene función?
 ↓
¿Tiene referencia?
 ↓
¿Puede acotarse claramente?
 ↓
¿La geometría permite una vista natural?
```

Si no:

```text
DesignWarning
```

Ejemplos:

- agujero sin referencia funcional clara;
- patrón difícil de acotar;
- superficies funcionales sin datum;
- geometría que requiere demasiadas vistas;
- dimensiones dependientes unas de otras;
- feature que queda oculto en todas las vistas naturales.

---

# 65. Diseño 3D "drawing-aware"

El modelo debería evaluarse también por:

```text
DrawingReadiness
```

Una pieza puede ser geométricamente válida pero difícil de documentar.

Crear:

```text
DrawingReadinessScore
```

basado en:

```text
FeatureRecognizability
Dimensionability
Viewability
DatumClarity
Manufacturability
```

---

# 66. Regla de diseño orientada a documentación

Siempre que sea posible:

> Diseñar geometría funcional de forma que pueda comunicarse inequívocamente en un plano.

Esto no significa modificar una pieza solo para hacer un plano bonito.

La prioridad sigue siendo:

```text
Function
Manufacturing
Inspection
Documentation
```

---

# 67. Casos que deben tener reglas específicas

El motor debe reconocer al menos:

```text
FlatPart
Block
Plate
Shaft
SteppedShaft
Tube
Pipe
Flange
Bracket
LBracket
UBracket
SheetMetal
BentSheet
Weldment
FrameMember
Hole
HolePattern
Thread
Counterbore
Countersink
Slot
Keyway
Pocket
Boss
Fillet
Chamfer
Cone
Sphere
Taper
BearingSeat
MountingFace
SymmetricFeature
MirrorFeature
PatternFeature
```

---

# 68. Reglas específicas para simetría

Si una pieza es simétrica:

```text
      │
──────┼──────
      │
```

utilizar el eje de simetría como referencia cuando sea apropiado.

Evitar repetir cotas idénticas a ambos lados si una cota respecto al eje define correctamente ambas posiciones.

---

# 69. Reglas para elementos repetidos

Si existen:

```text
Feature_1
Feature_2
Feature_3
Feature_4
```

determinar:

```text
SameGeometry?
SameFunction?
SameSize?
SameSpacing?
SameOrientation?
```

Si sí:

```text
Pattern
```

en lugar de cuatro cotas independientes.

---

# 70. Reglas para geometría espejada

Si un feature es el resultado de un mirror:

```text
Original
    ↕
Mirror
```

evaluar si basta con:

```text
eje de simetría
+
una definición
```

en lugar de duplicar toda la información.

---

# 71. Regla para dimensiones de referencia

Las dimensiones de referencia no deben confundirse con dimensiones que gobiernan la fabricación.

Clasificar explícitamente:

```text
Driving
Reference
Inspection
Informational
```

Esto debe quedar registrado internamente.

---

# 72. QA visual automático

El validador debe detectar:

```text
[ ] Texto solapado
[ ] Flechas solapadas
[ ] Líneas cruzadas
[ ] Cota atravesando vista incorrecta
[ ] Cota sobre texto
[ ] Cota sobre símbolo
[ ] Cota demasiado próxima a otra
[ ] Cota demasiado alejada
[ ] Vista congestionada
[ ] Espacio vacío excesivo
[ ] Grupo incoherente
[ ] Orientación incorrecta
[ ] Dimensión duplicada
[ ] Feature sin dimensión
[ ] Feature con dimensión ambigua
```

---

# 73. Métrica de equilibrio de hoja

No llenar simplemente el centro de la hoja.

Evaluar:

```text
OccupiedArea
EmptyArea
LeftRightBalance
TopBottomBalance
ViewDistribution
AnnotationDistribution
```

Una hoja puede tener un plano correcto pero una composición visual deficiente.

---

# 74. Regla de espacio vacío

El espacio vacío no es necesariamente un error.

Debe distinguirse:

```text
UsefulWhiteSpace
```

de:

```text
UnusedSpace
```

El espacio alrededor de vistas y cotas ayuda a separar grupos.

No intentar maximizar automáticamente el área ocupada.

---

# 75. No usar AutoArrange como autoridad

`AutoArrange` debe ser:

```text
PostProcessor
```

no:

```text
DecisionMaker
```

El sistema debe decidir:

```text
qué
dónde
por qué
```

y AutoArrange solamente ayudar a resolver pequeños conflictos.

---

# 76. View Authority

Crear una autoridad explícita:

```text
ViewAuthorityEngine
```

que decida:

```text
Feature -> PreferredView
Dimension -> PreferredView
Annotation -> PreferredZone
```

Una vez tomada la decisión:

```text
AutoArrange
```

no debe cambiar la semántica.

---

# 77. Dimension Authority

Crear:

```text
DimensionAuthorityEngine
```

responsable de:

- existencia;
- prioridad;
- redundancia;
- grupo;
- vista;
- orientación;
- tolerancia.

---

# 78. Composition Authority

Crear:

```text
CompositionAuthorityEngine
```

responsable de:

- posiciones;
- separación;
- agrupación;
- densidad;
- equilibrio;
- conflictos.

Separar esto del motor que decide qué cotas existen.

---

# 79. Flujo recomendado para tu arquitectura actual

Encaja con:

```text
PartDimensionPipeline
```

de esta forma:

```text
PartDimensionPipeline
│
├── FeatureRecognition
│
├── FunctionalAnalysis
│
├── DatumPlanner
│
├── DimensionPlanner
│
├── ViewAuthorityEngine
│
├── DimensionPlacementPlanner
│
├── CompositionAuthorityEngine
│
├── InventorDimensionExecutor
│
└── DrawingQA
```

---

# 80. Contrato entre módulos

## DimensionPlanner

Entrada:

```text
StructureInfo
PartGeometry
Features
Datums
ModelDimensions
```

Salida:

```text
DimensionIntent[]
```

## ViewAuthorityEngine

Entrada:

```text
DimensionIntent[]
Views
```

Salida:

```text
ViewAssignment[]
```

## PlacementPlanner

Entrada:

```text
DimensionIntent[]
ViewAssignment[]
DrawingLayout
```

Salida:

```text
PlacementPlan[]
```

## Inventor executor

Entrada:

```text
PlacementPlan[]
```

Salida:

```text
Inventor Drawing
```

## QA

Entrada:

```text
Drawing
DimensionIntent[]
PlacementPlan[]
```

Salida:

```text
QualityReport
```

---

# 81. Reglas de prioridad para placement

Orden recomendado:

```text
1. Functional dimensions
2. Critical tolerances
3. Overall dimensions
4. Feature dimensions
5. Pattern dimensions
6. Manufacturing details
7. Reference dimensions
```

No significa que este sea siempre el orden físico en la hoja; es el orden de decisión del algoritmo.

---

# 82. Estado de cada cota

Cada dimensión debería pasar por:

```text
Candidate
    ↓
Accepted
    ↓
Assigned
    ↓
Placed
    ↓
Validated
```

O:

```text
Candidate
    ↓
Rejected
```

con motivo:

```text
Redundant
Unnecessary
Ambiguous
WrongView
LowConfidence
Conflicting
```

---

# 83. Registro de decisiones

Cada plano generado debería almacenar:

```json
{
  "dimension": "D_034",
  "feature": "HolePattern_01",
  "decision": "accepted",
  "view": "Front",
  "reason": [
    "functional_feature",
    "natural_circular_representation",
    "low_clutter"
  ],
  "placement": {
    "zone": "bottom_outer",
    "layer": 2
  }
}
```

Esto será muy útil para tu TFG.

---

# 84. Explicabilidad

El sistema debería poder responder:

> ¿Por qué esta cota está aquí?

Ejemplo:

```text
Ø12 está en la vista lateral porque el agujero
se representa como círculo y permite identificar
directamente el diámetro.

La posición 40 mm se coloca desde el datum A porque
el feature está asociado funcionalmente a A.

La dimensión 120 mm se coloca como dimensión general
porque define la longitud total de la pieza.
```

---

# 85. Regla de trazabilidad

Toda decisión automática debe poder relacionarse con:

```text
CAD Feature
        ↓
DimensionIntent
        ↓
View
        ↓
Placement
        ↓
Rendered Dimension
        ↓
QA result
```

Esto permite depurar el sistema.

---

# 86. Datos que deben guardarse para entrenar/calibrar

Para cada plano:

```text
PartID
DrawingID
FeatureID
DimensionID

FeatureType
DimensionType
View
Position
Orientation
Group

Scale
SheetSize

DistanceToGeometry
DistanceToOtherDimension
Crossings
Overlaps

Datum
Tolerance
FunctionalPriority
```

Esto permite comparar:

```text
Automático vs Delineante
```

de forma cuantitativa.

---

# 87. Métrica de similitud con delineante

No comparar solamente:

```text
¿La cota existe?
```

Comparar:

```text
Feature coverage
Dimension correctness
View choice
Dimension grouping
Placement similarity
Clutter
Crossings
White-space distribution
```

Una cota en una posición diferente puede ser perfectamente correcta.

Por tanto:

> La comparación debe medir calidad y no copiar coordenadas.

---

# 88. Reglas de validación antes de exportar

Checklist:

```text
[ ] Todas las features críticas definidas
[ ] No existen cotas funcionales faltantes
[ ] No existen cotas ambiguas
[ ] No existen cotas redundantes injustificadas
[ ] Todas las cotas están en una vista adecuada
[ ] Todas las cotas son legibles
[ ] No existen solapamientos críticos
[ ] No existen cruces problemáticos
[ ] Los grupos son coherentes
[ ] Las dimensiones generales están presentes
[ ] Los agujeros están correctamente definidos
[ ] Las profundidades están definidas
[ ] Roscas correctamente indicadas
[ ] Radios/chaflanes correctamente indicados
[ ] Datums coherentes
[ ] Tolerancias coherentes
[ ] Escala adecuada
[ ] Formato adecuado
[ ] Cajetín correcto
```

---

# 89. Clasificación de errores

## E01 — Geometría sin definir

Feature importante sin dimensiones suficientes.

## E02 — Cota redundante

La información ya queda determinada.

## E03 — Cota ambigua

No queda claro qué geometría controla.

## E04 — Vista incorrecta

La cota está en una vista donde la característica no se interpreta bien.

## E05 — Colisión

Texto/elementos superpuestos.

## E06 — Mala composición

Distribución visual deficiente.

## E07 — Falta funcional

Feature funcional sin posición/tamaño/tolerancia suficiente.

## E08 — Inconsistencia

La misma regla se aplica de forma diferente en el mismo plano.

## E09 — Norma

La representación contradice una regla normativa aplicable.

## E10 — Baja confianza

La IA no tiene suficiente evidencia para decidir automáticamente.

---

# 90. Política ante incertidumbre

Nunca inventar una intención funcional.

Si:

```text
confidence < threshold
```

usar:

```text
ReviewRequired
```

Ejemplo:

```text
WARNING:
No se puede determinar con suficiente confianza
si el agujero Ø10 es funcional o auxiliar.
Revisión requerida.
```

---

# 91. Diferenciar regla normativa de aprendizaje

Guardar cada regla con:

```text
RuleSource
```

Valores:

```text
ISO
UNE
Company
Expert
Observed
Experimental
```

Ejemplo:

```json
{
  "rule": "avoid_dimension_crossing",
  "source": "company/expert",
  "hard": false,
  "confidence": 0.97
}
```

---

# 92. Banco de reglas recomendado

Crear:

```text
Rules/
│
├── Standards/
│   ├── ISO129.md
│   ├── ISO1101.md
│   ├── ISO5459.md
│   └── ISO14405.md
│
├── Features/
│   ├── Holes.md
│   ├── Threads.md
│   ├── Slots.md
│   ├── Shafts.md
│   ├── Chamfers.md
│   └── Fillets.md
│
├── Views/
│   ├── ViewSelection.md
│   └── SectionRules.md
│
├── Layout/
│   ├── DimensionPlacement.md
│   ├── Spacing.md
│   └── CollisionRules.md
│
├── Company/
│   └── CompanyStandard.md
│
└── Experimental/
    └── LearnedHeuristics.md
```

---

# 93. Regla de oro para el sistema

Las reglas deben aplicarse en este orden:

```text
1. Normativa
2. Función
3. Fabricación
4. Inspección
5. Legibilidad
6. Composición
7. Estética
```

La estética nunca debe corregir una decisión funcional incorrecta.

---

# 94. Aplicación a la lectura de planos

Para leer un plano existente:

```text
1. Detectar formato y escala.
2. Detectar vistas.
3. Detectar features.
4. Detectar cotas.
5. Asociar cotas a features.
6. Detectar datums.
7. Detectar tolerancias.
8. Reconstruir intención.
9. Detectar inconsistencias.
10. Generar QualityReport.
```

---

# 95. Aplicación durante el diseño 3D

Durante el diseño:

```text
Feature creado
      ↓
¿Es funcional?
      ↓
¿Tiene referencia?
      ↓
¿Tiene tamaño?
      ↓
¿Tiene posición?
      ↓
¿Necesita tolerancia?
      ↓
¿Puede documentarse claramente?
      ↓
OK / DesignWarning
```

---

# 96. Aplicación durante la generación del plano

```text
3D
 ↓
Features
 ↓
Intent
 ↓
Views
 ↓
Dimensions
 ↓
Groups
 ↓
Placement
 ↓
Collision resolution
 ↓
QA
```

---

# 97. Principio para calibrar con tus planos reales

No intentar alcanzar:

```text
100% de coincidencia de coordenadas
```

con los planos de referencia.

Utilizar los planos para aprender:

```text
Preferencias de vista
Preferencias de agrupación
Espaciados
Orden de cotas
Densidad
Patrones de colocación
Tratamiento de features
```

y contrastar esas preferencias con las normas.

---

# 98. Criterio de aceptación

Una generación automática puede considerarse válida si:

```text
FunctionalCompleteness >= threshold
DimensionCorrectness >= threshold
CriticalOverlap = 0
CriticalAmbiguity = 0
NormativeViolations = 0
UnreadableDimensions = 0
```

Las métricas visuales pueden utilizarse como optimización:

```text
Clutter ↓
Crossings ↓
DistanceToFeature ↓
GroupingError ↓
```

pero nunca deben permitir que un error funcional pase la validación.

---

# 99. Próximas extensiones

El sistema puede incorporar posteriormente:

- reconocimiento de tolerancias;
- optimización multiobjetivo;
- aprendizaje a partir de planos humanos;
- clasificación de procesos de fabricación;
- selección automática de escala;
- selección automática de formato;
- selección de secciones;
- detección de features funcionales;
- recomendación de datums;
- comparación CAD ↔ PDF/IDW;
- explicación automática de decisiones;
- detección de inconsistencias entre planos de una misma máquina.

---

# 100. Resumen operativo

La filosofía completa puede resumirse como:

```text
NO:
"¿Qué dimensiones tiene el modelo?"

SÍ:
"¿Qué necesita saber el fabricante?"

        ↓

"¿Qué necesita comprobar?"

        ↓

"¿Qué características son funcionales?"

        ↓

"¿Qué referencias las gobiernan?"

        ↓

"¿Qué dimensiones/tolerancias las definen?"

        ↓

"¿Cuál es la vista más clara?"

        ↓

"¿Dónde debe colocarse la anotación?"

        ↓

"¿Cómo agruparla con las demás?"

        ↓

"¿Hay conflictos visuales?"

        ↓

"¿El plano puede fabricarse e inspeccionarse?"

        ↓

"¿La representación cumple la normativa
y el estándar de empresa?"
```

## Principio final

> **El modelo 3D define la geometría.  
> El plano define la intención de fabricación e inspección.  
> El motor de acotación debe transformar una en la otra sin perder información, introducir ambigüedad ni sacrificar legibilidad.**
