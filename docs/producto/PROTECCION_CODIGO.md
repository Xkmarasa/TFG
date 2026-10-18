# Protección del código del producto (tarea P8)

Evaluación del 2026-10-18 (E-099, tarea del autor A16). Qué se puede hacer, a coste cero, para que el código del producto no se pueda leer o copiar con facilidad antes de distribuirlo fuera de un contrato.

## Qué se distribuye hoy

- **Complemento y motor en C# (.NET 8):** `SyntheticGen.AddIn.dll`, `SyntheticGen.dll`, `SyntheticGen.Intenciones.dll` y `Planos.Geometria.dll`. Un descompilador gratuito (ILSpy, dnSpy) los devuelve casi como el código fuente, con los nombres de clases y métodos.
- **Parte Python:** `python\src` y `python\scripts`, en código fuente (`.py`).
- **No se distribuye:** ni el código de 3DDescomposer, ni las bibliotecas de Autodesk, ni los `.pdb` (el instalador los quita, E-095), ni la clave privada de las licencias (E-096).

## Opciones

| Opción | Qué protege | Coste y requisitos | Valoración |
|---|---|---|---|
| **Obfuscar** (licencia MIT; herramienta de NuGet que admite .NET 8) | Cambia los nombres de clases, métodos y campos privados. El código descompilado sigue funcionando, pero cuesta más de leer | Gratis. Hay que descargarla de NuGet: **lo decide el autor** (A16). Habría que excluir lo que Inventor carga por nombre (la clase del complemento) y volver a pasar la prueba de los cuatro botones | Es la única gratuita que admite .NET 8. Solo renombra: no oculta el flujo del programa ni impide modificarlo |
| ConfuserEx y sus derivados | Renombrado, flujo de control y antimanipulación | Gratis | No sirve: solo admite .NET Framework y el proyecto está parado |
| Ofuscadores comerciales | Flujo de control, cifrado de textos, antimanipulación | De pago | Fuera de la restricción de coste cero |
| Python compilado (`.pyc`) en lugar de `.py` | Que no se lea el código Python a simple vista | Gratis, sin descargas (`compileall` del propio Python incluido) | Protección débil: un `.pyc` se descompila. Solo funciona con la misma versión de Python, la que va en el paquete |

## Lo que protege de verdad

- **La licencia de uso (P5) y la propiedad intelectual.** Ninguna ofuscación impide del todo copiar o modificar un programa .NET. Lo que protege el producto son los términos de la licencia (autor con su asesor, A14) y poder demostrar la autoría. El repositorio es privado y su historial muestra cómo se escribió cada parte.
- **La licencia firmada (E-096) no depende de ocultar nada.** El complemento solo lleva la clave pública; sin la clave privada no se puede fabricar una licencia válida. Sí se puede modificar la DLL para saltarse la comprobación, con ofuscación o sin ella. Por eso la comprobación sirve para clientes de buena fe, no contra quien quiera piratearlo.
- **Lo más valioso no está solo en el código.** Las reglas, los modelos medidos de Inventor y el aprendizaje del estilo salen de un trabajo de medida (A/B, verdad del PDF) que no se reproduce copiando la DLL.

## Recomendación

1. **Antes de la tienda:** pasar Obfuscar al compilar el producto (`Construir-Producto.ps1`), si el autor da permiso para descargarlo, y repetir la prueba de los cuatro botones (`Probar-Producto.ps1`).
2. **Antes de distribuir fuera de un contrato:** los términos de la licencia de uso (P5, con el asesor).
3. **Para los pilotos con contrato:** no hace falta ofuscar; la protección es el contrato de confidencialidad.
4. **Python:** no compensa compilarlo a `.pyc`, porque protege poco y complica los errores. Si se quiere, es un paso de `Construir-Producto.ps1` sin descargas.

Fuentes: listados de Obfuscar.GlobalTool en NuGet (licencia MIT, compatible con net8.0) y repositorios de ConfuserEx y ConfuserEx2 en GitHub (.NET Framework hasta la 4.8), consultados el 2026-10-18.
