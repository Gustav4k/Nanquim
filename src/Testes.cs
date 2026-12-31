using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace Nanquim;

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
            Depois(1.8, () => { Registro.Nota($"{tema}: abrir apps {pior} ms"); Foto("3-apps"); Rolagem("apps"); pior = 0; Depois(1, () => { Dentro(g).OfType<Peca>().First(p => System.Windows.Automation.AutomationProperties.GetName(p).StartsWith("Jogos".Tr() + ",")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Depois(1.2, () => { Foto("3b-jogos"); Dentro(g).OfType<System.Windows.Controls.TextBox>().First().Text = "co"; g.Abrir("agora");
            Depois(2.0, () => { Registro.Nota($"{tema}: abrir agora {pior} ms"); Foto("4-agora"); Rolagem("agora"); pior = 0; Depois(1, () => { Atualizacao.Fingir(); g.Abrir("ajustes");
            Depois(3.0, () => { Foto("5-ajustes");
                Rolagem("ajustes");
                Registro.Nota($"{tema}: abrir ajustes {pior} ms"); Sobre(true);
            Depois(1.2, () => { Foto("5b-ajustes"); Sobre(false); Dentro(g).OfType<Peca>().First(p => System.Windows.Automation.AutomationProperties.GetName(p) == "Idioma".Tr()).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Depois(1.0, () => { Foto("5c-idioma"); g.Recolher();
            Depois(1.5, () => { Registro.Nota($"{tema}: roteiro completo, memória {Process.GetCurrentProcess().PrivateMemorySize64 >> 20} MB"); app.Shutdown(); }); }); }); }); }); }); }); }); }); }); }); }); }); });
        }
        bool foi = false; app.Startup += (_, _) => Catalogo.Atualizar(() => { if (!foi) { foi = true; Fotos(); } });
        app.Run(); return 0;
    }

    /// <summary>O aviso de atualização com notas de exemplo ou, com uma build, o de Windows não testado.</summary>
    public static int Aviso(string arq, string tema, int build)
    {
        var app = Base(tema);
        void Mostra(Balao j) { j.Left = -6000; j.Top = 0; j.Show(); Depois(2, () => { var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)j.ActualWidth, (int)j.ActualHeight, 96, 96, PixelFormats.Pbgra32); b.Render(j); Papel.Salvar(b, arq); app.Shutdown(); }); }
        app.Startup += (_, _) =>
        {
            if (build > 0) { Mostra(new AvisoWindows(build)); return; }
            var (novo, consertos) = Versao.Notas("## Novidades\n- O Nanquim avisa quando sai uma versão nova, com o que mudou e o que foi corrigido\n- Botão direito nos apps escondidos abre o **menu de cada app**\n## Correções\n- A rolagem das listas não volta mais para o topo\n- Uso de memória cerca de 40% menor");
            Mostra(new AvisoVersao(new(new(Atualizacao.Minha.Major, Atualizacao.Minha.Minor + 1, 0), novo, consertos, "", "", 1)));
        };
        app.Run(); return 0;
    }

    /// <summary>Em que aba cada app instalado cai.</summary>
    public static int Categorias()
    {
        Autoteste.Console_(); var app = Base("noite");
        app.Startup += (_, _) => Catalogo.Atualizar(() => { foreach (var g in Catalogo.Apps.GroupBy(Tipos.De)) Console.WriteLine($"{g.Key} ({g.Count()}): {string.Join(", ", g.Select(a => a.Nome))}\n"); app.Shutdown(); });
        app.Run(); return 0;
    }

    /// <summary>As opções do botão direito de um app, e quanto demoram. Com o nome de uma delas, faz.</summary>
    public static int Opcoes(string nome, string fazer)
    {
        Autoteste.Console_(); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); AppRef a = null;
        foreach (var it in sh.NameSpace("shell:AppsFolder").Items()) if ((string)it.Name == nome) { a = new(nome, (string)it.Path, null); break; }
        if (a == null) { Console.WriteLine("não achei " + nome); return 1; }
        var r = Stopwatch.StartNew(); var l = Catalogo.Opcoes(a); Console.WriteLine($"{nome}, {r.ElapsedMilliseconds} ms: {string.Join(" | ", l)}"); if (fazer != null) Catalogo.Ja(a, fazer); return 0;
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

    /// <summary>Quadros da tinta reagindo a um mouse que passeia, para o GIF do README. testes/gif.sh junta tudo.</summary>
    public static int Gif(string pasta)
    {
        var app = Base("noite");
        app.Startup += (_, _) =>
        {
            const int w = 1280, h = 720, fps = 20, n = 7 * fps; const double prop = (double)w / h, margem = 1 - 2 * Fluido.Fora;
            using var f = new Fluido(w, h); f.Modo = Fluido.Modos.De(0); f.Pronto(77); f.ComLetras = 1; f.Volta = .22f; f.Vento = .012f; f.Escala = .67f;
            f.Letras(Escrita.Mascara(new(DateTime.Today.AddHours(14).AddMinutes(27), "bloco", ["hora"], "", "", "", []), w, h, f.Lado));
            Point Onde(double t) { double a = Math.Tau * t / 7; return new(w * (.5 + .36 * Math.Sin(a)), h * (.5 + .3 * Math.Sin(2 * a + .4))); } // um oito: fim e começo se encontram
            var seta = Geometry.Parse("M0,0 L0,26 L6,20 L10,30 L15,28 L11,18.5 L19,18 Z"); var g = new List<Fluido.Gota>(); var antes = Onde(0);
            for (int q = -n; q < n; q++) // a primeira volta só esquenta a água, para o GIF emendar
            {
                for (int k = 0; k < 3; k++)
                {
                    var p = Onde((q + (k + 1) / 3.0) / fps); var d = p - antes; double passo = d.Length / h, vel = Math.Min(2.2, passo * 60) * .13; g.Clear();
                    if (passo > .0015) for (int i = 0; i < 2; i++) { var m = antes + d * (i + .5) / 2; g.Add(new((Fluido.Fora + m.X / w * margem) * prop, Fluido.Fora + m.Y / h * margem, d.X / d.Length * vel, d.Y / d.Length * vel, .045)); }
                    antes = p; f.Passo(1 / 60f, g);
                }
                if (q < 0) continue;
                var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawImage(Papel.Imagem(f, w, h), new(0, 0, w, h)); dc.PushTransform(new TranslateTransform(antes.X, antes.Y)); dc.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.6), seta); }
                var b = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(dv); Papel.Salvar(b, Path.Combine(pasta, $"{q:000}.png"));
            }
            app.Shutdown();
        };
        app.Run(); return 0;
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
    public static void Console_() => AttachConsole(-1);
    public static int Rodar()
    {
        AttachConsole(-1);
        int falhas = 0; Config.Atual.Idioma = "pt";
        void Ok(bool b, string s) { Console.WriteLine((b ? "ok    " : "FALHA ") + s); if (!b) falhas++; }
        foreach (var t in Tema.Todos)
        {
            foreach (var (n, a, b) in new[] { ("texto", t.Texto, t.Solido), ("texto suave", t.TextoSuave, t.Solido), ("destaque", t.SobreDestaque, t.Destaque) })
                Ok(T.Contraste(a, b) >= 4.5, $"{t.Id}: contraste {n} {T.Contraste(a, b):0.0}");
        }
        var q = new DateTime(2026, 12, 23, 10, 0, 0);
        foreach (var (antes, certo) in new (TimeSpan, string)[] { (TimeSpan.FromSeconds(5), "agora"), (TimeSpan.FromMinutes(12), "há 12 min"), (TimeSpan.FromHours(3), "há 3 h"), (TimeSpan.FromHours(11), "ontem"), (TimeSpan.FromMinutes(-1), "agora") })
            Ok(Avisos.Faz(q - antes, q) == certo, $"aviso de {antes}: {Avisos.Faz(q - antes, q)}");
        foreach (var i in new[] { 1, 2, 77, Papel.Semente, Papel.Com(77, 1), Papel.Com(77, 2), Papel.Com(77, 3) }) { using var f = new Fluido(320, 180); f.Semear(i); Ok(Mar.LadoDe(i) == f.Lado, $"semente {i}: letras do lado certo da tinta"); }
        Ok(Papel.De(" Nanquim ") == Papel.De("nanquim") && Papel.De("nanquim") != Papel.De("tinta") && Papel.De("nanquim") >= 0 && Papel.Com(Papel.Com(77, 3), 1) == (77 | 1 << 28), "palavra: dá sempre a mesma semente e não invade o traço");
        var cd = new Config { TemaClaro = "mercurio", TemaEscuro = "fumaca" }; Ok(cd.TemaDaHora(6) == "mercurio" && cd.TemaDaHora(17) == "mercurio" && cd.TemaDaHora(18) == "fumaca" && cd.TemaDaHora(5) == "fumaca", "tema acompanha o dia: claro das 6h às 18h");
        string Tp(string nome, string id, string exe = null, string empresa = null, bool motor = false) => Tipos.De(new(nome, id, exe), new HashSet<string> { @"C:\Games\X\x.exe" }, _ => empresa, _ => motor);
        Ok(Tp("Dead Cells", "steam://rungameid/588650") == "jogos" && Tp("Roblox", "ROBLOX_1!Game") == "jogos" && Tp("Minecraft Launcher", "Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft") == "jogos" && Tp("X", "x", @"C:\Games\X\x.exe") == "jogos" && Tp("Meu", "m", @"C:\M\m.exe", motor: true) == "jogos" && Tp("Steam", "s", @"C:\Program Files (x86)\Steam\steam.exe") == "jogos", "categorias: jogos");
        Ok(Tp("Calculadora", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App") == "windows" && Tp("WordCraft", "w", @"C:\Program Files\WordCraft\wordcraft.exe") == "windows" && Tp("Edge", "MSEdge", @"C:\E\msedge.exe", "Microsoft Corporation") == "windows", "categorias: Windows e criação");
        Ok(Tp("Wallpaper Engine", "steam://rungameid/431960") == "outros" && Tp("Git Bash", "Microsoft.AutoGenerated.{0}", @"C:\Program Files\Git\git-bash.exe", "The Git Development Community") == "outros" && Tp("Spotify", "SpotifyAB.SpotifyMusic!Spotify") == "outros", "categorias: utilidades");
        Ok(Tp("Zelda", @"C:\D\Zelda.lnk", @"C:\Games\Zelda\lichii.exe") == "jogos" && Tipos.Principal([("unins000.exe", 99), ("vc_redist.x64.exe", 90), ("jogo.exe", 20), ("jogo-cmd.exe", 30)]) == "jogo.exe" && Tipos.Principal([("setup.exe", 9)]) == null, "categorias: jogo fora do menu Iniciar");
        Ok(!Tipos.DeLoja("http://support.steampowered.com/") && !Tipos.DeLoja("steam://uninstall/1"), "categorias: da loja, só o endereço que abre jogo");
        Ok(Bandeja.Pacote(@"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.26.1.0_x64__cv1g1gvanyjgm\WhatsApp.exe") == "5319275A.WhatsAppDesktop_cv1g1gvanyjgm", "bandeja reconhece app da loja");
        Ok(string.Equals(Bandeja.Caminho(@"{F38BF404-1D43-42F2-9305-67DE0B28FC23}\explorer.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), StringComparison.OrdinalIgnoreCase), "bandeja traduz a pasta do registro");
        Console.WriteLine("ok    na bandeja agora: " + string.Join(", ", Bandeja.Abertos().Select(a => a.App.Nome)));
        Ok(System.Runtime.InteropServices.Marshal.SizeOf<W.INPUT>() == 40, "INPUT tem 40 bytes");
        Ok(System.Runtime.InteropServices.Marshal.SizeOf<W.THUMB>() == 45, "THUMB tem 45 bytes");
        Ok(Catalogo.Onde([9, 65, 0, 66, 0], "AB") == 1 && Catalogo.Onde([], "AB") < 0, "acha app fixado em posição ímpar da lista");
        Ok(Apps.Nota("Visual Studio Code", "code") > Apps.Nota("Barcode", "code"), "busca: começo de palavra vence meio");
        Ok(Apps.Nota("Configurações", "configuracoes") > 0, "busca ignora acento");
        Ok(Apps.Nota("Brave", "xyz") == 0, "busca não inventa resultado");
        Ok(Teclado.Qual("EN", "US", "US", false) == "US" && Teclado.Qual("PT", "BR", "Portuguese (Brazilian ABNT2)", true) == "ABNT2" && Teclado.Qual("PT", "BR", "Portuguese (Brazilian ABNT)", true) == "ABNT", "teclado: dois do mesmo idioma não se confundem");
        Ok(Teclado.Registro(0x04090409, _ => null) == "00000409" && Teclado.Registro(0xF0100416, i => i == "0010" ? "00010416" : null) == "00010416", "teclado: acha o nome no registro");
        Console.WriteLine("ok    teclados: " + string.Join(" / ", Teclado.Todos().Select(u => $"{u.Idioma} {u.Qual} ({u.Nome})")));
        RECT tela = new(0, 0, 1920, 1080), canto = new(1550, 240, 1770, 520);
        Ok(Janelas.Flutua(0x14000000, 0x280008, canto, tela), "barra: miniplayer não conta como janela");
        Ok(Janelas.Flutua(0x14000000, 0x280028, new(0, 0, 1920, 1032), tela) && Janelas.Flutua(0x14000000, 0x280028, tela, tela), "barra: ilha e mascote não contam como janela");
        Ok(!Janelas.Flutua(0x14C70000, 0x200108, canto, tela) && !Janelas.Flutua(0x14000000, 0x200100, canto, tela) && !Janelas.Flutua(0x14000000, 0x8, tela, tela), "barra: app sempre por cima, janela sem borda e jogo em tela cheia contam");
        Ok(string.Join("", Gota.Juntar(["a", "b", "c", "d", "janela:9"], ["c", "a", "e"])) == "cdabe", "ordem da barra: app fechado guarda o lugar");
        Ok(string.Join(" ", Proprio.Ordem([("img/logo.png", 900), ("a/icon.png", 900), ("foto.png", 900), ("icon.ico", 900), ("tray-icon.png", 100)])) == "icon.ico a/icon.png img/logo.png", "ícone próprio: escolhe o arquivo certo");
        Ok(Proprio.Projeto(@"C:\P\Nyx\node_modules\electron\dist\electron.exe") == @"C:\P\Nyx" && Proprio.Projeto(@"C:\P\Nyx.exe") == null, "ícone próprio: acha o projeto");
        var ico = Path.Combine(Path.GetTempPath(), $"nanquim-{Environment.ProcessId}.ico"); // o Windows guarda o primeiro; tem de valer o do arquivo
        byte[] Meio(byte r, byte b)
        {
            var px = new byte[256 * 256 * 4]; for (int k = 0; k < px.Length; k += 4) (px[k], px[k + 2], px[k + 3]) = (b, r, 255);
            var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(System.Windows.Media.Imaging.BitmapSource.Create(256, 256, 96, 96, PixelFormats.Bgra32, null, px, 1024)));
            var m = new MemoryStream(); e.Save(m); File.WriteAllBytes(ico, [0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 1, 0, 32, 0, .. BitConverter.GetBytes((int)m.Length), 22, 0, 0, 0, .. m.ToArray()]);
            var d = Catalogo.Desenho(new("Teste", ico, null)); var c = new byte[4]; d.CopyPixels(new Int32Rect(72, 72, 1, 1), c, 4, 0); return c;
        }
        try { var antes = Meio(230, 0); var depois = Meio(0, 230); Ok(antes[2] > 200 && depois[0] > 200 && depois[2] < 40, "ícone: arquivo trocado aparece na hora"); } finally { File.Delete(ico); }
        Ok(Situacao.Atencao(60, 20, [("C:", 30)], [("SSD", 0)], false, 3).Count == 0 && Situacao.Atencao(95, 95, [("C:", 5)], [("SSD", 2)], true, 20).Count == 5, "situação do PC: calada quando está tudo bem, avisa cada problema");
        Ok(!Compativel.Avisa(26300, 0) && Compativel.Avisa(22631, 0) && !Compativel.Avisa(22631, 22631), "versão do Windows: avisa uma vez, só na que não foi testada");
        const string Pub = "{\"tag_name\":\"v9.1.0\",\"body\":\"- solto\\r\\n## Correções\\r\\n- **um** [bug](http://x)\",\"assets\":[{\"name\":\"N.exe\",\"size\":5,\"digest\":\"sha256:AB\",\"browser_download_url\":\"" + Atualizacao.Repo + "/releases/download/v9.1.0/N.exe\"}]}";
        var ver = Versao.Ler(Pub);
        Ok(ver is { Bytes: 5, Sha: "AB" } && ver.Numero > Atualizacao.Minha && ver.Novo is ["solto"] && ver.Consertos is ["um bug"], "atualização: lê versão, novidades e correções");
        Ok(Versao.Ler(Pub.Replace("sha256:AB", "")) == null && Versao.Ler(Pub.Replace("/Gustav4k/", "/outro/")) == null, "atualização: recusa instalador sem impressão digital ou de outro lugar");
        Config.Atual.Idioma = "en"; const string Duas = "## Novidades\n- um\n## Correções\n- dois\n## New\n+ one\n## Fixes\n+ two";
        Ok(Avisos.Faz(q.AddMinutes(-12), q) == "12 min ago" && new DateTime(2026, 12, 30).ToString("dddd, d 'de' MMMM".Tr(), Lingua.Cultura) == "Wednesday, December 30" && Clima.Nome(0) == "Clear sky", "inglês: textos e datas");
        Ok(Versao.Notas(Duas) is { novo: ["one"], consertos: ["two"] } && Versao.Notas("- só em português").novo.Count == 1, "inglês: notas da versão, ou as em português quando não houver");
        Config.Atual.Idioma = "pt"; Ok(Versao.Notas(Duas) is { novo: ["um"], consertos: ["dois"] }, "português: notas em inglês ficam de fora");
        Console.WriteLine(falhas == 0 ? "tudo certo" : falhas + " falha(s)");
        return falhas;
    }
}
