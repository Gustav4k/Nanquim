using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
namespace Nanquim;

/// <summary>Tudo que muda no Windows passa por aqui, e é desfeito por aqui.</summary>
static class Sistema
{
    class Original { public string Papel { get; set; } public string Copia { get; set; } public string Estilo { get; set; } public string Lado { get; set; } public int Anim { get; set; } = 1; public bool Icones { get; set; } = true; public bool Vivo { get; set; } }
    static string Arq => Path.Combine(Config.Pasta, "windows-original.json");
    static IntPtr dono;
    static bool reservado;

    /// <summary>Sem /f: um programa com trabalho não salvo ainda pode segurar o desligamento.</summary>
    public static void Desligar(bool reiniciar) => Process.Start(new ProcessStartInfo("shutdown", reiniciar ? "/r /t 0" : "/s /t 0") { CreateNoWindow = true })?.Dispose();

    /// <summary>A barra do Windows, pulando a janela que a Bandeja põe na frente dela.</summary>
    public static IntPtr BarraNativa { get { var h = IntPtr.Zero; do h = W.FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null); while (h != IntPtr.Zero && W.Titulo(h) == Bandeja.Titulo); return h; } }

    /// <summary>Guarda como o Windows estava. Se já existe (o app caiu antes), o arquivo antigo é o verdadeiro.</summary>
    public static void Guardar()
    {
        if (File.Exists(Arq)) return;
        using var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
        var o = new Original { Papel = k?.GetValue("WallPaper") as string ?? "", Estilo = k?.GetValue("WallpaperStyle") as string, Lado = k?.GetValue("TileWallpaper") as string, Vivo = FundoVivo(k?.GetValue("WallPaper") as string) };
        var tema = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
        if (o.Papel != "" && File.Exists(tema)) App.Tentar("copiar o papel", () => { var c = Path.Combine(Config.Pasta, "papel-original.jpg"); File.Copy(tema, c, true); o.Copia = c; }); // o Windows pode estar usando
        var a = new W.ANIMATIONINFO { Len = 8 };
        if (W.SystemParametersInfoW(0x48, 8, ref a, 0)) o.Anim = a.Min;
        o.Icones = ListaDeIcones() is var l && (l == IntPtr.Zero || W.IsWindowVisible(l));
        Config.Gravar(Arq, JsonSerializer.Serialize(o));
    }

    /// <summary>Apresentação de slides, Destaque do Windows ou uma imagem por monitor: trocar o papel apagaria essa escolha, e não há como devolvê-la.</summary>
    static bool FundoVivo(string papel)
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers");
        if (k?.GetValue("BackgroundType") is int tipo && tipo is not (0 or 1)) return true;
        if (string.IsNullOrEmpty(papel) || W.GetSystemMetrics(80) < 2) return false;
        try { var d = (IDesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD"))); d.GetWallpaper(null, out var s); return string.IsNullOrEmpty(s); }
        catch (COMException e) { Registro.Erro("papel de cada monitor", e); return true; } // na dúvida, não mexe
    }
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper { void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string papel); [PreserveSig] int GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] out string papel); }

    public static void Restaurar()
    {
        MostrarBarraNativa(true);
        PintarBordas(null);
        if (!File.Exists(Arq)) { MostrarIcones(true); return; }
        Original o;
        try { o = JsonSerializer.Deserialize<Original>(File.ReadAllText(Arq)); }
        catch (JsonException e) { Registro.Erro("restaurar", e); o = new(); }
        MostrarIcones(o.Icones);
        AnimacaoNativa(o.Anim != 0);
        lock (papel) PapelOriginal(o);
        File.Delete(Arq);
    }

    static void PapelOriginal(Original o)
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true);
        // Só devolve se o papel atual ainda é nosso: a pessoa pode ter trocado no meio.
        if (o.Papel == null || k?.GetValue("WallPaper") is not string atual || !atual.StartsWith(Config.Pasta, StringComparison.OrdinalIgnoreCase)) return;
        foreach (var (nome, v) in new[] { ("WallpaperStyle", o.Estilo), ("TileWallpaper", o.Lado) }) if (v != null) k.SetValue(nome, v); else k.DeleteValue(nome, false);
        W.SystemParametersInfoW(0x14, 0, o.Papel == "" || File.Exists(o.Papel) ? o.Papel : o.Copia ?? "", 3);
    }

    /// <summary>Sem arquivo, volta o papel da pessoa.</summary>
    public static void PorPapel(string arq, Func<bool> aindaVale)
    {
        // Fora da linha da tela: o Windows avisa todos os programas e espera a resposta de cada um.
        lock (papel) { if (aindaVale()) TrocarPapel(arq); }
    }
    static readonly object papel = new();
    static void TrocarPapel(string arq)
    {
        var o = File.Exists(Arq) ? JsonSerializer.Deserialize<Original>(File.ReadAllText(Arq)) : null;
        if (arq == null) { if (o != null) PapelOriginal(o); return; }
        if (o?.Vivo == true) { Registro.Nota("papel de parede mantido: slides, Destaque do Windows ou um por monitor"); return; }
        using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true)) { k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
        if (!W.SystemParametersInfoW(0x14, 0, arq, 3)) Registro.Nota("papel de parede recusado: " + Marshal.GetLastWin32Error());
    }

    public static void AnimacaoNativa(bool liga)
    {
        var a = new W.ANIMATIONINFO { Len = 8, Min = liga ? 1 : 0 };
        W.SystemParametersInfoW(0x49, 8, ref a, 0);
    }

    public static void MostrarBarraNativa(bool sim)
    {
        var b = BarraNativa;
        if (b != IntPtr.Zero && W.IsWindowVisible(b) != sim) W.ShowWindow(b, sim ? 8 : 0);
    }

    static IntPtr ListaDeIcones()
    {
        var def = W.FindWindowEx(W.FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null);
        if (def == IntPtr.Zero)
            W.EnumWindows((h, _) => { if (W.Classe(h) == "WorkerW") def = W.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null); return def == IntPtr.Zero; }, IntPtr.Zero);
        return W.FindWindowEx(def, IntPtr.Zero, "SysListView32", null);
    }
    public static void MostrarIcones(bool sim)
    {
        var lista = ListaDeIcones();
        if (lista != IntPtr.Zero) W.ShowWindow(lista, sim ? 8 : 0);
    }

    /// <summary>Reserva o rodapé como uma AppBar somada à barra do Windows: se o app morrer, o Explorer devolve o espaço sozinho.</summary>
    public static void ReservarRodape(IntPtr h, int altura)
    {
        dono = h;
        var d = new W.APPBARDATA { Len = Marshal.SizeOf<W.APPBARDATA>(), H = h, Msg = 0x8001, Borda = 3 };
        if (!reservado) { W.SHAppBarMessage(0, ref d); reservado = true; }
        bool auto = ((long)W.SHAppBarMessage(4, ref d) & 1) != 0;
        W.GetWindowRect(BarraNativa, out var n);
        int nativa = auto ? 0 : n.H, tw = W.GetSystemMetrics(0), th = W.GetSystemMetrics(1);
        d.R = new RECT(0, th - Math.Max(altura, nativa), tw, th - nativa);
        W.SHAppBarMessage(3, ref d);
    }
    public static void LiberarRodape()
    {
        if (!reservado) return;
        var d = new W.APPBARDATA { Len = Marshal.SizeOf<W.APPBARDATA>(), H = dono };
        W.SHAppBarMessage(1, ref d); reservado = false;
    }

    static IntPtr bordaAtual;
    public static void PintarBordas(Tema t)
    {
        if (t == null)
        {
            // Todas as que marcamos, até as de outra área de trabalho, que a lista de apps não mostra.
            W.EnumWindows((h, _) => { if (W.GetPropW(h, Marca) != IntPtr.Zero) Borda(h, -1); return true; }, IntPtr.Zero);
            bordaAtual = IntPtr.Zero;
            return;
        }
        foreach (var j in Janelas.Listar()) Borda(j.H, ColorRef(t.BordaFundo));
        BordaFrente(W.GetForegroundWindow());
    }
    public static void BordaFrente(IntPtr h)
    {
        if (!Config.Atual.Bordas || h == bordaAtual) return;
        if (bordaAtual != IntPtr.Zero) Borda(bordaAtual, ColorRef(T.Atual.BordaFundo));
        if (Janelas.EhApp(h)) Borda(bordaAtual = h, ColorRef(T.Atual.BordaFrente));
    }
    // A marca fica na janela: assim o vigia, que é outro processo, também sabe quais pintamos.
    const string Marca = "NanquimBorda";
    static void Borda(IntPtr h, int cor) { if (cor == -1) W.RemovePropW(h, Marca); else W.SetPropW(h, Marca, 1); W.DwmSetWindowAttribute(h, 34, ref cor, 4); }
    static int ColorRef(string hex) { var c = T.Cor(hex); return c.R | c.G << 8 | c.B << 16; }

    static string Atalho => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Nanquim.lnk");
    public static bool IniciaComWindows
    {
        get => File.Exists(Atalho);
        set
        {
            if (!value) { File.Delete(Atalho); return; }
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            var l = sh.CreateShortcut(Atalho);
            l.TargetPath = Environment.ProcessPath;
            l.WorkingDirectory = AppContext.BaseDirectory;
            l.Save();
        }
    }
}
