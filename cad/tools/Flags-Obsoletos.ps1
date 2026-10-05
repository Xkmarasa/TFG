# ============================================================================
# Flags-Obsoletos.ps1 (93a-septies) - DETECTOR DE DOCUMENTACION DE FLAG CADUCADA.
#
# La leccion que lo motiva: `DimensionViewAssignmentPlanner` documentaba "apagado
# por defecto" cuando `EnableGlobalViewAssignment` llevaba 14 tandas ENCENDIDO. Un
# analista externo lo leyo, se lo creyo, y propuso "activarlo" como primer paso de
# su plan. La documentacion obsoleta es mas peligrosa que la ausencia de
# documentacion: no deja un hueco, DIRIGE MAL el trabajo.
#
# Que hace: por cada `public/internal static bool Enable* = true|false;` compara el
# VALOR con lo que dicen sus comentarios inmediatos (y el resumen XML del fichero)
# y avisa cuando se contradicen.
#
# Y desde la 96a hace lo MISMO con los `.md` de documentacion/ (menos el HISTORIAL,
# que es bitacora): si una tabla afirma "Flag OFF" y el codigo lleva `true`, avisa.
# Nacio de un caso real: PENDIENTES decia que D9 estaba OFF y llevaba ON 3 tandas.
#
# Y desde la 97a, lo mismo con los KNOBS NUMERICOS (`static int/double`): si un .md
# escribe `Knob = N` y el codigo lleva otro numero, avisa. Tambien de un caso real:
# CONTEXTO (x2), PENDIENTES y la auditoria afirmaban `MaxScaleReductionRungs = 0`
# ("apagado con medida") y el codigo lleva 1 desde la 54a - y los cinco perfiles de
# calibracion tambien. Se razonaban decisiones (B3/B4) sobre ese valor inexistente.
#
#   .\tools\Flags-Obsoletos.ps1
#   .\tools\Flags-Obsoletos.ps1 -Detalle
#   .\tools\Flags-Obsoletos.ps1 -SoloCodigo    # salta las pasadas de los .md
#
# Salida: 0 = coherente; 1 = hay contradicciones (para poder encadenarlo en CI).
# ============================================================================
[CmdletBinding()]
param([switch]$Detalle, [switch]$SoloCodigo)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

# Frases que afirman que un flag esta APAGADO / ENCENDIDO. Se buscan en los
# comentarios de las 12 lineas anteriores a la declaracion (el bloque XML tipico).
$diceOff = @('OFF por defecto', 'apagado por defecto', 'apagada por defecto',
             'OFF \(default\)', 'por defecto: false', 'default = false')
# El vocabulario REAL de la casa para "esto quedo encendido": ACTIVADO / ADOPTADO / ENCENDIDO, que
# es el que usan las A/B al aceptar un flag. Dos afinados que costaron sus falsos positivos:
#  - 'ADOPTADO' faltaba, y marcaba EnableViewRecipes (cuyo bloque SI cuenta su adopcion).
#  - Al anadirlo, marcaba EnableRecipeBudget porque su comentario menciona otro flag
#    ("DimensionBudgetLimit = 120, adoptado por rendimiento"). De ahi el requisito de MAYUSCULAS:
#    en esta casa la afirmacion sobre el PROPIO flag se escribe gritada (ADOPTADO/ACTIVADO/OFF),
#    y la prosa en minuscula suele hablar de OTRA cosa.
$diceOn  = @('ON por defecto', 'ADOPTAD[OA]\b', 'ACTIVADO', 'ACTIVA a ', 'ENCENDIDO',
             'ON \(default\)', 'por defecto: true', 'default = true', 'pasan a ON')

$contradicciones = @()
$revisados = 0

$ficheros = Get-ChildItem src -Recurse -Filter *.cs |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }

