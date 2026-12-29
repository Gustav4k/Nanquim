using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
namespace Nanquim;

/// <summary>
/// Quem tem ícone perto do relógio. Todo app entrega o ícone à primeira janela "Shell_TrayWnd" que encontra; a nossa fica na frente,
/// anota e repassa tudo ao Explorer. Assim o clique volta para o app certo e é ele quem abre o próprio menu.
/// Se o Nanquim cair, a janela some e os apps voltam a falar direto com o Explorer.
/// </summary>
static class Bandeja
{
    public const string Titulo = "NanquimBandeja";
    public class Icone { public IntPtr Dono; public uint Id, Aviso, Versao; public Guid Guid; public bool Oculto; public string Dica = ""; }
    public record Escondido(AppRef App, Icone Icone);

    static readonly List<Icone> icones = []; static readonly HashSet<string> tirados = new(StringComparer.OrdinalIgnoreCase); static readonly W.WndProc proc = Processo; static Thread fio; static volatile bool chega; static IntPtr nossa;

    // ---------- Receber e repassar ----------
    // Fio próprio: enquanto a resposta não sai, o app que mandou o ícone fica esperando.
    public static void Ligar() { if (fio != null) return; fio = new Thread(() => App.Tentar("bandeja", Rodar)) { IsBackground = true, Name = "bandeja" }; fio.Start(); }
    public static void Desligar() { chega = true; fio?.Join(1000); }

