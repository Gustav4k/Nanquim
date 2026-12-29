# Abre cada menu, lista e pagina da barra com o mouse e confere que fecha: clicando fora, no proprio botao e com Esc. Espera o PC ficar parado.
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
$A = [Windows.Automation.AutomationElement]; $P = [Windows.Automation.PropertyCondition]; $tipoB = New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
$g = $A::FromHandle([M]::FindWindow([NullString]::Value, 'Nanquim')); $eu = New-Object $P($A::ProcessIdProperty, $g.Current.ProcessId); $tipoM = New-Object $P($A::ControlTypeProperty, [Windows.Automation.ControlType]::MenuItem)
$ini = New-Object M+P; [M]::GetCursorPos([ref]$ini) | Out-Null; $script:foi = $null; $tela = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $script:ruim = 0
function Diz($q, $ok) { if (-not $ok) { $script:ruim++ }; "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
function Ir($x, $y) { $c = New-Object M+P; [M]::GetCursorPos([ref]$c) | Out-Null; if ($script:foi -and ([Math]::Abs($c.X - $script:foi[0]) + [Math]::Abs($c.Y - $script:foi[1])) -gt 3) { "alguem mexeu no mouse, parei (ultimo toque ha $([M]::Parado()) ms)"; exit 3 }; if (-not [M]::SetCursorPos([int]$x, [int]$y)) { 'FALHOU o Windows recusou mover o cursor'; exit 1 }; $script:foi = [int]$x, [int]$y; Start-Sleep -Milliseconds 150 }
function Clica($dir) { $a1, $a2 = $(if ($dir) { 8, 16 } else { 2, 4 }); [M]::mouse_event($a1, 0, 0, 0, 0); Start-Sleep -Milliseconds 60; [M]::mouse_event($a2, 0, 0, 0, 0); Start-Sleep -Milliseconds 700 }
function Esc { [M]::keybd_event(0x1B, 0, 0, [IntPtr]::Zero); [M]::keybd_event(0x1B, 0, 2, [IntPtr]::Zero); Start-Sleep -Milliseconds 700 }
function Botoes { @($g.FindAll('Descendants', $tipoB) | Where-Object { -not $_.Current.IsOffscreen -and $_.Current.BoundingRectangle.Width -gt 0 }) }
function Botao($nome) { Ir ($tela.Width / 2) ($tela.Height - 4); Start-Sleep -Milliseconds 600; $b = @(Botoes | Where-Object { $_.Current.Name -like $nome })[0]; if (-not $b) { "FALHOU nao achei $nome"; exit 1 }; $r = $b.Current.BoundingRectangle; Ir ($r.X + $r.Width / 2) ($r.Y + $r.Height / 2); Start-Sleep -Milliseconds 300 }
function Menus { $n = 0; foreach ($w in $A::RootElement.FindAll('Children', $eu)) { $n += $w.FindAll('Descendants', $tipoM).Count }; $n }
function Lista { @([M]::Vistas().GetEnumerator() | Where-Object { $_.Value -like 'HwndWrapper`[Nanquim*' }).Count }
function Paginas { @(Botoes | Where-Object { $_.Current.BoundingRectangle.Y -lt $tela.Height - 70 }).Count }
# Uma janela daqui recebe os cliques "fora".
$exe = Join-Path (Split-Path $PSScriptRoot) 'dados-teste\Alvo.exe'
if (-not (Test-Path $exe)) { Add-Type -OutputType WindowsApplication -OutputAssembly $exe -ReferencedAssemblies System.Windows.Forms, System.Drawing 'using System.Windows.Forms; static class G { [System.STAThread] static void Main() { Application.Run(new Form { Text = "Alvo do teste", StartPosition = FormStartPosition.Manual, Left = 60, Top = 60, Width = 420, Height = 320, TopMost = true }); } }' }
$f = Start-Process $exe -PassThru; $alvo = [IntPtr]::Zero
for ($i = 0; $i -lt 40 -and $alvo -eq [IntPtr]::Zero; $i++) { Start-Sleep -Milliseconds 250; $alvo = [M]::FindWindow([NullString]::Value, 'Alvo do teste') }; Start-Sleep 1
if (-not [M]::Vistas().ContainsKey([long]$alvo)) { $f.Kill(); 'FALHOU a janela alvo nao apareceu: nao cliquei em nada'; exit 1 }
function Fora { Ir 270 240; Clica; if ([M]::GetForegroundWindow() -ne $alvo) { 'o clique nao caiu na janela do teste: parei'; exit 3 } }
function Prova($q, $abre, $conta) {
  Fora; $antes = & $conta; & $abre; $aberto = & $conta; if ($aberto -le $antes) { Diz "$q abriu" $false; return }
  Fora; Diz "$q fecha clicando fora" ((& $conta) -le $antes); if ((& $conta) -gt $antes) { Esc }
  & $abre; Esc; Diz "$q fecha com Esc" ((& $conta) -le $antes); if ($q -like "menu*" -and $q -ne "menu na lista de apps") { Diz "$q devolve o foco" ([M]::GetForegroundWindow() -eq $alvo) }; if ((& $conta) -gt $antes) { Fora; Esc } }
try {
  Prova 'menu do teclado' { Botao 'Teclado: *'; Clica } { Menus }
  Botao 'Teclado: *'; Clica; Clica; Diz 'menu do teclado fecha clicando nele de novo' ((Menus) -eq 0); Clica; Diz 'e abre na vez seguinte' ((Menus) -gt 0); Fora; Esc
  Prova 'menu de energia' { Botao 'Energia'; Clica } { Menus }
  Botao 'Energia'; Clica; Clica; Diz 'menu de energia fecha clicando nele de novo' ((Menus) -eq 0); Fora; Esc
  Prova 'menu de um app' { Botao 'Explorador de Arquivos*'; Clica $true } { Menus }
  Prova 'menu da barra' { Botao 'Agora'; Clica $true } { Menus }
  Prova 'apps escondidos' { Botao 'Apps escondidos'; Clica } { Lista }
  foreach ($x in 'Abrir apps', 'Agora', 'Ajustes') { $nome = $x; Prova "pagina $x" { Botao $nome; Clica } { Paginas } }
  Prova 'menu na lista de apps' { Botao 'Abrir apps'; Clica; $c = @(Botoes | Where-Object { $_.Current.BoundingRectangle.Width -gt 80 -and $_.Current.BoundingRectangle.Height -gt 80 })[2].Current.BoundingRectangle; Ir ($c.X + $c.Width / 2) ($c.Y + $c.Height / 2); Clica $true; Start-Sleep 1 } { Menus }
  Esc; Fora; "falhas: $script:ruim"
} finally { if (-not $f.HasExited) { $f.Kill() }; [M]::SetCursorPos($ini.X, $ini.Y) | Out-Null }