foreach ($f in $ficheros) {
    $lineas = Get-Content $f.FullName
    for ($i = 0; $i -lt $lineas.Count; $i++) {
        $m = [regex]::Match($lineas[$i],
            '^\s*(?:public|internal)\s+static\s+bool\s+(\w+)\s*=\s*(true|false)\s*;')
        if (-not $m.Success) { continue }

        $nombre = $m.Groups[1].Value
        $valor  = $m.Groups[2].Value
        $revisados++

        # Contexto = el bloque de comentario CONTIGUO a la declaracion (se sube mientras haya
        # comentario o linea vacia y se para en el primer codigo). Ni ventana fija ni adivinar:
        # con ventana fija de 24 lineas el contexto se colaba en el bloque del flag ANTERIOR y
        # producia contradicciones fantasma; con ventana corta solo se veia la advertencia original
        # de un bloque que SI cuenta su adopcion. El bloque contiguo es exactamente lo que un
        # lector humano atribuye a este flag.
        $bloque = @($lineas[$i])
        $j = $i - 1
        while ($j -ge 0 -and ($lineas[$j] -match '^\s*(///|//)' -or $lineas[$j] -match '^\s*$')) {
            $bloque += $lineas[$j]; $j--
        }
        $contexto = $bloque -join ' '

        # -casesensitive a proposito (ver la nota de $diceOn): la afirmacion sobre el PROPIO flag va
        # en mayusculas en este arbol; la prosa en minuscula habla casi siempre de otro interruptor.
        $afirmaOff = $false; $afirmaOn = $false
        foreach ($p in $diceOff) { if ($contexto -match $p) { $afirmaOff = $true } }
        foreach ($p in $diceOn)  { if ($contexto -cmatch $p) { $afirmaOn  = $true } }

        # Un comentario que diga las DOS cosas suele ser historia ("estaba OFF, se ACTIVO"):
        # no se marca, porque el relato es legitimo. Solo la contradiccion limpia.
        if ($afirmaOff -and -not $afirmaOn -and $valor -eq 'true') {
            $contradicciones += [pscustomobject]@{
                Flag = $nombre; Valor = $valor; Dice = 'OFF'
                Fichero = (Resolve-Path -Relative $f.FullName); Linea = $i + 1
            }
        }
        elseif ($afirmaOn -and -not $afirmaOff -and $valor -eq 'false') {
            $contradicciones += [pscustomobject]@{
                Flag = $nombre; Valor = $valor; Dice = 'ON'
                Fichero = (Resolve-Path -Relative $f.FullName); Linea = $i + 1
            }
        }
    }
}

# =============================================================================
#  SEGUNDA PASADA (96a) - LOS .md CONTRA EL CODIGO
#
#  Por que existe: la primera pasada compara el valor de un flag con SU COMENTARIO,
#  y nada comparaba los .md con el codigo. Cazado en la 96a: PENDIENTES decia
#  "D9: Flag OFF con evidencia" y `EnableConjuntoAcotado` llevaba `true` DESDE la
#  93a-sexies (el comentario del codigo estaba bien; la tabla iba por detras). Es el
#  MISMO fallo que motivo este detector, en el unico sitio donde no lo habia - y
#  estuvo a punto de torcer la planificacion de una tanda entera.
#
#  DISCIPLINA (la misma que la pasada de codigo, para no fabricar hallazgos):
#   - El HISTORIAL queda FUERA: es bitacora y relata el pasado POR DISENO. "lo dejo
#     OFF" alli es correcto, no una contradiccion.
#   - Una linea que afirma las DOS cosas ("estaba OFF, se ACTIVO") es relato
#     legitimo y no se marca. Solo la contradiccion limpia.
#   - Se mira LINEA a LINEA (en estos .md una fila de tabla es una linea): una
#     afirmacion vale para el flag que se nombra en esa misma linea, no para el
#     documento entero.
# =============================================================================
$docs = @()
if (-not $SoloCodigo) {
    $docs = Get-ChildItem (Join-Path $repo 'documentacion') -Filter *.md -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -notlike 'HISTORIAL_TANDAS*' -and $_.Name -ne 'CONTEXTO_HISTORICO.md' }
}

# Afirmaciones EN PROSA. Van en mayusculas a proposito: en esta casa el estado de un
# flag se escribe gritado (OFF / ADOPTADO / ACTIVO), y la prosa en minuscula suele
# hablar de otra cosa.
$docDiceOff = @('Flag OFF', 'flag OFF', 'queda OFF', 'sigue OFF', 'OFF por defecto',
                'REVERTIDO', 'sigue en `?false`?', 'lo dejo OFF', 'lo dej. OFF', 'en OFF')
# ADOPT\w* / ACTIV\w* / ENCEND\w* y no las formas cerradas: la primera version usaba
# `ADOPTAD[OA]` y NO cazaba "se ADOPTO", que es como lo escribe media documentacion.
# Sus tres primeros hallazgos fueron los tres FALSOS por eso — y el detector que
# fabrica hallazgos falsos hace exactamente el dano que pretende evitar.
$docDiceOn  = @('ADOPT\w*', 'ACTIV\w*', 'ENCEND\w*', 'ON por defecto',
                'flag ON', 'Flag ON', 'en ON\b')

