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
            case "--aviso": return Retratos.Aviso(args[1], args[2]);
            case "--proprios": return Retratos.Proprios(args[1], args[2..]);
            case "--icones": return Retratos.Folha(args[1]);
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

        Bandeja.Ligar(); Montar(); Clima.Mudou += Escrita.Reler; _ = Clima.Buscar(); Relogio(600, () => _ = Clima.Buscar());
        Relogio(20, () => { if (Papel.Semente != semente) Pintar(); }); // meia-noite: nasce outro desenho
        Catalogo.Atualizar(() => { Config.Salvar(); Gota?.Atualizar(); });
        Relogio(1, () => { Gota?.Vigiar(); }); Atualizacao.Ligar();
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
        if (Config.Atual.TrocarPapel && Config.Atual.EsconderIcones) { Mar.Calmo = Config.Atual.TintaCalma; Mar.Abrir(s, t.Modo); Escrita.Ligar(); } else { Escrita.Desligar(); Mar.Fechar(); }
        if (!Config.Atual.TrocarPapel) { Task.Run(() => Tentar("papel", () => Sistema.PorPapel(null, () => !saindo && !Config.Atual.TrocarPapel))); return; }
        Task.Run(() => Tentar("papel", () => { var arq = Papel.Arquivo(t, s, w, h); Sistema.PorPapel(arq, () => !saindo && Config.Atual.TrocarPapel && T.Atual == t); }));
    }
    public static void OutroDesenho() { Config.Atual.Desenho++; Config.Salvar(); Pintar(); }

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
        if (id == Config.Atual.Tema) return;
        Config.Atual.Tema = id; Remontar();
    }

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

