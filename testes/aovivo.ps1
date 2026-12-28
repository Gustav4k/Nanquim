# Liga o app de verdade por alguns segundos, fotografa e confere se o Windows voltou como era.
# Não mexe no mouse nem no teclado: aciona os botões por acessibilidade. Desiste se houver algo em tela cheia.
param([int]$Segundos = 34, [switch]$Matar, [switch]$Tema)
$raiz = Split-Path $PSScriptRoot
$exe = "$raiz\bin\Release\net11.0-windows10.0.22621.0\win-x64\Nanquim.exe"
$env:NANQUIM_DADOS = "$raiz\dados-teste"; $env:NANQUIM_TESTE = "$Segundos"
$fotos = "$raiz\dados-teste\vivo"; New-Item -ItemType Directory -Force $fotos | Out-Null
Remove-Item "$raiz\dados-teste\nanquim.log" -ErrorAction SilentlyContinue
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public struct R { public int L, T, Ri, B; }
public static class N {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
}
'@
[N]::SetProcessDPIAware() | Out-Null
$r = New-Object R; $f = [N]::GetForegroundWindow(); [N]::GetWindowRect($f, [ref]$r) | Out-Null
if ($r.L -le 0 -and $r.T -le 0 -and $r.Ri -ge 1920 -and $r.B -ge 1080 -and $f -ne [N]::FindWindow('Progman', [NullString]::Value)) { 'TELA CHEIA EM USO, nao testei'; 'FIM'; exit }
$t0 = Get-Date
function Foto($n) { $b = New-Object Drawing.Bitmap 1920, 1080; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$fotos\$n.png"); $g.Dispose(); $b.Dispose(); "$([int]((Get-Date)-$t0).TotalMilliseconds) ms foto $n" }
function Icones {
  $p = [N]::FindWindow('Progman', [NullString]::Value); $w = [IntPtr]::Zero
  $d = [N]::FindWindowEx($p, $w, 'SHELLDLL_DefView', [NullString]::Value)
  while ($d -eq [IntPtr]::Zero) { $w = [N]::FindWindowEx([IntPtr]::Zero, $w, 'WorkerW', [NullString]::Value); if ($w -eq [IntPtr]::Zero) { return '?' }; $d = [N]::FindWindowEx($w, [IntPtr]::Zero, 'SHELLDLL_DefView', [NullString]::Value) }
  [N]::IsWindowVisible([N]::FindWindowEx($d, [IntPtr]::Zero, 'SysListView32', [NullString]::Value))
}
function Estado { [Windows.Forms.SystemInformation]::WorkingArea.ToString() + ' barra=' + [N]::IsWindowVisible([N]::FindWindow('Shell_TrayWnd', [NullString]::Value)) + ' icones=' + (Icones) + ' papel=' + (Get-ItemProperty 'HKCU:\Control Panel\Desktop').WallPaper }
function Aperta($nome, $janela = 'Nanquim') {
  $ta = Get-Date
  $c = New-Object Windows.Automation.AndCondition((New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $p.Id)), (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))
  $t1 = Get-Date; $barra = [Windows.Automation.AutomationElement]::FromHandle([N]::FindWindow([NullString]::Value, $janela))
  $t2 = Get-Date; do { $e = $barra.FindAll('Descendants', $c) | Where-Object { $_.Current.Name -like $nome } | Select-Object -First 1; if (-not $e) { Start-Sleep -Milliseconds 200 } } until ($e -or ((Get-Date) - $t2).TotalSeconds -gt 4)
  $t3 = Get-Date; if ($e) { $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() } else { "nao achei $nome" }
  "   $([int]((Get-Date)-$ta).TotalMilliseconds) ms para apertar $nome (janela $([int]($t2-$t1).TotalMilliseconds), busca $([int]($t3-$t2).TotalMilliseconds), clique $([int]((Get-Date)-$t3).TotalMilliseconds))"
}
$minhas = @(Get-Process | Where-Object { $_.MainWindowHandle -ne 0 -and -not [N]::IsIconic($_.MainWindowHandle) } | ForEach-Object MainWindowHandle)
"antes:  $(Estado)"
$cm = Start-Process charmap -PassThru; Start-Sleep -Milliseconds 700; $cm.Refresh(); $h = $cm.MainWindowHandle
$p = Start-Process $exe -PassThru
if ($Matar) {
  Start-Sleep 5; "durante: $(Estado)"; Stop-Process -Id $p.Id -Force; Start-Sleep 5; "depois de derrubar: $(Estado)"
} elseif ($Tema) {
  Start-Sleep 6; Aperta 'Ajustes'; Start-Sleep 2; Aperta 'Tema Papel*'; Start-Sleep -Milliseconds 2500; Aperta 'Tema Noite*'; Start-Sleep 2; Aperta 'Ajustes'
  $p.WaitForExit(($Segundos + 10) * 1000) | Out-Null; Start-Sleep 2; "depois: $(Estado)"
} else {
  Start-Sleep -Milliseconds 700; Foto 1-nascendo
  Start-Sleep -Milliseconds 4500; Foto 2-janelas
  [N]::ShowWindowAsync($h, 6) | Out-Null; Start-Sleep -Milliseconds 120; Foto 3-escorrendo; Start-Sleep 1; "minimizada: $([N]::IsIconic($h))"
  $s = New-Object -ComObject Shell.Application
  $s.MinimizeAll(); Start-Sleep 3; Foto 4-mesa
  Aperta 'Abrir apps'; Start-Sleep -Milliseconds 90; Foto 5a-crescendo; Start-Sleep -Milliseconds 1200; Foto 5-apps
  # Os avisos são da pessoa: a foto só fica com a lista borrada.
  Aperta 'Agora'; Start-Sleep -Milliseconds 1500; Foto a1-bruta
  python "$PSScriptRoot\borrar.py" "$fotos\a1-bruta.png" "$fotos\6-agora.png"; Remove-Item "$fotos\a1-bruta.png"
  Aperta 'Ajustes'; Start-Sleep -Milliseconds 1600; Foto 7-ajustes
  Aperta 'Tema Papel*'; Start-Sleep -Milliseconds 2600; Foto 8-papel
  Aperta 'Tema Noite*'; Start-Sleep -Milliseconds 1500; Aperta 'Ajustes'; Start-Sleep -Milliseconds 900; Foto 9-repouso
  Aperta 'Apps escondidos'; Start-Sleep -Milliseconds 900; Foto 10-bandeja; $s.UndoMinimizeALL()
  "durante: $(Estado)"
  Get-Process Nanquim | ForEach-Object { "pid $($_.Id) memoria $([int]($_.PrivateMemorySize64/1MB)) MB cpu $([math]::Round($_.CPU,1)) s" }
  $p.WaitForExit(($Segundos + 10) * 1000) | Out-Null; Start-Sleep 3
  "depois: $(Estado)"
}
$minhas | Where-Object { [N]::IsIconic($_) } | ForEach-Object { [N]::ShowWindowAsync($_, 4) | Out-Null }
Stop-Process -Id $cm.Id -ErrorAction SilentlyContinue
"sobrou processo: $(@(Get-Process Nanquim -ErrorAction SilentlyContinue).Count)"
Get-Content "$raiz\dados-teste\nanquim.log" -ErrorAction SilentlyContinue | Select-Object -Last 25
'FIM'
