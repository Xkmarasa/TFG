# Instala los hooks versionados del repo (69a tanda): apunta git a tools/hooks.
# El pre-commit corre build de dominio + suite antes de cada commit (ver su cabecera).
# REVERT: git config --unset core.hooksPath
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo
git config core.hooksPath tools/hooks
Write-Host "[Hooks] core.hooksPath -> tools/hooks (pre-commit activo)."
Write-Host "[Hooks] Saltar una vez: SKIP_CI=1 git commit ...  |  Desinstalar: git config --unset core.hooksPath"
