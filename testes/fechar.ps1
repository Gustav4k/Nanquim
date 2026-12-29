# Fecha, minimiza e restaura com o mouse, pela barra do Nanquim aberto, dois programas abertos aqui. Espera ate 45 s o PC ficar parado.
param([int]$Parado = 20, [int]$Espera = 45)
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class M {
  public struct L { public uint S, T; } public struct P { public int X, Y; } public struct R { public int L, T, Ri, B; } delegate bool E(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref L l); [DllImport("user32.dll")] static extern bool EnumWindows(E e, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); [DllImport("user32.dll")] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32.dll")] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] public static extern bool GetCursorPos(out P p);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e); [DllImport("user32.dll")] public static extern void keybd_event(byte v, byte s, uint f, IntPtr e);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l); [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h); [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  public static uint Parado() { var l = new L { S = 8 }; GetLastInputInfo(ref l); return (uint)Environment.TickCount - l.T; }
  public static Dictionary<long, string> Vistas() { var d = new Dictionary<long, string>(); EnumWindows((h, _) => { R r; if (IsWindowVisible(h) && GetWindowRect(h, out r) && r.Ri - r.L > 40 && r.B - r.T > 30) { var s = new StringBuilder(90); GetClassName(h, s, 90); d[(long)h] = s + " " + r.L + "," + r.T + "," + r.Ri + "," + r.B; } return true; }, IntPtr.Zero); return d; }
}
'@
[M]::SetProcessDPIAware() | Out-Null
$t = [Diagnostics.Stopwatch]::StartNew(); while ([M]::Parado() -lt $Parado * 1000) { if ($t.Elapsed.TotalSeconds -gt $Espera) { 'alguem esta usando o PC: nao mexi'; exit 2 }; Start-Sleep 1 }
$A = [Windows.Automation.AutomationElement]; $P = [Windows.Automation.PropertyCondition]
$g = $A::FromHandle([M]::FindWindow([NullString]::Value, 'Nanquim')); $botao = New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
$ini = New-Object M+P; [M]::GetCursorPos([ref]$ini) | Out-Null; $script:foi = $null
function Apps { $b = @($g.FindAll('Descendants', $botao) | Where-Object { $_.Current.BoundingRectangle.Width -gt 0 } | Sort-Object { $_.Current.BoundingRectangle.X }); $n = @($b | ForEach-Object { $_.Current.Name }); $i = [Array]::IndexOf($n, 'Abrir apps'); $f = [Array]::IndexOf($n, 'Agora'); @($b[($i + 1)..($f - 1)]) }
function Ir($x, $y) { $c = New-Object M+P; [M]::GetCursorPos([ref]$c) | Out-Null; if ($script:foi -and ([Math]::Abs($c.X - $script:foi[0]) + [Math]::Abs($c.Y - $script:foi[1])) -gt 3) { [M]::mouse_event(4, 0, 0, 0, 0); "alguem mexeu no mouse, parei (deixei em $($script:foi -join ','), estava em $($c.X),$($c.Y); ultimo toque ha $([M]::Parado()) ms)"; exit 3 }; if (-not [M]::SetCursorPos([int]$x, [int]$y)) { 'FALHOU o Windows recusou mover o cursor'; exit 1 }; $script:foi = [int]$x, [int]$y; Start-Sleep -Milliseconds 18 }
function Diz($q, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
function Clica { [M]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 60; [M]::mouse_event(4, 0, 0, 0, 0) }
function Meio($e) { $r = $e.Current.BoundingRectangle; ($r.X + $r.Width / 2), ($r.Y + $r.Height / 2) }
function Fora { Ir ($tela.Width / 2) ($tela.Height / 2); Start-Sleep -Milliseconds 1100 }
function Icone($nome) { Ir ($tela.Width / 2) ($tela.Height - 4); Start-Sleep -Milliseconds 1200; $i = @(Apps | Where-Object { $_.Current.Name -like "$nome*, 1 janela*" })[0]; if (-not $i) { "FALHOU nao achei o icone de $nome"; exit 1 }; $i }
# Do icone ao X passando de proposito por cima do vizinho.
function FecharNoX($nome) {
  $i = Icone $nome; $x, $y = Meio $i; Ir $x $y; Start-Sleep -Milliseconds 1100
  $c = New-Object Windows.Automation.AndCondition((New-Object $P($A::ProcessIdProperty, $g.Current.ProcessId)), (New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::Window)))
  $b = @($A::RootElement.FindAll('Children', $c) | ForEach-Object { $_.FindAll('Descendants', $botao) } | Where-Object { $_.Current.Name -like 'Fechar *' })[0]
  if (-not $b) { 'FALHOU a miniatura nao abriu'; exit 1 }
  $bx, $by = Meio $b; for ($k = 1; $k -le 6; $k++) { Ir ($x + 46 * $k / 6) $y }; for ($k = 1; $k -le 10; $k++) { Ir ($x + 46 + ($bx - $x - 46) * $k / 10) ($y + ($by - $y) * $k / 10) }
  Start-Sleep -Milliseconds 150; Clica
}
$tela = [Windows.Forms.Screen]::PrimaryScreen.Bounds
if ([M]::FindWindow('TaskManagerWindow', [NullString]::Value) -ne [IntPtr]::Zero) { 'o Gerenciador de Tarefas ja estava aberto: nao mexi'; exit 2 }
$d = Join-Path (Split-Path $PSScriptRoot) 'dados-teste'; $exe = "$d\Pergunta.exe"
if (-not (Test-Path $exe)) { Add-Type -OutputType WindowsApplication -OutputAssembly $exe -ReferencedAssemblies System.Windows.Forms, System.Drawing 'using System.Windows.Forms; static class G { [System.STAThread] static void Main() { var f = new Form { Text = "Pergunta do teste", Width = 500, Height = 320 }; f.FormClosing += (s, e) => e.Cancel = MessageBox.Show(f, "Salvar?", "Salvar do teste", MessageBoxButtons.YesNo) == DialogResult.No; Application.Run(f); } }' }
Start-Process taskmgr
for ($i = 0; $i -lt 30; $i++) { Start-Sleep -Milliseconds 300; $h = [M]::FindWindow('TaskManagerWindow', [NullString]::Value); if ($h -ne [IntPtr]::Zero) { break } }; Start-Sleep 1
try {
  $n = 'Gerenciador de Tarefas'
  # O Windows recusa mouse simulado enquanto um programa de administrador esta na frente: aqui os cliques vao pela acessibilidade, e a janela comum volta para a frente antes do X.
  function Aciona($nome) { $i = @(Apps | Where-Object { $_.Current.Name -like "$nome*, 1 janela*" })[0]; if (-not $i) { "FALHOU nao achei o icone de $nome"; exit 1 }; $i.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 2 }
  if ([M]::GetForegroundWindow() -ne $h) { 'o Gerenciador nao abriu na frente: rode de novo'; exit 2 }
  Aciona $n; Diz 'administrador: minimizou' ([M]::IsIconic($h))
  Aciona $n; Diz 'administrador: restaurou' (-not [M]::IsIconic($h))
  $perg = Start-Process $exe -PassThru; Start-Sleep 2; if ([M]::GetForegroundWindow() -eq $h) { Aciona $n }
  FecharNoX $n; Start-Sleep 3; Diz 'administrador: fechou no X' (-not [M]::IsWindow($h)); Fora
  $j = [M]::FindWindow([NullString]::Value, 'Pergunta do teste')
  $x, $y = Meio (Icone 'Pergunta'); Ir $x $y; if ([M]::GetForegroundWindow() -ne $j) { Clica; Start-Sleep 1 }; Clica; Start-Sleep 2; Diz 'pergunta: minimizou' ([M]::IsIconic($j)); Fora
  FecharNoX 'Pergunta'; Start-Sleep 3
  $s = [M]::FindWindow([NullString]::Value, 'Salvar do teste'); Diz 'pergunta: apareceu' ($s -ne [IntPtr]::Zero); Diz 'pergunta: janela restaurada' (-not [M]::IsIconic($j)); $q = [M]::GetForegroundWindow(); Diz "pergunta: na frente (janela $j, pergunta $s, frente $q)" ($q -eq $s)
  $perg.Kill(); Fora
  # Botao direito num app da lista: as opcoes do Windows.
  $c = New-Object Windows.Automation.AndCondition((New-Object $P($A::ProcessIdProperty, $g.Current.ProcessId)), (New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::Window)))
  Ir ($tela.Width / 2) ($tela.Height - 4); Start-Sleep -Milliseconds 1200; $x, $y = Meio @($g.FindAll('Descendants', $botao) | Where-Object { $_.Current.Name -eq 'Abrir apps' })[0]; Ir $x $y; Clica; Start-Sleep 2
  $cel = @($g.FindAll('Descendants', $botao) | Where-Object { $_.Current.BoundingRectangle.Width -gt 80 -and $_.Current.BoundingRectangle.Height -gt 80 })[2]; $x, $y = Meio $cel
  Ir $x $y; [M]::mouse_event(8, 0, 0, 0, 0); Start-Sleep -Milliseconds 60; [M]::mouse_event(16, 0, 0, 0, 0); Start-Sleep -Milliseconds 1800
  $itens = @($A::RootElement.FindAll('Descendants', (New-Object Windows.Automation.AndCondition((New-Object $P($A::ProcessIdProperty, $g.Current.ProcessId)), (New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::MenuItem))))) | ForEach-Object { $_.Current.Name })
  $b = New-Object Drawing.Bitmap 1000, 700; $d2 = [Drawing.Graphics]::FromImage($b); $d2.CopyFromScreen([int]($tela.Width / 2 - 500), [int]($tela.Height - 700), 0, 0, $b.Size); $b.Save("$d\menu.png"); $d2.Dispose()
  "       $($cel.Current.Name): $($itens -join ' | ')"; Diz 'botao direito mostra as opcoes do Windows' ($itens -contains 'Abrir' -and $itens.Count -ge 4)
  [M]::keybd_event(0x1B, 0, 0, [IntPtr]::Zero); [M]::keybd_event(0x1B, 0, 2, [IntPtr]::Zero); Start-Sleep -Milliseconds 400; [M]::keybd_event(0x1B, 0, 0, [IntPtr]::Zero); [M]::keybd_event(0x1B, 0, 2, [IntPtr]::Zero)
} finally { if ([M]::IsWindow($h)) { [M]::PostMessage($h, 0x112, [IntPtr]0xF060, [IntPtr]::Zero) | Out-Null }; if ($perg -and -not $perg.HasExited) { $perg.Kill() }; [M]::SetCursorPos($ini.X, $ini.Y) | Out-Null }