$valorDe = @{}
foreach ($f in $ficheros) {
    $lineas = Get-Content $f.FullName
    for ($i = 0; $i -lt $lineas.Count; $i++) {
        $m = [regex]::Match($lineas[$i],
            '^\s*(?:public|internal)\s+static\s+bool\s+(\w+)\s*=\s*(true|false)\s*;')
        if ($m.Success) { $valorDe[$m.Groups[1].Value] = $m.Groups[2].Value }
    }
}

$contraDocs = @()
$docsRevisados = 0
foreach ($d in $docs) {
    $docsRevisados++
    $lineas = Get-Content $d.FullName
    for ($i = 0; $i -lt $lineas.Count; $i++) {
        $linea = $lineas[$i]
        foreach ($flag in $valorDe.Keys) {
            if ($linea -notmatch "\b$flag\b") { continue }

            $valor = $valorDe[$flag]

            # Una linea que ESCRIBE el valor real del flag lo esta DESCRIBIENDO, no
            # afirmando otra cosa ("...decia OFF y llevaba `true` desde la 93a"). Sin
            # esta regla, la propia fila que documenta una contradiccion ya corregida
            # se marca como contradiccion — que fue el 3er falso positivo del estreno.
            if ($linea -match "``?$valor``?") { continue }

            $afirmaOff = $false; $afirmaOn = $false
            foreach ($p in $docDiceOff) { if ($linea -match $p)  { $afirmaOff = $true } }
            foreach ($p in $docDiceOn)  { if ($linea -cmatch $p) { $afirmaOn  = $true } }
            if ($afirmaOff -and $afirmaOn) { continue }   # relato legitimo
            if (($afirmaOff -and $valor -eq 'true') -or ($afirmaOn -and $valor -eq 'false')) {
                $contraDocs += [pscustomobject]@{
                    Flag = $flag; Valor = $valor
                    Dice = $(if ($afirmaOff) { 'OFF' } else { 'ON' })
                    Fichero = "documentacion\$($d.Name)"; Linea = $i + 1
                }
            }
        }
    }
}

# =============================================================================
#  TERCERA PASADA (97a, P5) - LOS KNOBS NUMERICOS DE LOS .md CONTRA EL CODIGO
#
#  Por que existe: las dos pasadas anteriores solo miran `bool`. Los knobs
#  numericos no los vigilaba nadie, y se cazo a mano en la 96a que CONTEXTO (x2),
#  PENDIENTES y AUDIT_08 afirmaban `MaxScaleReductionRungs = 0` ("apagado con
#  medida: net-negativo") cuando el codigo lleva **1** desde la 54a - y los cinco
#  perfiles de `calibracion-perfiles.csv` tambien. Es el MISMO fallo que este
#  detector cierra para los bool, en el tipo que se le escapaba, y afecta a
#  decisiones: B3/B4 se razonaban sobre el valor del knob.
#
#  DISCIPLINA (identica a la pasada de bool, para no fabricar hallazgos):
#   - Solo se mira la forma EXPLICITA `Knob = N` (con o sin comillas/negrita). Un
#     numero suelto cerca del nombre NO es una afirmacion: la tabla de knobs de
#     ARQUITECTURA escribe "| 1 / 0 |" en una columna vigente/default y eso no
#     contradice nada.
#   - Si la linea escribe el valor REAL en alguna de sus afirmaciones, es relato
#     legitimo y no se marca ("el codigo lleva `Knob = 1`; CONTEXTO afirma `= 0`").
#   - El HISTORIAL queda fuera, por lo mismo que en la pasada de bool.
#   - Numeros a la espanola: `0,5` vale por `0.5` y `1.500` por 1500 (separador de
#     millares). Sin esto el detector marcaria por ORTOGRAFIA, no por contenido.
#   - Una TRANSICION o un PROTOCOLO no son una afirmacion del valor vigente:
#     "`LocalPressureCost` = 0->60", "REVERT: 0", "pasa a VIGENTE (antes 0)". Esos
#     giros se declaran abajo en $narrativa. De los 11 avisos del estreno, 6 eran de
#     este genero (todos del mismo knob, en la nota fechada de la 66a) y 5 eran
#     afirmaciones vivas y FALSAS - las 5 corregidas en la 97a.
#     OJO: esto NO es debilitar el detector - lo que se salta se IMPRIME con
#     -Detalle, porque una exclusion silenciosa se lee como "aqui no habia nada".
# =============================================================================
# Giros que convierten un numero en RELATO (transicion, protocolo de revert, nota
# fechada). Se buscan en la linea entera, no en la afirmacion.
# La flecha va por CODIGO DE CARACTER a proposito: este .ps1 se guarda en ASCII
# porque PS 5.1 lo lee como ANSI, y un caracter UTF-8 dentro de una CADENA rompe el
# parser (el 3er byte de la flecha es la comilla simple derecha en CP1252).
$narrativa = @([string][char]0x2192, '->', 'REVERT', 'antes ', 'pasa a ', 'pasaba ',
               'corrida de confirmaci', 'registro hist')
