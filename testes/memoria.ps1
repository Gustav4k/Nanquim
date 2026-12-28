# Compara a memoria do app de teste em varias configuracoes. Fecha o Nanquim instalado e o reabre no fim.
param([string[]]$Casos = @('normal'), [int]$Segundos = 38)
$raiz = Split-Path $PSScriptRoot; $exe = "$raiz\bin\Release\net11.0-windows10.0.22621.0\win-x64\Nanquim.exe"; $inst = "$env:LOCALAPPDATA\Programs\Nanquim\Nanquim.exe"
if (Get-Process Nanquim -ErrorAction SilentlyContinue) { & $inst --sair; Start-Sleep 3 }
$env:NANQUIM_DADOS = "$raiz\dados-teste"; $env:NANQUIM_TESTE = "$Segundos"
foreach ($c in $Casos) {
  $env:NANQUIM_MEMORIA = 'sim'; $v = @{}
  foreach ($par in ($c -split ' ' | Where-Object { $_ -match '=' })) { $k, $x = $par -split '=', 2; $v[$k] = $x; Set-Item "env:$k" $x }
  Remove-Item "$raiz\dados-teste\nanquim.log" -ErrorAction SilentlyContinue
  $p = Start-Process $exe -PassThru; if (-not $p.WaitForExit(($Segundos + 12) * 1000)) { Stop-Process -Id $p.Id }
  "== $c"; Get-Content "$raiz\dados-teste\nanquim.log" -Encoding utf8 | ForEach-Object { $_.Substring(11) }
  $v.Keys | ForEach-Object { Remove-Item "env:$_" }; Start-Sleep 2
}
Remove-Item env:NANQUIM_DADOS, env:NANQUIM_TESTE, env:NANQUIM_MEMORIA -ErrorAction SilentlyContinue
Start-Process explorer.exe "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Nanquim.lnk"