/// <summary>Fotografa tudo fora do monitor, sem tocar em nada do Windows. Só para desenvolvimento.</summary>
static class Retratos
{
    static App Base(string tema)
    {
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(new Uri("/Nanquim;component/Estilos.xaml", UriKind.Relative)));
        T.Retrato = true; Config.Atual.Tema = tema; T.Atual = Tema.Por(tema); T.AplicarRecursos(app.Resources);
        app.DispatcherUnhandledException += (_, e) => { Registro.Erro("retrato", e.Exception); e.Handled = true; };
        return app;
    }
    static void Depois(double s, Action a) { DispatcherTimer t = null; t = App.Relogio(s, () => { t.Stop(); try { a(); } catch (Exception e) { Registro.Erro("retrato", e); Application.Current.Shutdown(); } }); }
    static IEnumerable<DependencyObject> Dentro(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var f = VisualTreeHelper.GetChild(o, i); yield return f; foreach (var n in Dentro(f)) yield return n; } }

    public static int Rodar(string pasta, string tema, string letra)
    {
        var app = Base(tema); const int w = 1920, h = 1080; int semente = int.TryParse(Environment.GetEnvironmentVariable("NANQUIM_SEMENTE"), out var x) ? x : Papel.Semente;
        void Fotos()
        {
            var f = new Fluido(w, h); f.Modo = Fluido.Modos.De(T.Atual.Modo); f.Pronto(semente); f.ComLetras = 1;
            f.Letras(Escrita.Mascara(new(DateTime.Today.AddHours(14).AddMinutes(27), letra, [.. Escrita.Escritos.Select(e => e.id)], "27° em Brasília, parcialmente nublado", "Clair de Lune\nClaude Debussy", "Comprar tinta e papel de arroz", [12, 48, 71]), w, h, f.Lado));
            var g = App.Gota = new Gota { Left = -6000 }; var cr = Stopwatch.StartNew(); g.Show(); g.Left = -6000;
            var pulso = Stopwatch.StartNew(); long pior = 0; double topo = 0; App.Relogio(.015, () => { if (g.Fase == Gota.Estado.Doca) topo = Math.Max(topo, g.Topo); pior = Math.Max(pior, pulso.ElapsedMilliseconds); pulso.Restart(); });
            void Foto(string nome)
            {
                var p0 = pior; var v = Mar.Vidro; v.X = w / 2; v.Y = (float)(h - 6 - v.My); f.Lente = v;
                var dv = new DrawingVisual(); var gb = new System.Windows.Media.Imaging.RenderTargetBitmap((int)g.ActualWidth, (int)g.ActualHeight, 96, 96, PixelFormats.Pbgra32); gb.Render(g);
                using (var dc = dv.RenderOpen()) { dc.DrawImage(Papel.Imagem(f, w, h), new(0, 0, w, h)); dc.DrawImage(gb, new(w / 2 - g.ActualWidth / 2, h - g.ActualHeight, g.ActualWidth, g.ActualHeight)); }
                var b = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(dv); Papel.Salvar(b, Path.Combine(pasta, $"{tema}-{nome}.png")); pior = p0; pulso.Restart(); // a foto não conta como parada
            }
            // Gira a roda em cada lista à vista e confere, depois da animação, se ela ficou onde parou.
            void Rolagem(string onde)
            {
                foreach (var x in Dentro(g).OfType<Rolo>().Where(x => x.IsVisible).ToList())
                {
                    if (x.ScrollableHeight < 60) { Registro.Nota($"rolagem {onde}: cabe inteira, nada a rolar"); continue; }
                    for (int i = 0; i < 3; i++) x.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.MouseWheelEvent });
                    Depois(.8, () => Registro.Nota($"rolagem {onde}: parou em {x.VerticalOffset:0} de {x.ScrollableHeight:0}, {(x.VerticalOffset > 50 ? "ok" : "VOLTOU AO TOPO")}"));
                }
            }
            void Sobre(bool sim) { foreach (var e in Dentro(g).OfType<UIElement>().ToList()) e.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = sim ? UIElement.MouseEnterEvent : UIElement.MouseLeaveEvent }); }
            Depois(2.5, () => { Foto("1-repouso"); pior = 0; g.Mostrar(Gota.Estado.Doca);
            Depois(.09, () => { Foto("2a-escorrendo");
            Depois(1.6, () => { Registro.Nota($"{tema}: abrir a doca {pior} ms"); pior = 0; g.Destacar(3);
            Depois(1.0, () => { Foto("2-doca"); Registro.Nota($"{tema}: doca chega a {topo:0.0} de {T.BarraReserva}, {(topo > 40 && topo <= T.BarraReserva ? "ok" : "FALHA, cobre a janela")}"); Registro.Nota($"{tema}: arrastar {g.ProvaDeArrasto(() => { g.UpdateLayout(); Foto("2b-arrastando"); })}"); g.Destacar(-1); g.Abrir("apps");
            Depois(.12, () => { Foto("3a-crescendo");
            Depois(1.8, () => { Registro.Nota($"{tema}: abrir apps {pior} ms"); Foto("3-apps"); Rolagem("apps"); pior = 0; Depois(1, () => { Dentro(g).OfType<System.Windows.Controls.TextBox>().First().Text = "co"; g.Abrir("agora");
            Depois(2.0, () => { Registro.Nota($"{tema}: abrir agora {pior} ms"); Foto("4-agora"); Rolagem("agora"); pior = 0; Depois(1, () => { Atualizacao.Fingir(); g.Abrir("ajustes");
            Depois(3.0, () => { Foto("5-ajustes");
                Rolagem("ajustes");
                Registro.Nota($"{tema}: abrir ajustes {pior} ms"); Sobre(true);
            Depois(1.2, () => { Sobre(false); g.Recolher();
            Depois(1.5, () => { Registro.Nota($"{tema}: roteiro completo, memória {Process.GetCurrentProcess().PrivateMemorySize64 >> 20} MB"); app.Shutdown(); }); }); }); }); }); }); }); }); }); }); }); });
        }
        bool foi = false; app.Startup += (_, _) => Catalogo.Atualizar(() => { if (!foi) { foi = true; Fotos(); } });
        app.Run(); return 0;
    }

    /// <summary>O aviso de atualização com notas de exemplo.</summary>
    public static int Aviso(string arq, string tema)
    {
        var app = Base(tema);
        app.Startup += (_, _) =>
        {
            var (novo, consertos) = Versao.Notas("## Novidades\n- O Nanquim avisa quando sai uma versão nova, com o que mudou e o que foi corrigido\n- Botão direito nos apps escondidos abre o **menu de cada app**\n## Correções\n- A rolagem das listas não volta mais para o topo\n- Uso de memória cerca de 40% menor");
            var j = new AvisoVersao(new(new(Atualizacao.Minha.Major, Atualizacao.Minha.Minor + 1, 0), novo, consertos, "", "", 1)) { Left = -6000, Top = 0 }; j.Show();
            Depois(2, () => { var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)j.ActualWidth, (int)j.ActualHeight, 96, 96, PixelFormats.Pbgra32); b.Render(j); Papel.Salvar(b, arq); app.Shutdown(); });
        };
        app.Run(); return 0;
    }

    /// <summary>Como ficam na barra os apps feitos em Electron: os instalados com o logo no arquivo e os exes dados.</summary>
    public static int Proprios(string arq, string[] exes)
    {
        var app = Base("noite");
        app.Startup += (_, _) => Catalogo.Atualizar(() =>
        {
            Janelas.Listar(); var dv = new DrawingVisual(); int falta;
            var l = exes.Select(e => new AppRef(Catalogo.NomeDoExe(e), e, e)).Concat(Catalogo.Apps.Where(a => a.Exe != null && File.Exists(a.Exe) && W.Icone(a.Exe, 256) is { } b && Proprio.EhLogo(b))).ToList(); falta = l.Count;
            var im = new System.Windows.Media.Imaging.BitmapSource[l.Count];
            for (int i = 0; i < l.Count; i++)
            {
                int k = i; Catalogo.Icone(l[k], b =>
                {
                    im[k] = b; Console.WriteLine($"{l[k].Nome}: {(Proprio.EhLogo(b) ? "FALHA, logo do Electron" : "ok")}"); if (--falta > 0) return;
                    using (var dc = dv.RenderOpen()) { dc.DrawRectangle(T.Tinta(Primitivo.Carvao), null, new(0, 0, 110 * l.Count, 110)); for (int j = 0; j < l.Count; j++) dc.DrawImage(im[j], new(110 * j + 10, 10, 90, 90)); }
                    var o = new System.Windows.Media.Imaging.RenderTargetBitmap(110 * l.Count, 110, 96, 96, PixelFormats.Pbgra32); o.Render(dv); Papel.Salvar(o, arq); app.Shutdown();
                });
            }
        });
        app.Run(); return 0;
    }

    /// <summary>Folha com os ícones: original, recortado e em preto e branco.</summary>
    public static int Folha(string arq)
    {
        var app = Base("noite");
        app.Startup += (_, _) => Catalogo.Atualizar(() => Task.Run(() =>
        {
            var t = new Thread(() =>
            {
                var l = (Config.Atual.Fixados ?? []).Concat(Catalogo.Apps.Where((_, i) => i % 5 == 0)).DistinctBy(a => a.Id).Take(48).ToList(); var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(T.Tinta(Primitivo.Carvao), null, new(0, 0, 24 * 60, 2 * 200));
                    for (int i = 0; i < l.Count; i++)
                    {
                        var b = W.Icone(l[i].Id == l[i].Exe ? l[i].Exe : @"shell:AppsFolder\" + l[i].Id, 256); if (b == null) continue;
                        var r = Icones.Recortar(b); double x = i % 24 * 60 + 8, y = i / 24 * 200 + 12; int k = 0;
                        foreach (var m in new[] { b, r, Icones.Cinza(r) }) { var im = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality); dc.DrawImage(m, new(x, y + 60 * k++, 44, 44)); }
                    }
                }
                var o = new System.Windows.Media.Imaging.RenderTargetBitmap(24 * 60, 400, 96, 96, PixelFormats.Pbgra32); o.Render(dv); Papel.Salvar(o, arq); App.Ui(app.Shutdown);
            }); t.SetApartmentState(ApartmentState.STA); t.Start();
        }));
        app.Run(); return 0;
    }

    /// <summary>Lista os ícones que os apps entregaram; com um nome, abre o menu daquele app perto do meio da tela.</summary>
    public static int Bandejas(string nome)
    {
        Bandeja.Ligar(); Thread.Sleep(3500);
        foreach (var e in Bandeja.Abertos())
        {
            Console.WriteLine($"{(e.Icone == null ? "sem menu" : "menu v" + e.Icone.Versao)}\t{e.App.Nome}\t{e.Icone?.Dica.Length ?? 0} letras de dica");
            if (nome == null || e.Icone == null || nome != "todos" && !e.App.Nome.Contains(nome, StringComparison.OrdinalIgnoreCase)) continue;
            // Abre o menu, conta as janelas que surgiram e fecha tirando o foco, sem clicar em nada.
            HashSet<IntPtr> Vistas() { var v = new HashSet<IntPtr>(); W.EnumWindows((h, _) => { if (W.IsWindowVisible(h) && W.GetWindowRect(h, out var r) && r.W > 40 && r.H > 30) v.Add(h); return true; }, IntPtr.Zero); return v; }
            var antes = Vistas(); bool foi = Bandeja.Menu(e.Icone, 900, 500); Thread.Sleep(1100);
            Console.WriteLine($"  aceito={foi} novas: " + string.Join(" ", Vistas().Except(antes).Select(h => { W.GetWindowRect(h, out var r); return $"[{W.Classe(h)} {r.L},{r.T},{r.R},{r.B}]"; }))); Console.Out.Flush(); Thread.Sleep(600);
            W.PostMessage(e.Icone.Dono, 0x1F, 0, 0); W.SetForegroundWindow(W.FindWindow("Progman", null)); Thread.Sleep(500);
        }
        Bandeja.Desligar(); return 0;
    }

    /// <summary>A janela da tinta de verdade, fora do monitor, por alguns segundos: confere que abre, desenha e fecha.</summary>
    public static int Tinta(string seg)
    {
        App.Teste = true; Mar.Abrir(Papel.Semente, 0, -4000); Thread.Sleep(1000);
        double s = double.Parse(seg); for (int i = 0; i < s * 10; i++) { if (i > 130) Mar.Pingar(300 + (i - 130) * 20, 500); Thread.Sleep(100); }
        var eu = Process.GetCurrentProcess(); Registro.Nota($"tinta sozinha: aberta={Mar.Aberto}, CPU {eu.TotalProcessorTime.TotalSeconds / (s + 1) / Environment.ProcessorCount * 100:0.00}%, {eu.PrivateMemorySize64 >> 20} MB"); Mar.Fechar(); return 0;
    }
}

