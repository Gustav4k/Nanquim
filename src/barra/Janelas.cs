using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;
namespace Nanquim;

record Jan(IntPtr H, string Titulo, AppRef App);

/// <summary>Quem está aberto e quais apps existem.</summary>
static class Janelas
{
    static readonly uint EuMesmo = (uint)Environment.ProcessId;
    static readonly ConcurrentDictionary<IntPtr, (string exe, string id)> donos = new();

    public static bool EhApp(IntPtr h)
    {
        if (!W.IsWindowVisible(h)) return false;
        long ex = (long)W.GetWindowLongPtr(h, -20);
        if ((ex & 0x80) != 0 || (ex & 0x08000000) != 0) return false;
        if (W.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return false;
        W.DwmGetWindowAttribute(h, 14, out int oculta, 4);
        if (oculta != 0) return false;
        W.GetWindowRect(h, out var r); if (Flutua((long)W.GetWindowLongPtr(h, -16), ex, r, W.Monitor(h).Tela)) return false;
        W.GetWindowThreadProcessId(h, out var pid);
        if (pid == EuMesmo) return false;
        return W.Titulo(h) != "" && W.Classe(h) is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Windows.UI.Core.CoreWindow");
    }

    /// <summary>Miniplayer, ilha, mascote e afins: por cima de tudo, sem título nem botão de minimizar. O app pede ao Windows para ficar fora da barra, mas esse pedido só o Explorer conhece. Jogo sem borda cobre a tela e continua valendo, a não ser que o clique passe direto (0x20): aí é enfeite.</summary>
    public static bool Flutua(long estilo, long ex, RECT r, RECT tela) => (ex & 0x8) != 0 && (ex & 0x40000) == 0 && (estilo & 0xCA0000) == 0 && ((ex & 0x20) != 0 || !(r.L <= tela.L && r.T <= tela.T && r.R >= tela.R && r.B >= tela.B));

    public static List<Jan> Listar()
    {
        var l = new List<Jan>();
        W.EnumWindows((h, _) => { if (EhApp(h)) l.Add(new(h, W.Titulo(h), Resolver(h))); return true; }, IntPtr.Zero);
        foreach (var h in donos.Keys) if (!W.IsWindow(h)) donos.TryRemove(h, out _);
        return l;
    }

    // Programa de administrador recusa os pedidos comuns de um app sem essa permissão; os do menu da janela (0x112) ele aceita.
    public static void Minimizar(IntPtr h) { if (!W.ShowWindowAsync(h, 6)) W.PostMessage(h, 0x112, 0xF020, 0); }
    public static void Restaurar(IntPtr h) { if (!W.ShowWindowAsync(h, 9)) W.PostMessage(h, 0x112, 0xF120, 0); }

    /// <summary>Pede para fechar. Se a janela continuar aberta é porque ela perguntou algo ("salvar?"): vem para a frente em vez de ficar escondida.</summary>
    public static async void Fechar(IntPtr h, Action<IntPtr> mostrar)
    {
        if (!W.IsWindowEnabled(h)) { mostrar(h); return; } // já há uma pergunta aberta nela
        if (!W.PostMessage(h, 0x10, 0, 0)) W.PostMessage(h, 0x112, 0xF060, 0);
        await Task.Delay(1200);
        if (EhApp(h)) mostrar(h);
    }

    public static List<IntPtr> De(string exe) => [.. donos.Where(d => string.Equals(d.Value.exe, exe, StringComparison.OrdinalIgnoreCase)).Select(d => d.Key)];

    static AppRef Resolver(IntPtr h)
    {
        var (exe, id) = donos.GetOrAdd(h, W.Processo);
        var cat = Catalogo.Apps;
        if (id != null && cat.FirstOrDefault(a => a.Id == id) is { } porId) return porId;
        if (exe == null) return new(W.Titulo(h), "janela:" + h, null);
        bool Mesmo(AppRef a) => string.Equals(a.Exe, exe, StringComparison.OrdinalIgnoreCase);
        return Config.Atual.Fixados?.FirstOrDefault(Mesmo) ?? cat.FirstOrDefault(Mesmo) ?? new(Catalogo.NomeDoExe(exe), exe, exe);
    }
}

static class Catalogo
{
    public static volatile IReadOnlyList<AppRef> Apps = [];
    static readonly ConcurrentDictionary<string, (BitmapSource img, string marca, AppRef app)> icones = new();
    /// <summary>Sobe quando um ícone já mostrado muda: as listas prontas se refazem.</summary>
    public static int Trocas;
    static readonly ConcurrentDictionary<string, string> nomes = new();
    static readonly BlockingCollection<Action> fila = [];
    static DateTime lido;