function ConvertTo-Numero([string]$t) {
    $t = $t.Trim().TrimEnd('.', ',')
    if ($t -match '^-?\d{1,3}(\.\d{3})+$')     { $t = $t -replace '\.', '' }
    elseif ($t -match '^-?\d{1,3}(,\d{3})+$')  { $t = $t -replace ',', '' }
    else                                       { $t = $t -replace ',', '.' }
    $n = 0.0
    if ([double]::TryParse($t, [Globalization.NumberStyles]::Float,
            [Globalization.CultureInfo]::InvariantCulture, [ref]$n)) { return $n }
    return $null
}

$valorNumDe = @{}
foreach ($f in $ficheros) {
    foreach ($linea in (Get-Content $f.FullName)) {
        $m = [regex]::Match($linea,
            '^\s*(?:public|internal)\s+static\s+(?:readonly\s+)?(?:int|double)\s+(\w+)\s*=\s*(-?[\d_]+(?:\.\d+)?)\s*;')
        if ($m.Success) {
            $v = ConvertTo-Numero ($m.Groups[2].Value -replace '_', '')
            if ($null -ne $v) { $valorNumDe[$m.Groups[1].Value] = $v }
        }
    }
}

$contraKnobs = @()
$narrados = @()
foreach ($d in $docs) {
    $lineas = Get-Content $d.FullName
    for ($i = 0; $i -lt $lineas.Count; $i++) {
        $linea = $lineas[$i]
        foreach ($knob in $valorNumDe.Keys) {
            if ($linea -notmatch "\b$knob\b") { continue }
            $real = $valorNumDe[$knob]
            $pat = '`?\b' + [regex]::Escape($knob) + '\b`?\s*=\s*\*{0,2}`?\s*(-?[\d]+(?:[.,]\d+)*)'
            $afirmados = @()
            foreach ($m in [regex]::Matches($linea, $pat)) {
                $v = ConvertTo-Numero $m.Groups[1].Value
                if ($null -ne $v) { $afirmados += $v }
            }

            # -- FILA DE TABLA `| `Knob` | VALOR | ...` (28a, 2026-08-05) ---------------------
            #  Por que se anade: la exclusion original ("un numero suelto cerca del nombre NO es
            #  una afirmacion") dejaba fuera la tabla §7.2 de ARQUITECTURA... y ahi vivian DOS
            #  afirmaciones vivas y FALSAS, cazadas a mano en la auditoria de la 27a:
            #  `LocalPressureCost` decia 0 con 60 real y `ComfortDepthCostPerCm` 0 con 12. Una
            #  celda de tabla SI es una afirmacion del valor vigente.
            #  DISCIPLINA (para no fabricar el falso positivo que motivo la exclusion):
            #   - Solo cuenta si la celda de valor es UN SOLO numero (con su parentesis/nota
            #     detras). Una celda "1 / 0" o "0 o 1" es la columna vigente/default de la tabla
            #     de knobs: NO se toca, sigue excluida.
            #   - El resto del filtrado (valor real presente en la linea, narrativa) se aplica
            #     igual: este bloque solo APORTA candidatos, no se salta ninguna guardia.
            if ($afirmados.Count -eq 0) {
                $patNombre = '^\s*\|\s*\*{0,2}`?' + [regex]::Escape($knob) + '`?\*{0,2}\s*\|'
                if ($linea -match $patNombre) {
                    # La CELDA de valor = lo que va entre el 2o y el 3er '|' de la fila.
                    $celda = ($linea -replace $patNombre, '')
                    $celda = ($celda -split '\|')[0]
                    # Solo si la celda EMPIEZA por un numero (lo demas de la celda es la nota).
                    $mc = [regex]::Match($celda, '^\s*\*{0,2}`?\s*(-?[\d]+(?:[.,]\d+)*)')
                    # Celda con DOS valores ("0 / 60", "1 o 0") = columna vigente/default: se excluye.
                    if ($mc.Success -and $celda -notmatch '\d\s*(/|\bo\b)\s*\d') {
                        $v = ConvertTo-Numero $mc.Groups[1].Value
                        if ($null -ne $v) { $afirmados += $v }
                    }
                }
            }
            if ($afirmados.Count -eq 0) { continue }
            if ($afirmados | Where-Object { [math]::Abs($_ - $real) -lt 1e-9 }) { continue }  # escribe el valor real

            # Misma regla que la pasada de bool, en version numerica: una linea que ADEMAS escribe
            # el valor real en forma explicita ("lleva **1**", "hoy `440`", "= 1") esta DESCRIBIENDO
            # la discrepancia, no afirmando el valor viejo. Sin esto, la propia tabla de conocimiento
            # DESCARTADO de CONTEXTO -que cita el valor falso a proposito- se marca a si misma
            # (3er falso positivo del estreno de la pasada bool, repetido aqui tal cual).
            $realTxt = $real.ToString([Globalization.CultureInfo]::InvariantCulture)
            $pReal = '(=\s*|\*\*|``|lleva\s+|hoy\s+)\**`?' + [regex]::Escape($realTxt) + '(?![\d,.])'
            if ($linea -match $pReal) { continue }

            $esNarrativa = $false
            foreach ($g in $narrativa) { if ($linea -match [regex]::Escape($g)) { $esNarrativa = $true } }
            if ($esNarrativa) {
                $narrados += [pscustomobject]@{
                    Knob = $knob; Valor = $real; Dice = ($afirmados -join ' / ')
                    Fichero = "documentacion\$($d.Name)"; Linea = $i + 1
                }
                continue
            }

            $contraKnobs += [pscustomobject]@{
                Knob = $knob; Valor = $real; Dice = ($afirmados -join ' / ')
                Fichero = "documentacion\$($d.Name)"; Linea = $i + 1
            }
        }
    }
}

