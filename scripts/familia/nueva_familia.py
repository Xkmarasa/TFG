"""Esqueleto de una familia de piezas nueva (V4, docs/PLANTILLA_FAMILIA.md).

Uso: python scripts/familia/nueva_familia.py <clave> <Clase> "<Nombre legible>" <COD> <carpeta>
     p. ej.: python scripts/familia/nueva_familia.py pasador Pasador "Pasador cilíndrico" PAS pasadores

Escribe cuatro archivos nuevos que compilan desde el principio (los cuerpos que hay que programar lanzan una excepción
«PENDIENTE») y lista dónde registrar la familia. No modifica ningún archivo existente y no sobrescribe nada.
"""
import os
import re
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GEN = os.path.join(RAIZ, "cad", "tools", "SyntheticGen")
INT = os.path.join(RAIZ, "cad", "tools", "SyntheticGen.Intenciones")


def plantillas(clave, clase, nombre, cod, carpeta):
    return {
        os.path.join(INT, f"Familia{clase}.cs"): f'''namespace SyntheticGen;

/// <summary>
/// {nombre}: parámetros en mm. PENDIENTE: sistema de coordenadas del modelo (origen y sentido de cada eje) y significado de
/// cada parámetro, con su rango real en las piezas del cliente.
/// </summary>
public sealed record {clase}Params(double L, double D);

/// <summary>Intenciones de acotación de la familia {nombre}: QUÉ se acota, desde qué referencia y en qué vista.</summary>
public static class Intenciones{clase}
{{
    public static List<DimensionIntent> Derivar({clase}Params p) => new()
    {{
        // PENDIENTE: una intención por cota, con su regla y la norma que la respalda.
        new DimensionIntent
        {{
            Id = "L1", Tipo = TipoCota.Lineal, ValorMm = p.L, Feature = "longitud total", Prioridad = "P1",
            Regla = "PENDIENTE regla", Norma = "UNE-EN ISO 129-1", Orientacion = Orientacion.Horizontal,
            VistasPermitidas = {{ "alzado" }},
        }},
    }};
}}
''',
        os.path.join(GEN, f"{clase}.cs"): f'''using Inventor;

namespace SyntheticGen;

/// <summary>Modelo de la familia {nombre}: parámetros al azar y pieza de Inventor a partir de ellos.</summary>
public static class {clase}
{{
    /// <summary>Parámetros al azar dentro de los rangos reales de la familia (dataset sintético y pruebas).</summary>
    public static {clase}Params Sample(Random rnd) =>
        throw new NotImplementedException("PENDIENTE: rangos de los parámetros de {nombre}");

    /// <summary>Pieza de Inventor (IPT) a partir de los parámetros.</summary>
    public static PartDocument BuildPart(Application app, {clase}Params p, string ruta, Action<string> log) =>
        throw new NotImplementedException("PENDIENTE: modelado de {nombre} (bocetos, extrusiones, taladros)");
}}
''',
        os.path.join(GEN, f"{clase}Drawing.cs"): f'''using Inventor;

namespace SyntheticGen;

/// <summary>Plano de la familia {nombre}: vistas, anclas sobre la geometría real y cotas de las intenciones aceptadas. La
/// colocación final y el control los hace el pipeline común (Batch.Finalizar).</summary>
public static class {clase}Drawing
{{
    public static DrawingKit Build(Application app, PartDocument part, {clase}Params p, string id, Action<string> log) =>
        throw new NotImplementedException("PENDIENTE: vistas y cotas de {nombre} con DrawingKit (ver EscuadraDrawing)");
}}

public sealed class Familia{clase} : IFamilia
{{
    public string Codigo => "{cod}"; public string Carpeta => "{carpeta}"; public string Nombre => "{nombre}";
    public object Sample(Random rnd) => {clase}.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {{
        var fp = ({clase}Params)p;
        var part = {clase}.BuildPart(app, fp, ipt, log);
        return (part, {clase}Drawing.Build(app, part, fp, id, log));
    }}
}}
''',
        os.path.join(GEN, f"Lector{clase}.cs"): f'''using Inventor;

namespace SyntheticGen;

/// <summary>Lectura de una pieza de la familia {nombre} (IPT o STEP del cliente): sus parámetros, lo no reconocido y los avisos.</summary>
public static class Lector{clase}
{{
    public sealed record Lectura({clase}Params? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos);

    public static Lectura Leer(PartDocument part) =>
        throw new NotImplementedException("PENDIENTE: lectura de {nombre} a partir de las caras del modelo (ver LectorEscuadra)");
}}
''',
    }


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) != 6:
        print(__doc__)
        return 2
    clave, clase, nombre, cod, carpeta = sys.argv[1:]
    if not re.fullmatch(r"[a-z][a-z0-9-]*", clave) or not re.fullmatch(r"[A-Z][A-Za-z0-9]*", clase) or not re.fullmatch(r"[A-Z]{3}", cod):
        print("clave en minúsculas, Clase en PascalCase y COD de 3 mayúsculas", file=sys.stderr)
        return 2
    archivos = plantillas(clave, clase, nombre, cod, carpeta)
    existentes = [a for a in archivos if os.path.exists(a)]
    if existentes:
        print("Ya existen (no se sobrescribe nada):\n  " + "\n  ".join(existentes), file=sys.stderr)
        return 1
    for ruta, texto in archivos.items():
        with open(ruta, "w", encoding="utf-8", newline="\n") as f:
            f.write(texto)
        print("creado", os.path.relpath(ruta, RAIZ))
    print(f"""
Falta registrar la familia (docs/PLANTILLA_FAMILIA.md, paso 6):
  · PlanoPieza.Alinear{clase}: static void (PartDocument, Action<string>) que lleva la copia al sistema de coordenadas del builder
  · PlanoPieza.Familias:  ["{clave}"] = new("{carpeta}", "{nombre}", p => {{ var l = Lector{clase}.Leer(p); return new(l.Params, l.Eje, l.NoReconocido, l.Avisos); }}, Alinear{clase}, (p, l) => l.Params != null, (app, part, prm, id, log) => {clase}Drawing.Build(app, part, ({clase}Params)prm, id, log)),
  · PlanoPieza.Volumen:   {clase}Params x => <volumen en mm³>,
  · PlanoPieza.Detectar:  "{clave}" en el orden de prueba (de la más específica a la más general)
  · Program.cs:           "{clave}" => new Familia{clase}() en --lote, y --leer-{clave} / --plano-{clave}
  · SyntheticGen.Tests:   casos de Intenciones{clase}.Derivar""")
    return 0


if __name__ == "__main__":
    sys.exit(main())
