using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace Nanquim;

class App : Application
{
    public static bool Teste;
    public static Gota Gota;
    static HwndSource central;
    static W.EventoProc aoEvento;
    static readonly List<IntPtr> ganchos = [];
    static uint msgShell, msgExplorer;
    static bool saindo;
    public static bool AtalhoLivre;

    [STAThread]
    static int Main(string[] args)
    {
        Teste = Environment.GetEnvironmentVariable("NANQUIM_TESTE") != null;
        Config.Carregar();
        switch (args.FirstOrDefault())
        {
            case "--vigia": return Vigia(int.Parse(args[1]));
            case "--restaurar": Sistema.Restaurar(); return 0;
            case "--sair": W.PostMessage(W.FindWindow(null, "NanquimCentral"), 0x312, 2, 0); return 0; // o instalador usa
            case "--autoteste": return Autoteste.Rodar();
            case "--icone": Marca.GerarIcone(args[1]); return 0;
            case "--retratos": return Retratos.Rodar(args[1], args[2], args.ElementAtOrDefault(3) ?? "bloco");
            case "--bandeja": return Retratos.Bandejas(args.ElementAtOrDefault(1));
            case "--aviso": return Retratos.Aviso(args[1], args[2], int.Parse(args.ElementAtOrDefault(3) ?? "0"));
            case "--proprios": return Retratos.Proprios(args[1], args[2..]);
            case "--tipos": return Retratos.Categorias();
            case "--opcoes": return Retratos.Opcoes(args[1], args.ElementAtOrDefault(2));
            case "--icones": return Retratos.Folha(args[1]);
            case "--gif": return Retratos.Gif(args[1]);
            case "--mar": return Retratos.Tinta(args[1]);
        }
        using var unico = new Mutex(true, "Nanquim.Unico", out var primeiro);
        if (!primeiro) return 0;
        // Outro processo espera este terminar e devolve o Windows ao normal, mesmo se este travar ou for encerrado.
        Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--vigia " + Environment.ProcessId) { UseShellExecute = false, CreateNoWindow = true })?.Dispose();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { Registro.Erro("fatal", (Exception)e.ExceptionObject); };
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, e) => { Registro.Erro("tela", e.Exception); e.Handled = true; };
        app.Resources.MergedDictionaries.Add((ResourceDictionary)LoadComponent(new Uri("/Nanquim;component/Estilos.xaml", UriKind.Relative)));
        app.Startup += (_, _) => Iniciar();
        app.SessionEnding += (_, _) => Desfazer();
        app.Run();
        Desfazer();
        return 0;
    }

    static int Vigia(int pid)
    {
        try { using var p = Process.GetProcessById(pid); p.WaitForExit(); }
        catch (ArgumentException) { }
        // Se outro Nanquim já abriu (reinício), quem cuida agora é o vigia dele.
        Thread.Sleep(1500);
        using var m = new Mutex(false, "Nanquim.Unico");
        bool livre; try { livre = m.WaitOne(0); } catch (AbandonedMutexException) { livre = true; }
        if (livre) { Sistema.Restaurar(); m.ReleaseMutex(); }
        return 0;
    }

    public static void Ui(Action a) => Current?.Dispatcher.BeginInvoke(a);
    public static void Tentar(string oque, Action a) { try { a(); } catch (Exception e) { Registro.Erro(oque, e); } }

    public static DispatcherTimer Relogio(double seg, Action a)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seg) };
        t.Tick += (_, _) => Tentar("relógio", a);
        t.Start();
        return t;
    }

    static void Iniciar()
    {
        T.Dpi = W.GetDpiForSystem() / 96.0;
        // Só a tinta usa a placa. Janela transparente do WPF volta para a memória comum de qualquer jeito, e o driver cobrava uns 120 MB pela viagem.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        Sistema.Guardar();
        central = new HwndSource(new HwndSourceParameters("NanquimCentral") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 1, Height = 1 });
        central.AddHook(Mensagem);
        msgShell = W.RegisterWindowMessage("SHELLHOOK");
        msgExplorer = W.RegisterWindowMessage("TaskbarCreated"); barra = Sistema.BarraNativa;
        W.RegisterShellHookWindow(central.Handle);
        AtalhoLivre = W.RegisterHotKey(central.Handle, 1, 0x1 | 0x4000, 0x20); // Alt+Espaço
        W.RegisterHotKey(central.Handle, 2, 0x1 | 0x2 | 0x4000, 0x51);           // Ctrl+Alt+Q: saída de emergência
        aoEvento = Evento;
        foreach (var (a, b) in new (uint, uint)[] { (3, 3), (0x16, 0x17), (0x8017, 0x8018) })
            ganchos.Add(W.SetWinEventHook(a, b, IntPtr.Zero, aoEvento, 0, 0, 0x2));

        if (Config.Atual.TemaAuto) Config.Atual.Tema = Config.Atual.TemaDaHora(DateTime.Now.Hour);
        Bandeja.Ligar(); Montar(); Clima.Mudou += Escrita.Reler; _ = Clima.Buscar(); Relogio(60, () => _ = Clima.Buscar()); // só vai à internet se a última previsão tiver 20 minutos ou tiver falhado
        Relogio(20, () => { TemaDoDia(); if (Papel.Semente != semente) Pintar(); Gota?.ConferirIcones(); }); // meia-noite: nasce outro desenho
        Catalogo.Atualizar(() => { Config.Salvar(); Gota?.Atualizar(); });
        Relogio(1, () => { Gota?.Vigiar(); }); Compativel.Conferir(); Atualizacao.Ligar();
        if (Teste)
        {
            var eu = Process.GetCurrentProcess(); double antes = 0; Relogio(3, () => { eu.Refresh(); double c = eu.TotalProcessorTime.TotalSeconds; Registro.Nota($"processador {(c - antes) / 3 / Environment.ProcessorCount * 100:0.0}%"); antes = c; });
            var pulso = Stopwatch.StartNew(); // acusa a interface travada
            Relogio(.05, () => { if (pulso.ElapsedMilliseconds > 400) Registro.Nota($"interface parada por {pulso.ElapsedMilliseconds} ms"); pulso.Restart(); });
        }
        if (Teste && Environment.GetEnvironmentVariable("NANQUIM_MEMORIA") != null)
        {
            var qual = Environment.GetEnvironmentVariable("NANQUIM_MEMORIA"); string[] pags = ["apps", "agora", "ajustes"];
            if (qual == "tipos") Memoria.Ligar(); if (qual == "quadros") Memoria.Quadros();
            int n = 0;
            // "vezes": abre as páginas sem parar; a memória tem de estacionar.
            if (qual == "vezes") Relogio(.7, () => { if (n % 12 == 0) Memoria.Anotar($"depois de {n} aberturas"); Gota.Abrir(pags[n++ % 3]); });
            else Relogio(2.5, () => { Memoria.Anotar(n switch { < 3 => "ao abrir", < 6 => "usando", _ => "parado" }); if (n is >= 2 and < 5) Gota.Abrir(pags[n - 2]); if (n == 5) Gota.Recolher(); n++; });
        }
        if (Teste && double.TryParse(Environment.GetEnvironmentVariable("NANQUIM_TESTE"), out var s) && s > 0) Relogio(s, Sair);
    }

    static int semente; static IntPtr barra;
    /// <summary>Põe a tinta do dia na tela e, em segundo plano, a imagem dela no papel de parede do Windows.</summary>
    static void Pintar()
    {
        semente = Papel.Semente; var t = T.Atual; int s = semente, w = W.GetSystemMetrics(0), h = W.GetSystemMetrics(1);
        // Com os ícones à vista a tinta os cobriria: fica só a imagem.
        if (Config.Atual.TrocarPapel && Config.Atual.EsconderIcones) { Mar.Genio = Config.Atual.Genio; Mar.Pincel = Config.Atual.Pincel; Mar.Abrir(s, t.Modo); Escrita.Ligar(); } else { Escrita.Desligar(); Mar.Fechar(); }
        if (!Config.Atual.TrocarPapel) { Task.Run(() => Tentar("papel", () => Sistema.PorPapel(null, () => !saindo && !Config.Atual.TrocarPapel))); return; }
        Task.Run(() => Tentar("papel", () => { var arq = Papel.Arquivo(t, s, w, h); Sistema.PorPapel(arq, () => !saindo && Config.Atual.TrocarPapel && T.Atual == t); }));
    }
    public static void Redesenhar() { Config.Salvar(); if (Papel.Semente != semente) Pintar(); }

    /// <summary>Monta a gota do zero com o tema atual. A tinta não recomeça: passa de uma matéria para a outra.</summary>
    static void Montar()
    {
        var r = Stopwatch.StartNew(); var tempos = ""; void Passo(string n) { tempos += $" {n} {r.ElapsedMilliseconds}"; r.Restart(); }
        T.Atual = Tema.Por(Config.Atual.Tema); T.AplicarRecursos(Current.Resources); Mar.Modo = T.Atual.Modo;
        var pagina = Gota?.PaginaAberta; Gota?.Close(); Passo("fechar");
        Pintar(); Passo("tinta");
        Sistema.AnimacaoNativa(Config.Atual.Efeito == "windows"); Passo("animação");
        Sistema.MostrarBarraNativa(false);
        Sistema.MostrarIcones(!Config.Atual.EsconderIcones);
        Sistema.PintarBordas(Config.Atual.Bordas ? T.Atual : null); Passo("bordas");
        Gota = new Gota(); Passo("gota"); Gota.Show(); Passo("mostrar");
        Sistema.ReservarRodape(central.Handle, (int)(T.BarraReserva * T.Dpi));
        Passo("rodapé"); if (pagina != null) Gota.Abrir(pagina); Passo("página"); if (Teste) Registro.Nota("montar, ms:" + tempos);
    }

    public static void TrocarTema(string id)
    {
        var c = Config.Atual; if (Tema.Por(id).Claro) c.TemaClaro = id; else c.TemaEscuro = id;
        if (id != c.TemaDaHora(DateTime.Now.Hour)) c.TemaAuto = false; // escolher à mão um tema da outra metade do dia vence o relógio
        if (id != c.Tema) { c.Tema = id; Remontar(); } else Config.Salvar();
    }
    public static void TemaDoDia() { var c = Config.Atual; if (c.TemaAuto && c.TemaDaHora(DateTime.Now.Hour) is var id && id != c.Tema) TrocarTema(id); }

    /// <summary>Remonta depois que o clique em curso terminar.</summary>
    public static void Remontar() => Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { Config.Salvar(); Tentar("remontar", Montar); });

    static bool despedida;
    public static void Sair()
    {
        if (saindo || despedida) return;
        despedida = true;
        Gota?.Descer(); Escrita.Desligar();
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) }; t.Tick += (_, _) => { t.Stop(); Current.Shutdown(); }; t.Start();
    }

    static void Desfazer()
    {
        if (saindo) return;
        saindo = true;
        Tentar("salvar", Config.Salvar); Tentar("tinta", Mar.Fechar); Bandeja.Desligar();
        foreach (var g in ganchos) W.UnhookWinEvent(g);
        if (ganchoFrente != IntPtr.Zero) W.UnhookWinEvent(ganchoFrente);
        Sistema.LiberarRodape();
        Tentar("restaurar", Sistema.Restaurar);
    }

    // Só a janela da frente é acompanhada: ouvir o movimento de todas custaria caro.
    static IntPtr ganchoFrente;
    static void Acompanhar(IntPtr h)
    {
        if (ganchoFrente != IntPtr.Zero) W.UnhookWinEvent(ganchoFrente);
        uint th = W.GetWindowThreadProcessId(h, out var pid);
        ganchoFrente = pid == 0 || pid == Environment.ProcessId ? IntPtr.Zero : W.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, aoEvento, pid, th, 0x2);
    }

    static void Evento(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint th, uint time) => Tentar("evento", () =>
    {
        if (obj != 0 || child != 0 || saindo) return;
        switch (ev)
        {
            case 0x800B: Gota?.Moveu(h); break;
            case 3: Acompanhar(h); Sistema.BordaFrente(h); Gota?.Vigiar(); Gota?.Agendar(); break;
            case 0x16: if (Janelas.EhApp(h) && Gota?.Alvo(h) is { } r) Sopro.Tocar(h, r, false, Config.Atual.Efeito, () => Gota?.Engolir(h)); Gota?.Agendar(); break;
            default: Gota?.Agendar(); break;
        }
    });

    static IntPtr Mensagem(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok)
    {
        if (m == msgShell)
        {
            int c = (int)w;
            if (c == 0x8006) Gota?.Piscar(l);
            if (c is 1 or 2 or 4 or 6 or 0x8004 or 0x8006) Gota?.Agendar();
        }
        else if (m == msgExplorer) // o Explorer reiniciou: recomeça para prender tudo na barra nova
        {
            // A nossa bandeja manda este mesmo aviso, e o Windows também ao mudar a escala. Só vale se a barra dele for outra.
            if (Sistema.BarraNativa == barra) return IntPtr.Zero;
            Registro.Nota("Explorer reiniciou");
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & start \"\" \"{Environment.ProcessPath}\"") { CreateNoWindow = true, UseShellExecute = false })?.Dispose();
            Sair();
        }
        else if (m == 0x312) { if ((int)w == 1) Gota?.Alternar("apps"); else Sair(); }
        else if (m == 0x7E) Ui(() => { Montar(); }); // mudou a resolução
        return IntPtr.Zero;
    }
}
