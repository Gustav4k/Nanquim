# Instala, desinstala em silencio, confere que nada sobrou e que os ajustes ficaram, e instala de novo. Devolve o atalho de inicio e os ajustes.
param([Parameter(Mandatory)][string]$Instalador)
$d = "$env:LOCALAPPDATA\Programs\Nanquim"; $dados = "$env:LOCALAPPDATA\NanquimDados"; $ini = "$([Environment]::GetFolderPath('Startup'))\Nanquim.lnk"; $chave = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Nanquim'
function Diz($q, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
function Rodando { @(Get-Process Nanquim -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq "$d\Nanquim.exe" }).Count }
$g = Join-Path (Split-Path $PSScriptRoot) 'dados-teste\guardado'; New-Item -ItemType Directory -Force $g | Out-Null
$tinha = Test-Path $ini; if ($tinha) { Copy-Item $ini "$g\inicio.lnk" -Force }; Copy-Item "$dados\config.json" $g -Force
Start-Process $Instalador '/S' -Wait; Diz 'instalado' (Test-Path "$d\Desinstalar.exe")
$antes = (Get-FileHash "$dados\config.json").Hash
Start-Process "$d\Desinstalar.exe" '/S'
for ($i = 0; $i -lt 60 -and ((Test-Path $d) -or (Test-Path $chave)); $i++) { Start-Sleep -Milliseconds 500 }
Diz 'pasta do programa saiu' (-not (Test-Path $d)); Diz 'chave de desinstalacao saiu' (-not (Test-Path $chave))
Diz 'atalhos sairam' (-not (Test-Path $ini) -and -not (Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Nanquim.lnk")); Diz 'nenhum processo ficou' ((Rodando) -eq 0)
Diz 'ajustes ficaram' ((Get-FileHash "$dados\config.json").Hash -eq $antes); "       na pasta de ajustes: $((Get-ChildItem $dados | ForEach-Object Name) -join ', ')"
if ($tinha) { Copy-Item "$g\inicio.lnk" $ini -Force }
Start-Process $Instalador '/S /ABRIR' -Wait; for ($i = 0; $i -lt 40 -and (Rodando) -lt 2; $i++) { Start-Sleep -Milliseconds 500 }
Diz 'instalado e aberto de novo' ((Rodando) -eq 2); Diz 'inicio com o Windows como antes' ((Test-Path $ini) -eq $tinha)
