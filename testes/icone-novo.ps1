# Abre um app de mentira com icone preto, troca o arquivo por um de icone branco (como faz um atualizador) e confere que a barra troca sozinha. Nao usa o mouse.
param([int]$Espera = 0, [string]$Fotos) # -Fotos: pasta para um recorte do icone a cada olhada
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
# Recolhida na gota a barra nao mostra os icones: abrir uma pagina a estende, sem mouse.
function Abre { $b = $g.FindAll('Descendants', $tipo) | Where-Object { $_.Current.Name -eq 'Ajustes' } | Select-Object -First 1; if ($b) { $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 900 } }
function Aberta { @($g.FindAll('Descendants', $tipo) | Where-Object { $_.Current.Name -like '*Tempestade*' }).Count -gt 0 }
function Vista { $b = Botao; $b -and [J]::IsWindowVisible($h) -and -not $b.Current.IsOffscreen -and -not $b.Current.BoundingRectangle.IsEmpty -and $b.Current.BoundingRectangle.Width -gt 10 }
# O brilho no meio do icone, na tela.
function Brilho { if (-not (Aberta)) { Abre }; if (-not (Aberta) -or -not (Vista)) { return -1 }; $r = (Botao).Current.BoundingRectangle; $script:lugar = "$([int]$r.X),$([int]$r.Y)"; $m = New-Object Drawing.Bitmap ([int]$r.Width), ([int]$r.Height); $z = [Drawing.Graphics]::FromImage($m); $z.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $m.Size)
  if ($Fotos) { $script:n++; $m.Save(("$Fotos\{0:00}-{1:00}s.png" -f $script:n, [int]$t.Elapsed.TotalSeconds)) }
  # Quatro pontos do miolo: um reflexo ou um vizinho passando nao engana todos.
  $v = (@(-5, 5 | ForEach-Object { $x = $_; -7, 3 | ForEach-Object { $m.GetPixel([int]($r.Width / 2 + $x), [int]($r.Height / 2 + $_)).GetBrightness() } }) | Measure-Object -Average).Average; $z.Dispose(); $m.Dispose(); [Math]::Round($v, 2) }
$p = $null; $ok = $false
try {
  Fabrica ([Drawing.Color]::Black) "$d\um"; Fabrica ([Drawing.Color]::White) "$d\dois"; Copy-Item "$d\um.exe" $exe
  $p = Start-Process $exe -PassThru; $t.Restart(); do { Start-Sleep 1; $antes = Brilho } while (($antes -lt 0 -or $antes -gt .4) -and $t.Elapsed.TotalSeconds -lt 20)
  "antes: brilho $antes em $lugar"; Rename-Item $exe 'velho.exe'; Copy-Item "$d\dois.exe" $exe; $t.Restart()
  do { Start-Sleep 6; $depois = Brilho } while ($depois -lt .85 -and $t.Elapsed.TotalSeconds -lt 50)
  $ok = $antes -ge 0 -and $antes -le .4 -and $depois -ge .85; "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) icone novo na barra em $([int]$t.Elapsed.TotalSeconds) s, brilho $depois"
} finally { if (Aberta) { Abre }; if ($p -and -not $p.HasExited) { $p.Kill(); $p.WaitForExit() }; Start-Sleep 1; Remove-Item -Recurse -Force -LiteralPath $d }
exit $(if ($ok) { 0 } else { 1 })
