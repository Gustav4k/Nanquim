# Compara o Windows antes e depois do Nanquim: saindo normalmente e derrubado a forca. Fecha o instalado e o reabre no fim.
$raiz = Split-Path $PSScriptRoot; $exe = "$raiz\bin\Release\net11.0-windows10.0.22621.0\win-x64\Nanquim.exe"; $inst = "$env:LOCALAPPDATA\Programs\Nanquim\Nanquim.exe"
Add-Type -AssemblyName System.Windows.Forms
Add-Type @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class V {
  delegate bool E(IntPtr h, IntPtr l); public struct R { public int L, T, Ri, B; } public struct A { public int Len, Min; }
  const string U = "user32.dll"; const CharSet C = CharSet.Unicode;
  [DllImport(U)] static extern bool EnumWindows(E e, IntPtr l);
  [DllImport(U, CharSet = C)] static extern IntPtr GetPropW(IntPtr h, string n);
  [DllImport(U, CharSet = C)] static extern IntPtr FindWindowW(string c, string t);
  [DllImport(U, CharSet = C)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string t);
  [DllImport(U, CharSet = C)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
  [DllImport(U)] static extern bool IsWindowVisible(IntPtr h);
  [DllImport(U)] static extern IntPtr GetForegroundWindow();
  [DllImport(U)] static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport(U)] static extern bool SystemParametersInfoW(int a, int b, ref A c, int d);
  [DllImport(U)] static extern bool RegisterHotKey(IntPtr h, int i, uint m, uint k);
  [DllImport(U)] static extern bool UnregisterHotKey(IntPtr h, int i);
  static string T(IntPtr h) { var s = new StringBuilder(200); GetWindowTextW(h, s, 200); return s.ToString(); }
  public static bool Barra() { var h = IntPtr.Zero; do h = FindWindowExW(IntPtr.Zero, h, "Shell_TrayWnd", null); while (h != IntPtr.Zero && T(h) == "NanquimBandeja"); return IsWindowVisible(h); }
  public static bool Icones() { var d = FindWindowExW(FindWindowW("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null); var w = IntPtr.Zero;
    while (d == IntPtr.Zero && (w = FindWindowExW(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero) d = FindWindowExW(w, IntPtr.Zero, "SHELLDLL_DefView", null);
    return IsWindowVisible(FindWindowExW(d, IntPtr.Zero, "SysListView32", null)); }
  public static int Contornos() { int n = 0; EnumWindows((h, l) => { if (GetPropW(h, "NanquimBorda") != IntPtr.Zero) n++; return true; }, IntPtr.Zero); return n; }
  public static int Anim() { var a = new A { Len = 8 }; SystemParametersInfoW(0x48, 8, ref a, 0); return a.Min; }
  public static bool Livre(uint m, uint k) { bool b = RegisterHotKey(IntPtr.Zero, 9, m, k); if (b) UnregisterHotKey(IntPtr.Zero, 9); return b; }
  public static bool Cheia() { var f = GetForegroundWindow(); R r; GetWindowRect(f, out r); var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; return f != FindWindowW("Progman", null) && r.L <= 0 && r.T <= 0 && r.Ri >= s.Width && r.B >= s.Height; }
}
'@ -ReferencedAssemblies System.Windows.Forms, System.Drawing
function Estado {
  $k = Get-ItemProperty 'HKCU:\Control Panel\Desktop'; $w = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers'
  [ordered]@{ barra = [V]::Barra(); icones = [V]::Icones(); papel = $k.WallPaper; estilo = $k.WallpaperStyle; lado = $k.TileWallpaper; tipo = $w.BackgroundType; animacao = [V]::Anim(); area = "$([Windows.Forms.Screen]::PrimaryScreen.WorkingArea)"
    contornos = [V]::Contornos(); altEspaco = [V]::Livre(1, 0x20); ctrlAltQ = [V]::Livre(3, 0x51); inicio = Test-Path "$([Environment]::GetFolderPath('Startup'))\Nanquim.lnk" }
}
function Compara($nome, $a, $b) { $d = @($a.Keys | Where-Object { "$($a[$_])" -ne "$($b[$_])" }); "$(if ($d) { 'FALHOU' } else { 'ok    ' }) $nome$(if ($d) { ': ' + (($d | ForEach-Object { "$_ era [$($a[$_])] ficou [$($b[$_])]" }) -join '; ') })" }
function Meus { @(Get-Process Nanquim -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe -or $_.Path -eq $inst }) }
function Acabou { for ($i = 0; $i -lt 40 -and (Meus).Count; $i++) { Start-Sleep -Milliseconds 300 }; Start-Sleep 1 }
if ([V]::Cheia()) { 'tela cheia em uso, nao testei'; exit 2 }
$aberto = (Meus).Count -gt 0; if ($aberto) { & $inst --sair; Acabou }
$env:NANQUIM_DADOS = "$raiz\dados-teste"; $antes = Estado
foreach ($jeito in 'sair', 'derrubar') {
  $p = Start-Process $exe -PassThru; Start-Sleep 9; $durante = Estado
  $mudou = @($antes.Keys | Where-Object { "$($antes[$_])" -ne "$($durante[$_])" }); "$(if ($mudou.Count -ge 6) { 'ok    ' } else { 'FALHOU' }) aberto, mudou: $($mudou -join ', ')"
  if ($jeito -eq 'sair') { & $exe --sair } else { Stop-Process -Id $p.Id -Force }
  Acabou; Compara "depois de $jeito, tudo como antes" $antes (Estado)
}
Remove-Item Env:NANQUIM_DADOS; if ($aberto) { Start-Process $inst }
