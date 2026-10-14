# Binarios de terceros para montar el producto

Esta carpeta no se versiona salvo este README (`.gitignore`). Aquí se dejan los archivos de terceros que `cad/tools/Construir-Producto.ps1` mete en el paquete del producto.

| Archivo | Para qué | De dónde | Licencia |
|---|---|---|---|
| `python-3.x.y-embed-amd64.zip` | Python incluido en el paquete (tarea P4): el cliente no tiene que instalar Python para los informes | python.org, «Windows embeddable package (64-bit)» | PSF License: permite redistribuirlo; el zip lleva `LICENSE.txt`, que queda en `python\runtime` |

Versión en uso (2026-10-14): `python-3.14.8-embed-amd64.zip`, 12.601.679 bytes, SHA-256 `a93abe456ab01bd96d7a085b3cdb6566b3063f4241360d114142fbdb07f0a310` (el mismo que publica la página de la versión en python.org).

`Construir-Producto.ps1` usa la versión más alta que encuentre aquí, o la que se le pase con `-PythonEmbebido <zip>`. Sin el zip, el paquete se monta igual y el instalador busca un Python 3.10+ en el equipo del cliente.

Antes de añadir otro archivo de terceros, comprobar que su licencia permite redistribuirlo y anotarlo en `docs/AUDITORIA_PROPIEDAD.md`.
