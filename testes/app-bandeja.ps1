# App de mentira com icone na bandeja e menu Abrir/Sair, mais uma janelinha para o clique "fora". Fecha sozinho em 80 s.
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$f = New-Object Windows.Forms.Form; $f.Text = 'AlvoFora'; $f.FormBorderStyle = 'None'; $f.StartPosition = 'Manual'; $f.SetBounds(20, 20, 160, 80); $f.TopMost = $true; $f.ShowInTaskbar = $false
$n = New-Object Windows.Forms.NotifyIcon; $n.Icon = [Drawing.SystemIcons]::Information; $n.Text = 'Teste da bandeja'
$m = New-Object Windows.Forms.ContextMenuStrip; $m.Items.Add('Abrir') | Out-Null; $m.Items.Add('Pausar') | Out-Null
$m.Items.Add('Sair').add_Click({ $n.Visible = $false; $n.Dispose(); [Windows.Forms.Application]::Exit() }); $n.ContextMenuStrip = $m; $n.Visible = $true
$t = New-Object Windows.Forms.Timer; $t.Interval = 80000; $t.add_Tick({ $n.Dispose(); [Windows.Forms.Application]::Exit() }); $t.Start()
[Windows.Forms.Application]::Run($f)
