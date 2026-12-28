# De que e feita a memoria em uso de um processo: propria, e a compartilhada arquivo por arquivo.
param([int]$Id)
Add-Type @'
using System; using System.Text; using System.Linq; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class Mapa {
  [StructLayout(LayoutKind.Sequential)] struct I { public IntPtr B, AB; public uint AP; public ushort Part; public IntPtr Size; public uint State, Prot, Type; }
  [StructLayout(LayoutKind.Sequential)] struct E { public IntPtr A; public ulong F; }
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool b, int p);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr a, out I i, IntPtr n);
  [DllImport("psapi.dll")] static extern bool QueryWorkingSetEx(IntPtr h, [In, Out] E[] e, int n);
  [DllImport("psapi.dll", CharSet = CharSet.Unicode)] static extern int GetMappedFileNameW(IntPtr h, IntPtr a, StringBuilder s, int n);
  public static string Ver(int pid) {
    var h = OpenProcess(0x410, false, pid); long a = 0; var t = new Dictionary<string, long>(); long prop = 0, comp = 0; I i;
    while (VirtualQueryEx(h, (IntPtr)a, out i, (IntPtr)Marshal.SizeOf(typeof(I))) != IntPtr.Zero) {
      long n = (long)i.Size, b = (long)i.B;
      if (i.State == 0x1000) {
        var s = new StringBuilder(300); if (i.Type != 0x20000) GetMappedFileNameW(h, i.B, s, 300);
        var nome = i.Type == 0x20000 ? "(propria)" : s.Length > 0 ? System.IO.Path.GetFileName(s.ToString()) : "(secao sem arquivo, protecao " + i.Prot.ToString("x") + ")";
        for (long o = 0; o < n; o += 4096 * 4096) { int k = (int)Math.Min(4096, (n - o) / 4096); var e = new E[k]; for (int j = 0; j < k; j++) e[j].A = (IntPtr)(b + o + j * 4096L); if (!QueryWorkingSetEx(h, e, k * 16)) continue;
          foreach (var x in e) if ((x.F & 1) != 0) { bool c = (x.F >> 15 & 1) != 0; if (c) comp += 4096; else prop += 4096; if (c) { long v; t.TryGetValue(nome, out v); t[nome] = v + 4096; } } }
      }
      a = b + n; if (a >= 0x7fffffff0000) break;
    }
    return "propria em uso " + prop / 1048576 + " MB, compartilhada " + comp / 1048576 + " MB\n" + string.Join("\n", t.OrderByDescending(x => x.Value).Take(14).Select(x => "  " + x.Value / 1048576 + " MB " + x.Key));
  }
}
'@
[Mapa]::Ver($Id)