    static Catalogo()
    {
        var t = new Thread(() => { foreach (var a in fila.GetConsumingEnumerable()) try { a(); } catch (Exception e) { Registro.Erro("catálogo", e); } }) { IsBackground = true, Name = "catalogo" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public static string NomeDoExe(string exe) => nomes.GetOrAdd(exe, e =>
    {
        if (Proprio.Nome(e) is { } n) return n;
        try { return FileVersionInfo.GetVersionInfo(e).FileDescription?.Trim() is { Length: > 0 } d ? d : Path.GetFileNameWithoutExtension(e); }
        catch (IOException) { return Path.GetFileNameWithoutExtension(e); }
    });

    public static void Reler(Action pronto) { lido = default; Atualizar(pronto); }
    public static void Atualizar(Action pronto = null)
    {
        if (DateTime.Now - lido < TimeSpan.FromMinutes(3)) return;
        lido = DateTime.Now;
        fila.Add(() =>
        {
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            var l = new List<AppRef>();
            foreach (var it in sh.NameSpace("shell:AppsFolder").Items())
            {
                string id = it.Path, nome = it.Name, exe = it.ExtendedProperty("System.Link.TargetParsingPath") as string;
                if (Tipos.DeLoja(id)) exe = null;
                if (id == Explorador) exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                if (id.StartsWith("http") || (exe != null && !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !id.Contains('!'))) continue;
                if (nome.Contains("ninstall") || nome.Contains("esinstalar")) continue;
                l.Add(Batizar(new(nome, id, exe)));
            }
            l.AddRange(Tipos.Soltos([.. l])); Tipos.Ler(l); Apps = l.OrderBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (Config.Atual.Fixados == null) Config.Atual.Fixados = FixadosDoWindows(sh);
            else if (Config.Atual.Fixados.Any(a => Batizar(a) != a)) App.Ui(() => Config.Atual.Fixados = [.. Config.Atual.Fixados.Select(Batizar)]);
            if (pronto != null) App.Ui(pronto);
            Conferir(icones.Keys);
        });
    }

    // O Windows às vezes registra o app com o nome da base.
    static AppRef Batizar(AppRef a) => a.Nome == "Electron" && a.Exe != null ? a with { Nome = Proprio.Nome(a.Exe) ?? Path.GetFileNameWithoutExtension(a.Exe) } : a;

    const string Explorador = "Microsoft.Windows.Explorer";

    /// <summary>Posição de um nome na lista de fixados que o Windows guarda no registro. Só leitura.</summary>
    public static int Onde(byte[] lista, string nome) => lista.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes(nome));

    /// <summary>Programas comuns vêm dos atalhos; os da loja só existem no registro, que também dá a ordem.</summary>
    static List<AppRef> FixadosDoWindows(dynamic sh)
    {
        var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        using var chave = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband");
        var lista = chave?.GetValue("Favorites") as byte[] ?? [];
        var l = new List<(int pos, AppRef app)>();
        void Por(int pos, AppRef a) { if (!l.Any(x => x.app.Id == a.Id)) l.Add((pos < 0 ? int.MaxValue : pos, a)); }
        foreach (var a in Apps)
            if ((a.Id.Contains('!') || a.Id == Explorador) && Onde(lista, a.Id) is >= 0 and var pos) Por(pos, a);
        if (Directory.Exists(pasta))
            foreach (var it in sh.NameSpace(pasta).Items())
            {
                if (!it.IsLink) continue;
                string alvo = it.GetLink.Path, nome = it.Name, arq = Path.GetFileName((string)it.Path);
                if (string.IsNullOrEmpty(alvo) || !File.Exists(alvo)) continue;
                var a = Apps.FirstOrDefault(x => string.Equals(x.Exe, alvo, StringComparison.OrdinalIgnoreCase)) ?? new AppRef(nome, alvo, alvo);
                Por(Onde(lista, arq), a with { Nome = nome });
            }
        return l.OrderBy(x => x.pos).Select(x => x.app).ToList();
    }

    public static void Icone(AppRef a, Action<BitmapSource> usar)
    {
        if (icones.TryGetValue(a.Id, out var g)) { usar(g.img); return; }
        fila.Add(() =>
        {
            var marca = Marca(a); var i = Desenho(a);
            icones[a.Id] = (i, marca, a);
            App.Ui(() => usar(i));
        });
    }

    static string Endereco(AppRef a) => Path.IsPathRooted(a.Id) ? a.Id : @"shell:AppsFolder\" + a.Id;
    /// <summary>Muda quando o app se atualiza: o arquivo do ícone é outro (nos da loja o caminho leva a versão) ou foi regravado.</summary>
    static string Marca(AppRef a) => W.OndeIcone(Endereco(a)) is { } o && (a.Id.Contains('!') || File.Exists(o.arq)) ? o.arq + "|" + o.i + "|" + File.GetLastWriteTimeUtc(o.arq).Ticks : null;

    public static BitmapSource Desenho(AppRef a)
    {
        var b = W.OndeIcone(Endereco(a)) is { } o ? Cheio(Proprio.DoArquivo(o.arq, o.i)) : null;
        b ??= Cheio(W.Icone(Endereco(a), 256)) ?? (a.Exe != null ? Cheio(W.Icone(a.Exe, 256)) : null);
        if (b != null && Proprio.EhLogo(b)) b = Proprio.Achar(a.Exe);
        return Icones.Recortar(b ?? Inicial(a.Nome));
    }

    static readonly HashSet<string> esperando = [];
    /// <summary>Procura ícones que mudaram desde que foram lidos. A troca espera o arquivo ficar quieto: no meio da atualização ele está pela metade.</summary>
    public static void Conferir(IEnumerable<string> ids)
    {
        var l = ids.ToList();
        fila.Add(() =>
        {
            foreach (var id in l)
                if (icones.TryGetValue(id, out var g) && Marca(g.app) is { } m && m != g.marca && esperando.Add(id)) Trocar(id, m);
        });
    }
    static async void Trocar(string id, string vista)
    {
        await Task.Delay(8000);
        fila.Add(() =>
        {
            var g = icones[id]; var m = Marca(g.app); if (m != null && m != vista) { Trocar(id, m); return; }
            esperando.Remove(id); if (m == null) return; // sumiu no meio da troca: a próxima conferência vê
            icones[id] = (Desenho(g.app), m, g.app); Trocas++; App.Ui(() => App.Gota?.IconeMudou(id));
        });
    }

    /// <summary>Alguns apps entregam um ícone todo transparente: vale como não ter.</summary>
    static BitmapSource Cheio(BitmapSource b)
    {
        if (b == null) return null;
        var p = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(p, b.PixelWidth * 4, 0);
        for (int i = 3; i < p.Length; i += 4) if (p[i] > 24) return b;
        return null;
    }
    static BitmapSource Inicial(string nome)
    {
        var dv = new System.Windows.Media.DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRoundedRectangle(T.Tinta(Primitivo.Grafite), null, new(6, 6, 84, 84), 20, 20);
            var t = new System.Windows.Media.FormattedText(nome[..1].ToUpper(), System.Globalization.CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, new("Segoe UI Semibold"), 48, System.Windows.Media.Brushes.White, 1);
            dc.DrawText(t, new(48 - t.Width / 2, 48 - t.Height / 2));
        }
        var b = new System.Windows.Media.Imaging.RenderTargetBitmap(96, 96, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); b.Render(dv); b.Freeze();
        return b;
    }

