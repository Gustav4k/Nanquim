# Abre uma janela normal, uma ilha e um mascote quase invisiveis: a barra so pode contar a normal. Nao usa o mouse.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type 'using System; using System.Runtime.InteropServices; public class F { [DllImport("user32.dll")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v); [DllImport("user32.dll")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n); }'
$A = [Windows.Automation.AutomationElement]; $area = [Windows.Forms.Screen]::PrimaryScreen.WorkingArea
function Conta { $n = 0; foreach ($p in Get-Process Nanquim) { foreach ($w in $A::RootElement.FindAll('Children', (New-Object Windows.Automation.PropertyCondition($A::ProcessIdProperty, $p.Id)))) { foreach ($b in $w.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))) { if ($b.Current.Name -match '(\d+) janela\(s\)') { $n += [int]$Matches[1] } } } }; $n }
function Espera($s) { $f = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $f) { [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 30 } }
function Nova($nome, $enfeite, $x, $y, $l, $a) {
  $j = New-Object Windows.Forms.Form; $j.Text = $nome; $j.StartPosition = 'Manual'; $j.Opacity = 0.01; $j.ShowInTaskbar = $true
  if ($enfeite) { $j.FormBorderStyle = 'None'; $j.TopMost = $true }
  $j.Bounds = New-Object Drawing.Rectangle $x, $y, $l, $a; $h = $j.Handle
  if ($enfeite) { [void][F]::SetWindowLongPtr($h, -20, [IntPtr](([long][F]::GetWindowLongPtr($h, -20) -band -bnot 0x40000) -bor 0x28)) }
  [void][F]::ShowWindow($h, 4); $j }
$antes = Conta
$n = Nova 'Teste normal' $false 100 100 300 200; Espera 4; $com = Conta
$i = Nova 'Teste ilha' $true 580 0 760 340; $m = Nova 'Teste mascote' $true $area.X $area.Y $area.Width $area.Height; Espera 4; $todas = Conta
"estilos: ilha $('{0:X}' -f [long][F]::GetWindowLongPtr($i.Handle, -20)) / mascote $('{0:X}' -f [long][F]::GetWindowLongPtr($m.Handle, -20))"
$i.Close(); $m.Close(); $n.Close(); Espera 3
"janelas na barra: $antes, com a normal $com, com ilha e mascote $todas, no fim $(Conta)"
"$(if ($com -eq $antes + 1 -and $todas -eq $com) { 'ok    ' } else { 'FALHOU' }) so a janela normal conta"
