# Abre um app de mentira com icone branco, troca o arquivo por um de icone preto (como faz um atualizador) e confere que a barra troca sozinha. Nao usa o mouse.
param([int]$Espera = 0)
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type 'using System; using System.Runtime.InteropServices; public static class J { [DllImport("user32.dll")] public static extern IntPtr FindWindow(string c, string t); [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); }'
[J]::SetProcessDPIAware() | Out-Null
$h = [J]::FindWindow([NullString]::Value, 'Nanquim'); if ($h -eq [IntPtr]::Zero) { 'FALHOU o Nanquim nao esta aberto'; exit 1 }
$t = [Diagnostics.Stopwatch]::StartNew(); while (-not [J]::IsWindowVisible($h)) { if ($t.Elapsed.TotalSeconds -ge $Espera) { 'ha um programa em tela cheia: nao testei'; exit 2 }; Start-Sleep 2 }
$d = Join-Path $env:TEMP "nanquim-icone-$PID"; New-Item -ItemType Directory $d | Out-Null; $exe = "$d\alvo.exe"; $nome = "IconeTeste$PID"
function Fabrica($cor, $saida) {
  $b = New-Object Drawing.Bitmap 256, 256; $g = [Drawing.Graphics]::FromImage($b); $g.Clear($cor); $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $p = $m.ToArray()
  $o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; $w.Write([byte[]](0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 1, 0, 32, 0)); $w.Write([int]$p.Length); $w.Write([int]22); $w.Write($p); [IO.File]::WriteAllBytes("$saida.ico", $o.ToArray())
  "using System.Windows.Forms; [assembly: System.Reflection.AssemblyTitle(`"$nome`")] static class G { [System.STAThread] static void Main() { Application.Run(new Form { Text = `"$nome`", StartPosition = FormStartPosition.Manual, Left = 40, Top = 40, Width = 300, Height = 160 }); } }" | Set-Content "$saida.cs"
  & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/win32icon:$saida.ico" "/out:$saida.exe" "$saida.cs" /r:System.Windows.Forms.dll /r:System.Drawing.dll
}
$A = [Windows.Automation.AutomationElement]; $g = $A::FromHandle($h); $tipo = New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
function Botao { $g.FindAll('Descendants', $tipo) | Where-Object { $_.Current.Name -like "$nome*" } | Select-Object -First 1 }
# O brilho no meio do icone, na tela.
function Brilho { $b = Botao; if (-not $b) { return -1 }; $r = $b.Current.BoundingRectangle; if ($r.IsEmpty -or $r.Width -lt 10) { return -1 }; $m = New-Object Drawing.Bitmap 4, 4; $z = [Drawing.Graphics]::FromImage($m); $z.CopyFromScreen([int]($r.X + $r.Width / 2 - 2), [int]($r.Y + $r.Height / 2 - 4), 0, 0, $m.Size); $v = $m.GetPixel(2, 2).GetBrightness(); $z.Dispose(); $m.Dispose(); [Math]::Round($v, 2) }
$p = $null; $ok = $false
try {
  Fabrica ([Drawing.Color]::White) "$d\um"; Fabrica ([Drawing.Color]::Black) "$d\dois"; Copy-Item "$d\um.exe" $exe
  $p = Start-Process $exe -PassThru; $t.Restart(); do { Start-Sleep 1; $antes = Brilho } while ($antes -lt .6 -and $t.Elapsed.TotalSeconds -lt 20)
  "antes: brilho $antes"; Rename-Item $exe 'velho.exe'; Copy-Item "$d\dois.exe" $exe; $t.Restart()
  do { Start-Sleep 1; $depois = Brilho } while (($depois -gt .4 -or $depois -lt 0) -and $t.Elapsed.TotalSeconds -lt 50)
  $ok = $antes -ge .6 -and $depois -ge 0 -and $depois -le .4; "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) icone novo na barra em $([int]$t.Elapsed.TotalSeconds) s, brilho $depois"
} finally { if ($p -and -not $p.HasExited) { $p.Kill(); $p.WaitForExit() }; Start-Sleep 1; Remove-Item -Recurse -Force -LiteralPath $d }
exit $(if ($ok) { 0 } else { 1 })