    // ---------- As opções que o Windows dá para o app ----------
    // Fio próprio: a fila dos ícones pode estar cheia, e algumas opções seguram o fio com uma pergunta.
    static void Sta(string oque, Action a) { var t = new Thread(() => App.Tentar(oque, a)) { IsBackground = true, Name = "opcoes" }; t.SetApartmentState(ApartmentState.STA); t.Start(); }
    static IEnumerable<(string nome, dynamic v)> Verbos(AppRef a)
    {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), it = sh.NameSpace("shell:AppsFolder").ParseName(a.Id); if (it == null) yield break;
        foreach (var v in it.Verbs()) if (((string)v.Name)?.Replace("&", "") is { Length: > 0 } n) yield return (n, v);
    }
    /// <summary>Abrir e fixar na barra são nossos. Desinstalar vai por último, longe do clique apressado.</summary>
    public static List<string> Opcoes(AppRef a) => [.. Verbos(a).Select(x => x.nome).Where(n => n is not ("Abrir" or "Open") && !n.Contains("barra de tarefas") && !n.Contains("taskbar")).Distinct().OrderBy(n => n is "Desinstalar" or "Uninstall")];
    public static void Opcoes(AppRef a, Action<List<string>> usar) => Sta("opções de " + a.Nome, () => { List<string> l = []; App.Tentar("opções", () => l = Opcoes(a)); App.Ui(() => usar(l)); });
    public static void Fazer(AppRef a, string nome) => Sta(nome + " " + a.Nome, () => Ja(a, nome));
    public static void Ja(AppRef a, string nome)
    {
        lido = default; // desinstalou: a próxima abertura lê os apps de novo
        foreach (var (n, v) in Verbos(a)) if (n == nome) { v.DoIt(); Thread.CurrentThread.Join(5000); return; } // o Windows termina o serviço neste fio
    }

    public static void Abrir(AppRef a)
    {
        Config.Atual.Usos[a.Id] = Config.Atual.Usos.GetValueOrDefault(a.Id) + 1;
        App.Tentar("abrir " + a.Nome, () => Process.Start(Tipos.DeLoja(a.Id) ? new ProcessStartInfo(a.Id) { UseShellExecute = true } : Path.IsPathRooted(a.Id)
            ? new ProcessStartInfo(a.Id) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(a.Exe) }
            : new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\" + a.Id))?.Dispose());
    }
}
