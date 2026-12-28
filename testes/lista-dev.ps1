# Troca o Nanquim instalado pelo de teste, roda lista.ps1 e devolve o instalado.
$raiz = Split-Path $PSScriptRoot; $inst = "$env:LOCALAPPDATA\Programs\Nanquim\Nanquim.exe"; $env:NANQUIM_DADOS = "$raiz\dados-teste"
Add-Type 'using System; using System.Runtime.InteropServices; public static class Z { public struct L { public uint S, T; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref L l); public static uint P() { var l = new L { S = 8 }; GetLastInputInfo(ref l); return (uint)Environment.TickCount - l.T; } }'
for ($k = 0; $k -lt 40 -and [Z]::P() -lt 20000; $k++) { Start-Sleep 1 }; if ([Z]::P() -lt 20000) { "alguem esta usando o PC (parado ha $([int]([Z]::P()/1000)) s)"; exit 2 }
& $inst --sair; Start-Sleep 3; $p = Start-Process "$raiz\bin\Release\net11.0-windows10.0.22621.0\win-x64\Nanquim.exe" -PassThru
$t = Start-Process powershell -ArgumentList '-NoProfile', '-Sta', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSScriptRoot\app-bandeja.ps1`"" -WindowStyle Hidden -PassThru; Start-Sleep 7
& "$PSScriptRoot\lista.ps1" -Fotos "$raiz\dados-teste\lista" -Parado 12
if (-not $t.HasExited) { Stop-Process -Id $t.Id }
& $p.Path --sair; $p.WaitForExit(5000) | Out-Null; Remove-Item env:NANQUIM_DADOS; Start-Sleep 2; Start-Process explorer.exe "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Nanquim.lnk"
Get-Content "$raiz\dados-teste\nanquim.log" -Tail 4 -ErrorAction SilentlyContinue