static class Autoteste
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool AttachConsole(int p);
    public static int Rodar()
    {
        AttachConsole(-1);
        int falhas = 0;
        void Ok(bool b, string s) { Console.WriteLine((b ? "ok    " : "FALHA ") + s); if (!b) falhas++; }
        foreach (var t in Tema.Todos)
        {
            foreach (var (n, a, b) in new[] { ("texto", t.Texto, t.Solido), ("texto suave", t.TextoSuave, t.Solido), ("destaque", t.SobreDestaque, t.Destaque) })
                Ok(T.Contraste(a, b) >= 4.5, $"{t.Id}: contraste {n} {T.Contraste(a, b):0.0}");
        }
        var q = new DateTime(2026, 12, 23, 10, 0, 0);
        foreach (var (antes, certo) in new (TimeSpan, string)[] { (TimeSpan.FromSeconds(5), "agora"), (TimeSpan.FromMinutes(12), "há 12 min"), (TimeSpan.FromHours(3), "há 3 h"), (TimeSpan.FromHours(11), "ontem"), (TimeSpan.FromMinutes(-1), "agora") })
            Ok(Avisos.Faz(q - antes, q) == certo, $"aviso de {antes}: {Avisos.Faz(q - antes, q)}");
        foreach (var i in new[] { 1, 2, 77, Papel.Semente }) { using var f = new Fluido(320, 180); f.Semear(i); Ok(Mar.LadoDe(i) == f.Lado, $"semente {i}: letras do lado certo da tinta"); }
        Ok(Bandeja.Pacote(@"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.26.1.0_x64__cv1g1gvanyjgm\WhatsApp.exe") == "5319275A.WhatsAppDesktop_cv1g1gvanyjgm", "bandeja reconhece app da loja");
        Ok(string.Equals(Bandeja.Caminho(@"{F38BF404-1D43-42F2-9305-67DE0B28FC23}\explorer.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), StringComparison.OrdinalIgnoreCase), "bandeja traduz a pasta do registro");
        Console.WriteLine("ok    na bandeja agora: " + string.Join(", ", Bandeja.Abertos().Select(a => a.App.Nome)));
        Ok(System.Runtime.InteropServices.Marshal.SizeOf<W.INPUT>() == 40, "INPUT tem 40 bytes");
        Ok(System.Runtime.InteropServices.Marshal.SizeOf<W.THUMB>() == 45, "THUMB tem 45 bytes");
        Ok(Catalogo.Onde([9, 65, 0, 66, 0], "AB") == 1 && Catalogo.Onde([], "AB") < 0, "acha app fixado em posição ímpar da lista");
        Ok(Apps.Nota("Visual Studio Code", "code") > Apps.Nota("Barcode", "code"), "busca: começo de palavra vence meio");
        Ok(Apps.Nota("Configurações", "configuracoes") > 0, "busca ignora acento");
        Ok(Apps.Nota("Brave", "xyz") == 0, "busca não inventa resultado");
        Ok(string.Join("", Gota.Juntar(["a", "b", "c", "d", "janela:9"], ["c", "a", "e"])) == "cdabe", "ordem da barra: app fechado guarda o lugar");
        Ok(string.Join(" ", Proprio.Ordem([("img/logo.png", 900), ("a/icon.png", 900), ("foto.png", 900), ("icon.ico", 900), ("tray-icon.png", 100)])) == "icon.ico a/icon.png img/logo.png", "ícone próprio: escolhe o arquivo certo");
        Ok(Proprio.Projeto(@"C:\P\Nyx\node_modules\electron\dist\electron.exe") == @"C:\P\Nyx" && Proprio.Projeto(@"C:\P\Nyx.exe") == null, "ícone próprio: acha o projeto");
        Ok(Situacao.Atencao(60, 20, [("C:", 30)], [("SSD", 0)], false, 3).Count == 0 && Situacao.Atencao(95, 95, [("C:", 5)], [("SSD", 2)], true, 20).Count == 5, "situação do PC: calada quando está tudo bem, avisa cada problema");
        const string Pub = "{\"tag_name\":\"v9.1.0\",\"body\":\"- solto\\r\\n## Correções\\r\\n- **um** [bug](http://x)\",\"assets\":[{\"name\":\"N.exe\",\"size\":5,\"digest\":\"sha256:AB\",\"browser_download_url\":\"" + Atualizacao.Repo + "/releases/download/v9.1.0/N.exe\"}]}";
        var ver = Versao.Ler(Pub);
        Ok(ver is { Bytes: 5, Sha: "AB" } && ver.Numero > Atualizacao.Minha && ver.Novo is ["solto"] && ver.Consertos is ["um bug"], "atualização: lê versão, novidades e correções");
        Ok(Versao.Ler(Pub.Replace("sha256:AB", "")) == null && Versao.Ler(Pub.Replace("/Gustav4k/", "/outro/")) == null, "atualização: recusa instalador sem impressão digital ou de outro lugar");
        Console.WriteLine(falhas == 0 ? "tudo certo" : falhas + " falha(s)");
        return falhas;
    }
}
