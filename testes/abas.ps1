param([int]$Espera = 0) # segundos esperando a tela cheia acabar
# Abre a lista de apps e os ajustes no app instalado, sem mouse: confere as abas, troca forma, temperamento e desenho, e devolve tudo.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes; [Console]::OutputEncoding = [Text.Encoding]::UTF8
$exe = "$env:LOCALAPPDATA\Programs\Nanquim\Nanquim.exe"; $cfg = "$env:LOCALAPPDATA\NanquimDados\config.json"; $script:ruim = 0
$A = [Windows.Automation.AutomationElement]; $C = [Windows.Automation.PropertyCondition]; $inv = [Windows.Automation.InvokePattern]::Pattern
$bt = New-Object $C($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button); $ids = @(Get-Process Nanquim | Where-Object Path -eq $exe | ForEach-Object Id)
Add-Type 'using System; using System.Runtime.InteropServices; public static class J { [DllImport("user32.dll")] public static extern IntPtr FindWindow(string c, string t); [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h); }'
$h = [J]::FindWindow([NullString]::Value, 'Nanquim'); $g = $(if ($h -ne [IntPtr]::Zero) { $A::FromHandle($h) })
if (-not $g) { 'FALHOU nao achei a barra'; exit 1 }
$t = [Diagnostics.Stopwatch]::StartNew(); while (-not [J]::IsWindowVisible($h)) { if ($t.Elapsed.TotalSeconds -ge $Espera) { 'ha um programa em tela cheia: nao testei'; exit 2 }; Start-Sleep 2 }; Start-Sleep 2
function Diz($q, $ok) { if (-not $ok) { $script:ruim++ }; "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
function Bts($n) { @($g.FindAll('Descendants', $bt) | Where-Object { $_.Current.Name -like $n }) }
function Toca($n) { $b = @(Bts $n)[0]; if (-not $b) { Diz "nao achei $n" $false; return }; $b.GetCurrentPattern($inv).Invoke(); Start-Sleep -Milliseconds 900 }
# A pagina fecha se a pessoa clicar em outra janela: abre de novo ate achar o que se quer.
function Pagina($botao, $dentro) { for ($k = 0; $k -lt 5 -and -not @(Bts $dentro).Count; $k++) { Toca $botao } }
function Ajuste($c) { (Get-Content $cfg -Raw -Encoding UTF8 | ConvertFrom-Json).$c }
for ($k = 0; $k -lt 6; $k++) {
  Pagina 'Abrir apps' 'Jogos,*'; Toca 'Todos,*'; $todos = @(Bts '*').Count; Toca 'Jogos,*'; $n = @(Bts '*' | ForEach-Object { $_.Current.Name })
  if ($n -like 'Jogos,*em uso' -and $n -contains 'Adicionar jogo') { break }
}
Diz "aba Jogos filtra ($todos botoes viram $($n.Count))" ($n -like 'Jogos,*em uso' -and $n.Count -lt $todos)
Diz "Zeldas: $(@($n -like '*Zelda*') -join ' e ')" (@($n -like '*Zelda*').Count -eq 2); Diz 'Adicionar jogo na aba' ($n -contains 'Adicionar jogo')
Pagina 'Abrir apps' 'Utilidades,*'; Toca 'Utilidades,*'; Diz 'Zelda fora de Utilidades' (@(Bts '*Zelda*').Count -eq 0)
foreach ($x in @('Forma', 'Pedra', 'pedra', 'Gota', 'gota'), @('Genio', 'Tempestade', 'tempestade', 'Viva', 'viva'), @('Traco', 'Redemoinho', 'redemoinho', 'Correnteza', 'correnteza')) {
  $antes = Ajuste $x[0]; if ($antes -and $antes -ne $x[4]) { "pulei $($x[0]): a pessoa ja escolheu $antes"; continue }
  Pagina 'Ajustes' "*$($x[1])*"; Toca "*$($x[1])*"; Start-Sleep 1; $v = Ajuste $x[0]; Pagina 'Ajustes' "*$($x[3])*"; Toca "*$($x[3])*"; Start-Sleep 1; Diz "$($x[0]) vira $v e volta a $(Ajuste $x[0])" ($v -eq $x[2] -and (Ajuste $x[0]) -eq $x[4])
}
if (@(Bts '*Tempestade*').Count) { Toca 'Ajustes' }; Diz "$($ids.Count) processos vivos" (@(Get-Process Nanquim | Where-Object Path -eq $exe).Count -eq 2)
"falhas: $script:ruim"
