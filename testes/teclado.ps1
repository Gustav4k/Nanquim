# Abre um bloco de texto proprio, troca o idioma dele e confere se a barra do Nanquim acompanha. Fecha o que abriu; os outros programas ficam como estavam.
Add-Type -AssemblyName System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type 'using System; using System.Runtime.InteropServices; public class Y { [DllImport("user32.dll")] public static extern int GetKeyboardLayoutList(int n, IntPtr[] l); [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint t); [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l); }'
$A = [Windows.Automation.AutomationElement]; $tipo = (New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))
function Barra { foreach ($p in Get-Process Nanquim) { foreach ($w in $A::RootElement.FindAll('Children', (New-Object Windows.Automation.PropertyCondition($A::ProcessIdProperty, $p.Id)))) { foreach ($b in $w.FindAll('Descendants', $tipo)) { if ($b.Current.Name -like 'Teclado: *') { return $b } } } } }
function Espera($s) { $f = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $f) { [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 30 } }
function Diz($q, $ok) { "$(if ($ok) { 'ok    ' } else { 'FALHOU' }) $q" }
$l = New-Object IntPtr[] 20; $n = [Y]::GetKeyboardLayoutList(20, $l); $l = $l[0..($n - 1)]; if ($n -lt 2) { 'so um teclado instalado: nada a conferir'; exit }
$antes = [Y]::GetKeyboardLayout(0)
$j = New-Object Windows.Forms.Form; $j.Text = 'Teste do teclado'; $c = New-Object Windows.Forms.TextBox; $j.Controls.Add($c); $j.TopMost = $true; $j.Show(); $j.Activate(); [void]$c.Focus(); Espera 2
if ([Y]::GetForegroundWindow() -ne $j.Handle) { 'a janela de teste nao ficou na frente: rode de novo'; $j.Close(); exit 2 }
$nomes = @(); foreach ($h in $l) { [void][Y]::PostMessage($c.Handle, 0x50, [IntPtr]::Zero, $h); Espera 2; $x = (Barra).Current.Name; $nomes += $x; Diz "janela em $('{0:X8}' -f ($h.ToInt64() -band 0xffffffffL)): $x" ([Y]::GetKeyboardLayout(0) -eq $h -and $x) }
Diz 'cada teclado aparece com um nome' (@($nomes | Select-Object -Unique).Count -eq $n)
# Escolher pelo menu da barra.
$b = Barra; $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Espera 1
$m = @($A::RootElement.FindAll('Descendants', (New-Object Windows.Automation.AndCondition((New-Object Windows.Automation.PropertyCondition($A::ProcessIdProperty, $b.Current.ProcessId)), (New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty, [Windows.Automation.ControlType]::MenuItem))))))
"       com o menu aberto, a janela de teste segue na frente: $([Y]::GetForegroundWindow() -eq $j.Handle)"
"       menu: $(($m | ForEach-Object { $_.Current.Name }) -join ' | ')"
$alvo = @($m | Where-Object { $_.Current.Name -eq $nomes[0].Substring(9) })[0]
if ($alvo) { $alvo.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Espera 2 }; Diz 'depois de escolher, a janela de teste esta na frente' ([Y]::GetForegroundWindow() -eq $j.Handle); "       teclado dela: $('{0:X8}' -f ([Y]::GetKeyboardLayout(0).ToInt64() -band 0xffffffffL))"; Diz 'escolher no menu troca o teclado da janela' ([Y]::GetKeyboardLayout(0) -eq $l[0]); Diz 'e a barra acompanha' ((Barra).Current.Name -eq $nomes[0])
[void][Y]::PostMessage($c.Handle, 0x50, [IntPtr]::Zero, $antes); Espera 1; $j.Close()
