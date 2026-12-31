param([int]$Espera = 0) # segundos esperando a tela cheia acabar
# Troca o idioma no app instalado, sem mouse, confere a barra em ingles e devolve o que estava.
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
function Ajuste($c) { (Get-Content $cfg -Raw -Encoding UTF8 | ConvertFrom-Json).$c }
$antes = Ajuste 'Idioma'; if (-not $antes) { $antes = 'auto' }
# A barra e refeita a cada troca (a janela antiga morre) e a pagina fecha se a pessoa clicar em outra janela: tenta ate o ajuste mudar.
function Janela { $script:h = [J]::FindWindow([NullString]::Value, 'Nanquim'); if ($script:h -ne [IntPtr]::Zero) { $script:g = $A::FromHandle($script:h) } }
function Aperta($nomes) { foreach ($n in $nomes) { $b = @(Bts $n)[0]; if ($b) { try { $b.GetCurrentPattern($inv).Invoke() } catch { }; Start-Sleep -Milliseconds 900; return } } }
function Muda($id, $nome) { for ($k = 0; $k -lt 12 -and (Ajuste 'Idioma') -ne $id; $k++) { Janela; Aperta @("*: $nome", 'Idioma', 'Language', 'Ajustes', 'Settings') }; Start-Sleep 2; Janela }
function Tem($n) { @(Bts $n).Count -eq 1 }
if ($antes -eq 'en') { Muda 'pt' 'Portugu*' }
Muda 'en' 'English'; Diz 'em ingles: Open apps, Settings e a aba aberta' ((Ajuste 'Idioma') -eq 'en' -and (Tem 'Open apps') -and (Tem 'Settings') -and (Tem 'Language, in use'))
Muda 'pt' 'Portugu*'; Diz 'em portugues: Abrir apps, Ajustes e a aba aberta' ((Ajuste 'Idioma') -eq 'pt' -and (Tem 'Abrir apps') -and (Tem 'Ajustes') -and (Tem 'Idioma, em uso'))
Muda $antes @{ auto = 'Igual ao Windows*'; pt = 'Portugu*'; en = 'English' }[$antes]; Diz "idioma de volta a $antes" ((Ajuste 'Idioma') -eq $antes)
Aperta @('Geral', 'General'); Aperta @('Ajustes', 'Settings'); Diz '2 processos vivos' (@(Get-Process Nanquim | Where-Object Path -eq $exe).Count -eq 2)
"falhas: $script:ruim"