    static void Rodar()
    {
        var c = new W.WNDCLASS { Proc = Marshal.GetFunctionPointerForDelegate(proc), Nome = "Shell_TrayWnd" }; W.RegisterClassW(ref c);
        W.GetWindowRect(Sistema.BarraNativa, out var r);
        nossa = W.CreateWindowExW(0x8 | 0x80 | 0x08000000, "Shell_TrayWnd", Titulo, 0x80000000, r.L, r.T, r.W, r.H, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (nossa == IntPtr.Zero) throw new InvalidOperationException("sem janela para a bandeja");
        W.ChangeWindowMessageFilterEx(nossa, 0x4A, 1, IntPtr.Zero); // apps com menos permissão também mandam
        try
        {
            bool avisei = false; long olhei = 0;
            while (!chega)
            {
                W.MsgWaitForMultipleObjects(0, IntPtr.Zero, false, 250, 0x4FF);
                while (W.PeekMessage(out var m, IntPtr.Zero, 0, 0, 1)) W.DispatchMessage(ref m);
                if (Environment.TickCount64 - olhei < 240) continue;
                olhei = Environment.TickCount64;
                bool frente = W.FindWindow("Shell_TrayWnd", null) == nossa;
                if (!frente) W.SetWindowPos(nossa, new IntPtr(-1), 0, 0, 0, 0, 0x13);
                // Só depois de estar na frente: quem já estava aberto entrega o ícone de novo.
                else if (!avisei) { avisei = true; W.SendNotifyMessage(new IntPtr(0xFFFF), W.RegisterWindowMessage("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero); }
            }
        }
        finally { W.DestroyWindow(nossa); nossa = IntPtr.Zero; }
    }

    static IntPtr Processo(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        if (m == 0x10) return IntPtr.Zero;
        if (m != 0x4A && m != 0x111 && m is < 0x400 or >= 0xC000) return W.DefWindowProcW(h, m, w, l);
        W.SendMessageTimeout(Sistema.BarraNativa, m, w, l, 0x2, 3000, out var res);
        try { if (m == 0x4A && Anotar(l)) return 1; } catch (Exception e) { Registro.Erro("ícone da bandeja", e); }
        return res;
    }

    /// <summary>Verdadeiro quando o app acabou de entregar o ícone: ele precisa ouvir que deu certo, mesmo que o Explorer já o tivesse.</summary>
    static unsafe bool Anotar(IntPtr l)
    {
        var c = (W.COPYDATA*)l; if (c->Tipo != 1 || c->Bytes < 8 + 24) return false;
        byte* p = (byte*)c->Dados; int n = c->Bytes - 8; uint faz = *(uint*)(p + 4); p += 8;
        uint U(int o) => o + 4 <= n ? *(uint*)(p + o) : 0;
        var dono = (IntPtr)(int)U(4); uint id = U(8), traz = U(12); var guid = (traz & 0x20) != 0 && n >= 952 ? *(Guid*)(p + 936) : Guid.Empty;
        lock (icones)
        {
            var i = icones.Find(x => guid != Guid.Empty ? x.Guid == guid : x.Dono == dono && x.Id == id);
            if (faz == 2)
            {
                if (i == null) return false;
                // Tirou o ícone mas segue rodando: não volta pela lista do Windows.
                icones.Remove(i); W.GetWindowThreadProcessId(i.Dono, out var pid); if (W.ExeDe(pid) is { } exe) tirados.Add(exe); return false;
            }
            if (faz > 4 || faz == 3 || dono == IntPtr.Zero) return false;
            if (faz == 4) { if (i != null) i.Versao = U(800); return false; }
            // Uma mudança de ícone que já existia também serve para conhecê-lo.
            if (i == null) { icones.Add(i = new() { Guid = guid }); W.GetWindowThreadProcessId(dono, out var pid); if (W.ExeDe(pid) is { } exe) tirados.Remove(exe); }
            (i.Dono, i.Id) = (dono, id);
            if ((traz & 1) != 0) i.Aviso = U(16);
            if ((traz & 4) != 0 && n >= 280) { var s = new string((char*)(p + 24), 0, 128); int z = s.IndexOf('\0'); i.Dica = (z < 0 ? s : s[..z]).Trim(); }
            if ((traz & 8) != 0 && (U(284) & 1) != 0) i.Oculto = (U(280) & 1) != 0;
            return faz == 0;
        }
    }

    // ---------- Clicar ----------
    /// <summary>Botão direito: o mesmo que o Explorer manda, na mesma ordem. O menu que abre é o do próprio app.</summary>
    public static bool Menu(Icone i, int x, int y)
    {
        W.GetWindowThreadProcessId(i.Dono, out var pid); W.AllowSetForegroundWindow(pid); // sem isso o menu não fecha ao clicar fora
        bool Manda(uint m) => i.Versao >= 4
            ? W.PostMessage(i.Dono, i.Aviso, (IntPtr)((y << 16) | (x & 0xFFFF)), (IntPtr)(int)((i.Id << 16) | m))
            : W.PostMessage(i.Dono, i.Aviso, (IntPtr)(int)i.Id, (IntPtr)(int)m);
        bool foi = Manda(0x200) & Manda(0x204) & Manda(0x205);
        return i.Versao >= 3 ? foi & Manda(0x7B) : foi;
    }

    // ---------- Listar ----------
    public static List<Escondido> Abertos()
    {
        List<Icone> vivos; lock (icones) { icones.RemoveAll(i => !W.IsWindow(i.Dono)); vivos = [.. icones.Where(i => !i.Oculto && i.Aviso != 0)]; }
        var l = new List<Escondido>(); var exes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var i in vivos)
        {
            W.GetWindowThreadProcessId(i.Dono, out var pid); if (W.ExeDe(pid) is not { } exe) continue;
            exes.Add(exe); if (Dono(exe) is { } a) l.Add(new(a, i));
        }
        lock (icones) exes.UnionWith(tirados);
        // Quem não respondeu ao chamado aparece pela lista que o Windows guarda, sem o menu.
        var abertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses()) using (p) if (W.ExeDe((uint)p.Id) is { } e) abertos.Add(e);
        using var raiz = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings");
        foreach (var nome in raiz?.GetSubKeyNames() ?? [])
        {
            using var k = raiz.OpenSubKey(nome); var exe = Caminho(k?.GetValue("ExecutablePath") as string);
            if (exe != null && abertos.Contains(exe) && exes.Add(exe) && Dono(exe) is { } a) l.Add(new(a, null));
        }
        return [.. l.OrderBy(a => a.App.Nome, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>O registro troca as pastas conhecidas pelo código delas: {código}\resto.</summary>
    public static string Caminho(string s)
    {
        if (string.IsNullOrEmpty(s) || s[0] != '{') return s;
        int f = s.IndexOf('}'); return f > 0 && Guid.TryParse(s[..(f + 1)], out var g) && W.Pasta(g) is { } p ? p + s[(f + 1)..] : null;
    }

    /// <summary>App da loja abre pelo nome do pacote; o resto, pelo próprio programa.</summary>
    static AppRef Dono(string exe)
    {
        var arq = Path.GetFileName(exe).ToLowerInvariant();
        if (arq is "explorer.exe" or "monotificationux.exe" || string.Equals(exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return null; // peças do Windows e nós mesmos
        if (arq == "securityhealthsystray.exe") return Catalogo.Apps.FirstOrDefault(x => x.Id.StartsWith("Microsoft.SecHealthUI"));
        if (Pacote(exe) is { } pac && Catalogo.Apps.FirstOrDefault(a => a.Id.StartsWith(pac + "!", StringComparison.OrdinalIgnoreCase)) is { } loja) return loja;
        return Catalogo.Apps.FirstOrDefault(a => string.Equals(a.Exe, exe, StringComparison.OrdinalIgnoreCase)) ?? new(Nome(exe), exe, exe);
    }

    // O nome do produto é o que a pessoa conhece, menos quando o app deixou o da ferramenta com que foi feito.
    static string Nome(string exe) => Proprio.Nome(exe) ?? (FileVersionInfo.GetVersionInfo(exe).ProductName?.Trim() is { Length: > 0 } n && n is not ("Electron" or "Unreal Engine") ? n : Path.GetFileNameWithoutExtension(exe));

    /// <summary>...\WindowsApps\Nome_versão_x64__código\... vira Nome_código.</summary>
    public static string Pacote(string exe)
    {
        var p = exe.Split('\\'); int i = Array.FindIndex(p, x => x.Equals("WindowsApps", StringComparison.OrdinalIgnoreCase)); if (i < 0 || i + 1 >= p.Length) return null;
        var n = p[i + 1].Split('_'); return n.Length < 3 ? null : n[0] + "_" + n[^1];
    }
}
