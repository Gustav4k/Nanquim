# Usa o mouse de verdade na lista de apps escondidos do Nanquim aberto. So com o PC parado ha 20 s; para se alguem mexer.
param([string]$Fotos, [switch]$Todos, [int]$Parado = 20)
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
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
if ([M]::Parado() -lt $Parado * 1000) { "alguem esta usando o PC (parado ha $([int]([M]::Parado()/1000)) s): nao mexi"; exit 2 }
$A = [Windows.Automation.AutomationElement]; $P = [Windows.Automation.PropertyCondition]; $script:pos = New-Object M+P; $ini = New-Object M+P; [M]::GetCursorPos([ref]$ini) | Out-Null
$g = $A::FromHandle([M]::FindWindow([NullString]::Value, 'Nanquim')); $id = $g.Current.ProcessId
$doApp = New-Object $P($A::ProcessIdProperty, $id); $deLista = New-Object $P($A::AutomationIdProperty, 'bandeja')
function Itens { foreach ($j in $A::RootElement.FindAll('Children', $doApp)) { $j.FindAll('Descendants', $deLista) } }
function Lista { @(Itens).Count -gt 0 }
function Ir($x, $y) { $c = New-Object M+P; [M]::GetCursorPos([ref]$c) | Out-Null; if ($script:foi -and ([Math]::Abs($c.X - $script:foi[0]) + [Math]::Abs($c.Y - $script:foi[1])) -gt 3) { 'alguem mexeu no mouse, parei'; exit 3 }; [M]::SetCursorPos($x, $y) | Out-Null; $script:foi = $x, $y; Start-Sleep -Milliseconds 120 }
function Clique($x, $y, [switch]$Direito) { Ir $x $y; $b = if ($Direito) { 8, 16 } else { 2, 4 }; [M]::mouse_event($b[0], 0, 0, 0, 0); Start-Sleep -Milliseconds 50; [M]::mouse_event($b[1], 0, 0, 0, 0) }
function Esc { [M]::keybd_event(27, 0, 0, 0); Start-Sleep -Milliseconds 40; [M]::keybd_event(27, 0, 2, 0); Start-Sleep -Milliseconds 450 }
function Foto($n) { if (-not $Fotos) { return }; $b = New-Object Drawing.Bitmap 700, 700; $z = [Drawing.Graphics]::FromImage($b); $z.CopyFromScreen([int][Math]::Min(1220, [Math]::Max(0, $script:cx - 250)), 380, 0, 0, $b.Size); $b.Save("$Fotos-$n.png"); $z.Dispose(); $b.Dispose() }
function Abre { if (-not (Lista)) { $g.FindFirst('Descendants', (New-Object $P($A::NameProperty, 'Apps escondidos'))).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 900 } }
function Diz($oque, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $oque" }
# Clica com o direito num item e devolve as janelas que surgiram.
function Menu($i) { $r = $i.Current.BoundingRectangle; $script:cx = [int]$r.X; $antes = [M]::Vistas(); Clique ([int]($r.X + 90)) ([int]($r.Y + $r.Height / 2)) -Direito; Start-Sleep -Milliseconds 900; $d = [M]::Vistas(); @($d.Keys | Where-Object { -not $antes.ContainsKey($_) } | ForEach-Object { $d[$_] } | Where-Object { $_ -notmatch 'SysShadow' }) }
Abre; Diz "lista abriu: $(@(Itens | ForEach-Object { $_.Current.Name }) -join ', ')" (Lista)
if ($Todos) {
  foreach ($n in @(Itens | ForEach-Object { $_.Current.Name })) { Abre; $i = @(Itens | Where-Object { $_.Current.Name -eq $n })[0]; if (-not $i) { continue }; $m = Menu $i; Diz "$n`: menu=$($m.Count) lista continua=$(Lista)" ($m.Count -gt 0 -and (Lista)); Foto ($n -replace '\W', ''); Esc; if (@([M]::Vistas().Values | Where-Object { $m -contains $_ }).Count) { "       o menu de $n nao fechou com Esc" } }
  Diz 'depois de todos a lista continua' (Lista); Esc; Diz 'Esc fecha a lista' (-not (Lista))
} else {
  $meu = { @(Itens | Where-Object { $_.Current.Name -like '*PowerShell*' })[0] }; $i = & $meu; if (-not $i) { 'nao achei o app de teste'; exit 1 }
  $m = Menu $i; Foto 1; Diz "botao direito abre o menu e a lista continua ($m)" ($m.Count -gt 0 -and (Lista))
  Esc; Diz 'Esc fecha so o menu do app' ((Lista) -and @([M]::Vistas().Values | Where-Object { $m -contains $_ }).Count -eq 0)
  $m = Menu $i; $r = $i.Current.BoundingRectangle; Clique ([int]($r.X + 30)) ([int]($r.Y + $r.Height / 2)); Start-Sleep -Milliseconds 500
  "       lista=$(Lista) menu ainda=$(@([M]::Vistas().Values | Where-Object { $m -contains $_ }).Count)"; Diz 'clique na lista dispensa o menu e nao abre o app' ((Lista) -and @([M]::Vistas().Values | Where-Object { $m -contains $_ }).Count -eq 0)
  $m = Menu $i; Clique 100 60; Start-Sleep -Milliseconds 500; Diz 'clique fora fecha tudo' (-not (Lista))
  Abre; $i = & $meu; $m = Menu $i; $c = (@($m)[0] -split ' ')[1] -split ','; Clique ([int]$c[0] + 45) ([int]$c[3] - 14); Start-Sleep -Milliseconds 2600; Foto 2
  Diz 'Sair no menu: a lista continua e o app some dela' ((Lista) -and -not (& $meu))
  Esc; Ir 960 1072; Start-Sleep -Milliseconds 900; $s = $g.FindFirst('Descendants', (New-Object $P($A::NameProperty, 'Apps escondidos'))).Current.BoundingRectangle; $x = [int]($s.X + $s.Width / 2); $y = [int]($s.Y + $s.Height / 2)
  Clique $x $y; Start-Sleep -Milliseconds 900; Diz 'clique na seta abre a lista' (Lista); Clique $x $y; Start-Sleep -Milliseconds 700; Diz 'clique na seta de novo fecha' (-not (Lista))
}
[M]::SetCursorPos($ini.X, $ini.Y) | Out-Null
