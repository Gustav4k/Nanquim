# Confere a atualizacao de ponta a ponta, sem mouse nem teclado. -Instalador: instala e espera reabrir. -Botao: espera o aviso, le e aciona o botao.
param([string]$Instalador, [string]$Botao, [string]$Espera, [string]$Foto, [switch]$Reabrir, [switch]$PelosAjustes)
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
$exe = "$env:LOCALAPPDATA\Programs\Nanquim\Nanquim.exe"
function Diz($q, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
function Abertos { @(Get-Process Nanquim -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) }
function Reabriu($antes, $versao) {
  $t = [Diagnostics.Stopwatch]::StartNew()
  while ($t.Elapsed.TotalSeconds -lt 90) { Start-Sleep -Milliseconds 500; $a = Abertos; if ($a.Count -ge 2 -and -not ($a | Where-Object { $antes -contains $_.Id })) { break } }
  $v = (Get-Item $exe).VersionInfo.FileVersion; Diz "instalado $v, reaberto em $([int]$t.Elapsed.TotalSeconds) s, processos $((Abertos).Count)" ((Abertos).Count -ge 2 -and $v -like "$versao*")
  # Troca pela metade ja aconteceu: confere arquivo por arquivo contra o que foi publicado.
  $p = Join-Path (Split-Path $PSScriptRoot) 'publicado'; $d = Split-Path $exe
  $dif = @(Get-ChildItem $p -Recurse -File | Where-Object { $i = Get-Item (Join-Path $d $_.FullName.Substring($p.Length + 1)) -ErrorAction SilentlyContinue; -not $i -or $i.Length -ne $_.Length -or [Math]::Abs(($i.LastWriteTime - $_.LastWriteTime).TotalSeconds) -gt 3 })
  Diz "todos os arquivos trocados ($($dif.Count) diferentes) $(@($dif | Select-Object -First 4 | ForEach-Object Name) -join ', ')" ($dif.Count -eq 0)
}
if ($Instalador) { $antes = @(Abertos | ForEach-Object Id); Start-Process $Instalador '/S /ABRIR'; Reabriu $antes $Espera; exit }
if ($Reabrir) { Start-Process $exe '--sair' -Wait; while ((Abertos).Count) { Start-Sleep -Milliseconds 300 }; Start-Process $exe } # reabrir antes de tudo sair nao abre nada
$A = [Windows.Automation.AutomationElement]; $C = [Windows.Automation.PropertyCondition]; $j = $null; $t = [Diagnostics.Stopwatch]::StartNew()
# A que foi deixada para depois tem de estar no topo dos Ajustes, e dali o aviso volta.
if ($PelosAjustes) {
  Start-Sleep 12; $bt = New-Object $C($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
  function Bt($n) { foreach ($p in Abertos) { foreach ($w in $A::RootElement.FindAll('Children', (New-Object $C($A::ProcessIdProperty, $p.Id)))) { if ($w.Current.Name -eq 'Nanquim') { $w.FindAll('Descendants', $bt) | Where-Object { $_.Current.Name -like $n } | Select-Object -First 1 } } } }
  $inv = [Windows.Automation.InvokePattern]::Pattern; $b = $null; for ($k = 0; $k -lt 4 -and -not $b; $k++) { (Bt 'Ajustes').GetCurrentPattern($inv).Invoke(); Start-Sleep 2; $b = Bt 'Instalar o Nanquim*' } # a pagina fecha se alguem clicar em outra janela
   Diz "nos Ajustes: $($b.Current.Name)" ([bool]$b); if (-not $b) { "       botoes a vista: $(@(Bt '*' | ForEach-Object { $_.Current.Name } | Where-Object { $_ -match 'Tema|Procurar atual|Ajustes' }) -join ' | ')"; exit 1 }; $b.GetCurrentPattern($inv).Invoke()
}
while (-not $j -and $t.Elapsed.TotalSeconds -lt 60) { Start-Sleep -Milliseconds 500; foreach ($p in Abertos) { foreach ($w in $A::RootElement.FindAll('Children', (New-Object $C($A::ProcessIdProperty, $p.Id)))) { if ($w.Current.Name -like 'Saiu o Nanquim*') { $j = $w } } } }
Diz "aviso apareceu em $([int]$t.Elapsed.TotalSeconds) s" ([bool]$j); if (-not $j) { exit 1 }
Start-Sleep 2; $j.FindAll('Descendants', (New-Object $C($A::ControlTypeProperty, [Windows.Automation.ControlType]::Text))) | ForEach-Object { '       ' + $_.Current.Name }
if ($Foto) { $r = $j.Current.BoundingRectangle; $b = New-Object Drawing.Bitmap ([int]$r.Width), ([int]$r.Height); $z = [Drawing.Graphics]::FromImage($b); $z.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $b.Size); $b.Save($Foto); $z.Dispose(); $b.Dispose() }
if (-not $Botao) { exit }
$antes = @(Abertos | ForEach-Object Id)
$j.FindFirst('Descendants', (New-Object $C($A::NameProperty, $Botao))).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
if ($Botao -like 'Instalar*') { Reabriu $antes $Espera }
else { Start-Sleep 20; $ainda = $false; foreach ($p in Abertos) { foreach ($w in $A::RootElement.FindAll('Children', (New-Object $C($A::ProcessIdProperty, $p.Id)))) { if ($w.Current.Name -like 'Saiu o Nanquim*') { $ainda = $true } } }; Diz 'deixado para depois: sumiu e nao voltou em 20 s' (-not $ainda) }