Write-Host ""
Write-Host "=== Flags revisados: $revisados ===" -ForegroundColor Cyan
if (-not $SoloCodigo) {
    Write-Host "=== Knobs numericos revisados: $($valorNumDe.Count) ===" -ForegroundColor Cyan
    Write-Host "=== Documentos cotejados: $docsRevisados (HISTORIAL y CONTEXTO_HISTORICO fuera: son bitacora) ===" -ForegroundColor Cyan
    if ($narrados.Count -gt 0) {
        Write-Host ("=== {0} linea(s) con un knob en RELATO (transicion/protocolo): no se marcan{1} ===" -f `
            $narrados.Count, $(if ($Detalle) { '' } else { ' - verlas con -Detalle' })) -ForegroundColor DarkGray
        if ($Detalle) {
            foreach ($n in $narrados) {
                Write-Host ("  ~ {0} = {1}, la linea escribe = {2}  ({3}:{4})" -f `
                    $n.Knob, $n.Valor, $n.Dice, $n.Fichero, $n.Linea) -ForegroundColor DarkGray
            }
        }
    }
}

if ($contradicciones.Count -eq 0 -and $contraDocs.Count -eq 0 -and $contraKnobs.Count -eq 0) {
    Write-Host "OK - ningun flag ni knob contradice su propia documentacion (ni en codigo ni en los .md)." -ForegroundColor Green
    exit 0
}

if ($contradicciones.Count -gt 0) {
    Write-Host "$($contradicciones.Count) FLAG(S) cuyo comentario contradice su valor:" -ForegroundColor Red
    foreach ($c in $contradicciones) {
        Write-Host ("  {0} = {1} pero su comentario dice {2}  ({3}:{4})" -f `
            $c.Flag, $c.Valor, $c.Dice, $c.Fichero, $c.Linea) -ForegroundColor Yellow
    }
}

if ($contraDocs.Count -gt 0) {
    Write-Host "$($contraDocs.Count) linea(s) de DOCUMENTACION que contradicen el codigo:" -ForegroundColor Red
    foreach ($c in $contraDocs) {
        Write-Host ("  {0} = {1} pero el .md dice {2}  ({3}:{4})" -f `
            $c.Flag, $c.Valor, $c.Dice, $c.Fichero, $c.Linea) -ForegroundColor Yellow
    }
}

if ($contraKnobs.Count -gt 0) {
    Write-Host "$($contraKnobs.Count) linea(s) de DOCUMENTACION con un KNOB NUMERICO equivocado:" -ForegroundColor Red
    foreach ($c in $contraKnobs) {
        Write-Host ("  {0} = {1} pero el .md escribe = {2}  ({3}:{4})" -f `
            $c.Knob, $c.Valor, $c.Dice, $c.Fichero, $c.Linea) -ForegroundColor Yellow
    }
}

Write-Host ""
Write-Host "La documentacion obsoleta no deja un hueco: DIRIGE MAL el trabajo." -ForegroundColor Red
exit 1
