# Arrasta com o mouse de verdade um app da barra do Nanquim aberto, confere e devolve ao lugar. Espera ate 45 s o PC ficar parado.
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
function Nomes { @(Apps | ForEach-Object { $_.Current.Name -replace ', \d+ janela.*' }) }
function Ir($x, $y) { $c = New-Object M+P; [M]::GetCursorPos([ref]$c) | Out-Null; if ($script:foi -and ([Math]::Abs($c.X - $script:foi[0]) + [Math]::Abs($c.Y - $script:foi[1])) -gt 3) { [M]::mouse_event(4, 0, 0, 0, 0); 'alguem mexeu no mouse, parei'; exit 3 }; [M]::SetCursorPos([int]$x, [int]$y) | Out-Null; $script:foi = [int]$x, [int]$y; Start-Sleep -Milliseconds 18 }
function Arrasta($de, $casas) {
  $a = Apps; $r = $a[$de].Current.BoundingRectangle; $x = $r.X + $r.Width / 2; $y = $r.Y + $r.Height / 2; $passo = $a[1].Current.BoundingRectangle.X - $a[0].Current.BoundingRectangle.X
  Ir $x $y; Start-Sleep -Milliseconds 300; [M]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 80
  $n = [int]([Math]::Abs($passo * $casas) / 6); for ($k = 1; $k -le $n; $k++) { Ir ($x + $passo * $casas * $k / $n) $y }
  Start-Sleep -Milliseconds 120; [M]::mouse_event(4, 0, 0, 0, 0); Start-Sleep -Milliseconds 900
}
function Diz($q, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
$tela = [Windows.Forms.Screen]::PrimaryScreen.Bounds; Ir ($tela.Width / 2) ($tela.Height - 4); Start-Sleep -Milliseconds 1200
$antes = Nomes; $jan = [M]::Vistas().Count; "       antes:  $($antes -join ', ')"
Arrasta 0 2; $meio = Nomes; "       depois: $($meio -join ', ')"
Diz 'o primeiro app foi para a terceira posicao' ($meio[2] -eq $antes[0] -and $meio[0] -eq $antes[1] -and $meio[1] -eq $antes[2])
Diz 'soltar nao abriu nem minimizou nada' ([M]::Vistas().Count -eq $jan)
Arrasta 2 -2; Diz 'voltou ao lugar' ((Nomes) -join '|' -eq ($antes -join '|'))
[M]::SetCursorPos($ini.X, $ini.Y) | Out-Null
