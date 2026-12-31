using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>
/// O app inteiro numa gota de vidro no pé da tela. Em repouso mostra a hora; com o mouse perto escorre e vira a doca;
/// com um clique cresce e abre uma página. A forma é uma mola: tamanho, raio e barriga saem da mesma conta.
/// </summary>
class Gota : Window
{
    public enum Estado { Repouso, Doca, Aberta }
    class Item
    {
        public AppRef App; public List<Jan> Jans = []; public Peca Peca; public Grid Img; public Image Viva; public Border Marca; public FrameworkElement Caixa; public bool Pisca; public int Pulos; public Action Vestir;
    }
    const double Pe = 3, LargPagina = 860, AltPagina = 624, AltLinha = 42;
    readonly Grid raiz = new(), miolo = new() { VerticalAlignment = VerticalAlignment.Bottom }, paginas = new(); readonly Vidro forma = new();
    readonly StackPanel doca = new() { Orientation = Orientation.Horizontal }; readonly FrameworkElement linha, descanso; readonly StackPanel bolinhas = new() { Orientation = Orientation.Horizontal };
    readonly List<Item> itens = [];
    readonly DispatcherTimer espera = new() { Interval = TimeSpan.FromMilliseconds(120) }, abrirPrevia = new() { Interval = TimeSpan.FromMilliseconds(380) }, olho = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(60) };
    readonly List<DispatcherTimer> relogios = [];
    readonly Previa previa = new();
    readonly TextBlock hora, data, horaSo, somIco, somTxt, redeIco, tecIdioma, tecQual, tecSo; TextBlock bateria; readonly Peca teclado; Teclado.Um tec;
    readonly ListaBandeja lista; readonly Peca seta; Item sobre; IntPtr ultimaFrente; bool escondida, indo; DateTime longeDesde = DateTime.MaxValue, chamando; int abertas = -1;
    Estado estado = Estado.Repouso; Pagina pagina; readonly Dictionary<string, Pagina> feitas = []; readonly Dictionary<string, Peca> botoes = [];

    static double Tw => SystemParameters.PrimaryScreenWidth; static double Th => SystemParameters.PrimaryScreenHeight;
    double Cx => (Left + Width / 2) * T.Dpi; double Cy => (Top + Height - Pe - h / 2) * T.Dpi;
    public double AltoDoca => AltLinha + Pe; public double Topo => h + Pe + bossa;
    public Estado Fase => estado; public string PaginaAberta => estado == Estado.Aberta ? pagina?.Id : null;
    static double AltP => Math.Min(AltPagina, Th - AltLinha - 40);

    public Gota()
    {
        U.Preparar(this, Math.Min(Tw, 1400), Math.Min(Th, AltPagina + AltLinha + 60));
        Title = "Nanquim"; Left = (Tw - Width) / 2; Top = Th - Height; Topmost = true; ShowActivated = false;
        Content = raiz; raiz.Children.Add(forma); raiz.Children.Add(miolo);
        miolo.Children.Add(paginas); paginas.VerticalAlignment = VerticalAlignment.Bottom; paginas.HorizontalAlignment = HorizontalAlignment.Center;
        paginas.Width = Math.Min(LargPagina, Tw - 24); paginas.Height = AltP; paginas.Margin = new(0, 0, 0, Pe + AltLinha); paginas.Visibility = Visibility.Collapsed; miolo.Height = Height;

        Peca Botao(string pag, UIElement e, string nome, string dica) { var p = new Peca(e, nome, () => Alternar(pag)) { Height = T.PecaAltura, MinWidth = T.PecaAltura, ToolTip = dica }; botoes.TryAdd(pag, p); return p; }
        var marca = new Marca(16, T.Texto);
        var ini = Botao("apps", marca, "Abrir apps".Tr(), App.AtalhoLivre ? "Apps e busca (Alt+Espaço)".Tr() : "Apps e busca".Tr()); ini.MouseEnter += (_, _) => marca.Ondular();
        seta = new Peca(U.Ico("\uE70E", 12), "Apps escondidos".Tr(), () => lista.Alternar()) { Width = 28, Height = T.PecaAltura, ToolTip = "Apps que rodam escondidos, perto do relógio".Tr() }; lista = new(seta);
        somIco = U.Ico("\uE767", 15); somTxt = U.Txt("", 12, peso: FontWeights.SemiBold); redeIco = U.Ico("\uE701", 15);
        var est = U.Linha(9, redeIco, somIco, somTxt);
        W.GetSystemPowerStatus(out var en);
        if ((en.Bateria & 128) == 0 && en.Pct <= 100) { est.Children.Add(bateria = U.Txt("", 12, peso: FontWeights.SemiBold)); bateria.Margin = new(9, 0, 0, 0); }
        hora = U.Txt("", 14, peso: FontWeights.SemiBold, grande: true); data = U.Txt("", 10, T.TextoSuave); hora.HorizontalAlignment = data.HorizontalAlignment = HorizontalAlignment.Center;
        var agora = Botao("agora", U.Linha(14, est, U.Coluna(-2, hora, data)), "Agora".Tr(), "Música, rede, avisos e calendário. Role para mudar o volume.".Tr()); agora.Padding = new(12, 0, 12, 0);
        agora.MouseWheel += (_, e) => { W.Teclas(e.Delta > 0 ? 0xAF : 0xAE); Dispatcher.BeginInvoke(LerEstado, DispatcherPriority.Background); };
        tecIdioma = U.Txt("", 13, peso: FontWeights.SemiBold, grande: true); tecQual = U.Txt("", 10, T.TextoSuave); tecIdioma.HorizontalAlignment = tecQual.HorizontalAlignment = HorizontalAlignment.Center;
        teclado = ComMenu(U.Coluna(-2, tecIdioma, tecQual), "Teclado".Tr(), MenuTeclado); teclado.Width = 48; teclado.Visibility = Visibility.Collapsed;
        var ajustes = Botao("ajustes", U.Ico("\uE713", 15), "Ajustes".Tr(), "Ajustes do Nanquim".Tr());
        var energia = ComMenu(U.Ico("\uE7E8", 15), "Energia".Tr(), () => U.Menu(("Bloquear".Tr(), () => W.LockWorkStation()), ("Suspender".Tr(), () => W.SetSuspendState(false, false, false)), ("Reiniciar".Tr(), () => Sistema.Desligar(true)), ("Desligar".Tr(), () => Sistema.Desligar(false))));
        energia.MinWidth = T.PecaAltura; energia.ToolTip = "Desligar, reiniciar, suspender ou bloquear".Tr();
        Border Risco() => new() { Width = 1, Height = 18, Background = T.Trilho, VerticalAlignment = VerticalAlignment.Center };
        var cabe = new Viewbox { StretchDirection = StretchDirection.DownOnly, MaxWidth = Math.Max(300, Width - 510), Child = doca };
        linha = U.Linha(T.Vao, ini, Risco(), cabe, Risco(), teclado, agora, ajustes, energia, seta);
        linha.HorizontalAlignment = HorizontalAlignment.Center; linha.VerticalAlignment = VerticalAlignment.Bottom; linha.Height = AltLinha; linha.Margin = new(0, 0, 0, Pe); linha.Opacity = 0; linha.IsHitTestVisible = false;
        miolo.Children.Add(linha);

        // Em repouso: a hora e um ponto por janela aberta.
        horaSo = U.Txt("", 15, peso: FontWeights.SemiBold, grande: true);
        tecSo = U.Txt("", 12, T.TextoSuave, FontWeights.SemiBold); tecSo.VerticalAlignment = VerticalAlignment.Center; tecSo.Visibility = Visibility.Collapsed;
        descanso = U.Linha(10, horaSo, tecSo, bolinhas); descanso.HorizontalAlignment = HorizontalAlignment.Center; descanso.VerticalAlignment = VerticalAlignment.Bottom; descanso.Height = 36; descanso.Margin = new(0, 0, 0, Pe); descanso.IsHitTestVisible = false; bolinhas.VerticalAlignment = VerticalAlignment.Center;
        miolo.Children.Add(descanso);

        raiz.ContextMenu = U.Menu(("Ajustes".Tr(), () => Abrir("ajustes")), ("Gerenciador de tarefas".Tr(), () => Process.Start(new ProcessStartInfo("taskmgr") { UseShellExecute = true })), ("Voltar ao Windows original".Tr(), App.Sair));
        espera.Tick += (_, _) => { espera.Stop(); App.Tentar("doca", Atualizar); };
        abrirPrevia.Tick += (_, _) => { abrirPrevia.Stop(); if (sobre?.Jans.Count > 0) previa.Mostrar(sobre.App, sobre.Jans, Left + Centro(sobre)); else previa.Sumir(); };
        olho.Tick += (_, _) => Olhar();
        SourceInitialized += (_, _) => this.Estilo(0x80 | 0x08000000);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && estado == Estado.Aberta) { Recolher(); e.Handled = true; } };
        Deactivated += (_, _) => { if (estado == Estado.Aberta) Recolher(); };
        relogios.Add(App.Relogio(1, Bater)); relogios.Add(App.Relogio(2, LerEstado));
        Closed += (_, _) => { foreach (var r in relogios) r.Stop(); olho.Stop(); espera.Stop(); abrirPrevia.Stop(); CompositionTarget.Rendering -= Quadro; foreach (var p in feitas.Values) p.Parar(); previa.Close(); lista.IsOpen = false; };
        // Nasce de um pingo no pé da tela.
        w = 8; h = 8; r = 4; forma.Ser(w, h, r, 0, 0, Pe);
        Bater(); LerEstado(); Atualizar(); Ir(Config.Atual.DocaFixa ? Estado.Doca : Estado.Repouso, true); if (!T.Retrato) olho.Start();
        // As páginas ficam prontas com o app parado: o primeiro clique não espera.
        void Proxima(int i) => Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => { if (i < 3 && !fechada) { App.Tentar("página", () => Pagina(new[] { "apps", "agora", "ajustes" }[i])); Proxima(i + 1); } });
        Loaded += (_, _) => Proxima(0); Closed += (_, _) => fechada = true;
    }
    bool fechada;

    // ---------- Forma ----------
    double w, h, r, vw, vh, vr, aw, ah, ar, bossa, vb, alvoBossa, onde, alvoOnde; TimeSpan ultimo;
    public void Medir()
    {
        linha.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        double d = itens.Count * (T.PecaAltura + T.Vao); // a largura animada dos ícones ainda está crescendo
        double fixo = linha.DesiredSize.Width - ((FrameworkElement)doca.Parent).DesiredSize.Width; double ld = fixo + Math.Min(d, Math.Max(300, Width - 510)) + 22;
        descanso.InvalidateMeasure(); // os pontinhos mudam lá dentro e ele não fica sabendo
        descanso.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        (aw, ah, ar) = estado switch
        {
            Estado.Repouso => (Math.Max(92, descanso.DesiredSize.Width + 34), 36, 18),
            Estado.Doca => (ld, AltLinha, AltLinha / 2),
            _ => (Math.Max(ld, paginas.Width + 16), AltP + AltLinha + 8, T.RaioGota),
        };
        ar *= Config.Atual.Forma switch { "pedra" => .5, "lamina" => .12, _ => 1 };
        Acordar();
    }
    bool acordada;
    void Acordar() { if (acordada) return; acordada = true; ultimo = TimeSpan.Zero; CompositionTarget.Rendering += Quadro; }

    void Quadro(object _, EventArgs e)
    {
        var t = ((RenderingEventArgs)e).RenderingTime; if (t == ultimo) return;
        double dt = ultimo == TimeSpan.Zero ? 1 / 60.0 : Math.Min(.05, (t - ultimo).TotalSeconds); ultimo = t;
        if (!SystemParameters.ClientAreaAnimation) (w, h, r, vw, vh, vr) = (aw, ah, ar, 0, 0, 0);
        // Crescer pede peso; encolher, pressa. A altura atrasa um pouco: primeiro espalha, depois sobe.
        double kx = 270, ky = estado == Estado.Aberta ? 190 : 300;
        for (int i = 0; i < 4; i++)
        {
            double p = dt / 4; static double A(double k, double z) => 2 * z * Math.Sqrt(k);
            vw += ((aw - w) * kx - vw * A(kx, .74)) * p; w += vw * p;
            vh += ((ah - h) * ky - vh * A(ky, .78)) * p; h += vh * p;
            vb += ((alvoBossa - bossa) * 420 - vb * A(420, .55)) * p; bossa += vb * p;
            vr += ((ar - r) * 300 - vr * A(300, 1)) * p; r += vr * p;
        }
        onde += (alvoOnde - onde) * Math.Min(1, dt * 16);
        w = Math.Max(6, w); h = Math.Max(6, h);
        bool fim = Math.Abs(aw - w) + Math.Abs(ah - h) < .3 && Math.Abs(vw) + Math.Abs(vh) < 4 && Math.Abs(alvoBossa - bossa) + Math.Abs(vb) * .1 < .1 && Math.Abs(alvoOnde - onde) < .3;
        if (fim) (w, h, r, vw, vh, vr) = (aw, ah, ar, 0, 0, 0); if (fim) (bossa, vb) = (alvoBossa, 0);
        // A barriga vem da pressa: a tensão da superfície puxa o meio da borda para trás ou para a frente.
        double bx = Math.Clamp(vw * .010, -7, 12), by = Math.Clamp(vh * .012, -9, 16), rr = Math.Clamp(r, 3, Math.Min(w, h) / 2);
        bx *= Math.Clamp((h - 2 * rr) / h * 3, 0, 1); // com a ponta toda redonda não sobra lado reto para inchar
        forma.Ser(w, h, rr, bx, by, Pe, onde, bossa); miolo.Clip = forma.Contorno;
        double d = T.Dpi;
        Mar.Vidro = new() { X = (float)Cx, Y = (float)Cy, Mx = (float)(w / 2 * d), My = (float)(h / 2 * d), R = (float)(rr * d), Bx = (float)(bx * d), By = (float)(by * d), Forca = escondida ? 0 : 1, Ox = (float)(onde * d), Oa = (float)(bossa * d) };
        if (fim) { acordada = false; CompositionTarget.Rendering -= Quadro; }
    }

    void Ir(Estado novo, bool forcar = false)
    {
        if (novo == Estado.Repouso && Config.Atual.DocaFixa) novo = Estado.Doca;
        if (novo == estado && !forcar) return;
        bool antesAberta = estado == Estado.Aberta; estado = novo; longeDesde = DateTime.MaxValue;
        bool d = novo != Estado.Repouso;
        linha.IsHitTestVisible = d; linha.Anima(OpacityProperty, d ? 1 : 0, d ? T.Medio : T.Curto, espera: d ? TimeSpan.FromMilliseconds(70) : null);
        descanso.Anima(OpacityProperty, d ? 0 : 1, d ? T.Curto : T.Medio, espera: d ? null : TimeSpan.FromMilliseconds(150));
        if (d && !antesAberta && novo == Estado.Doca)
        {
            double meio = (itens.Count - 1) / 2.0;
            for (int i = 0; i < itens.Count; i++) { var esp = TimeSpan.FromMilliseconds(30 + 14 * Math.Abs(i - meio)); var (s, t) = itens[i].Peca.Mexer(); t.Anima(TranslateTransform.XProperty, 0, T.Longo, null, (meio - i) * 22, esp); s.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, .5, esp); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, U.Mola, .5, esp); }
        }
        alvoBossa = 0;
        if (novo != Estado.Aberta) { previa.SumirLogo(); FecharPagina(); }
        Vivo.Descoberta(d); VerFundo(); Medir();
    }

    // Fechada, sobre a tinta, o vidro é da placa de vídeo. Com página aberta ou janela atrás a gota é opaca, senão o texto some.
    bool? denso;
    void VerFundo(List<Jan> jans = null)
    {
        double lx = Math.Max(aw, w) / 2 + 6, ly = Math.Max(ah, h) + Pe + 4; int x0 = (int)(Cx - lx * T.Dpi), x1 = (int)(Cx + lx * T.Dpi), y0 = (int)((Th - ly) * T.Dpi);
        bool sim = estado == Estado.Aberta || !T.Retrato && (!Mar.Aberto || (jans ?? Janelas.Listar()).Any(j => !W.IsIconic(j.H) && W.Moldura(j.H) is var m && m.L < x1 && m.R > x0 && m.B > y0 && m.T < Th * T.Dpi));
        if (sim == denso) return;
        denso = sim; forma.Densa(sim);
    }

    /// <summary>Espia o mouse 16 vezes por segundo; a gota não precisa de gancho nenhum.</summary>
    void Olhar()
    {
        if (escondida || arrasta != null || !W.GetCursorPos(out var p)) return;
        if (estado == Estado.Aberta) return;
        double dx = Math.Abs(p.X - Cx) / T.Dpi - w / 2, dy = Th - Pe - h - p.Y / T.Dpi; bool chama = DateTime.Now < chamando;
        if (estado == Estado.Repouso) { if (chama || dx < 14 && dy < 8 && p.Y <= Th * T.Dpi) Ir(Estado.Doca); return; }
        bool perto = chama || dx < 26 && dy < 22 || previa.IsVisible || U.MenusAbertos > 0 || Config.Atual.DocaFixa;
        if (perto) { longeDesde = DateTime.MaxValue; return; }
        if (longeDesde == DateTime.MaxValue) longeDesde = DateTime.Now;
        else if ((DateTime.Now - longeDesde).TotalMilliseconds > 320) Ir(Estado.Repouso);
    }

    // ---------- Páginas ----------
    Pagina Pagina(string id)
    {
        if (feitas.TryGetValue(id, out var p)) return p;
        p = id switch { "apps" => new Apps(), "agora" => new Agora(), _ => new Ajustes() };
        p.Visibility = Visibility.Collapsed; paginas.Children.Add(p); return feitas[id] = p;
    }
    public void Alternar(string id) { if (estado == Estado.Aberta && pagina?.Id == id) Recolher(); else Abrir(id); }
    public void Abrir(string id)
    {
        if (escondida) return;
        var nova = Pagina(id); var velha = estado == Estado.Aberta ? pagina : null;
        previa.Sumir(); abrirPrevia.Stop(); lista.IsOpen = false;
        if (velha == nova) return;
        double lado = velha == null ? 0 : Ordem(id) > Ordem(velha.Id) ? 1 : -1;
        if (velha != null) { velha.Mexer().t.Anima(TranslateTransform.XProperty, -60 * lado, T.Curto); velha.Anima(OpacityProperty, 0, T.Curto, fim: () => { if (pagina != velha) velha.Visibility = Visibility.Collapsed; }); }
        pagina = nova; paginas.Visibility = nova.Visibility = Visibility.Visible;
        nova.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, de: 60 * lado); nova.Anima(OpacityProperty, 1, T.Medio, null, 0, TimeSpan.FromMilliseconds(velha == null ? 110 : 40));
        foreach (var (k, b) in botoes) b.Cores(k == id ? T.PecaAtiva : T.PecaFundo, k == id ? T.PecaAtiva : T.PecaHover);
        Ir(Estado.Aberta); if (velha == null) Mar.Pingar(Cx, Cy - 60, 1.4);
        // Só aberta a gota aceita teclado; fechada, clicar nela não tira o foco de ninguém.
        if (!T.Retrato) { W.SetWindowLongPtr(this.H(), -20, (IntPtr)((long)W.GetWindowLongPtr(this.H(), -20) & ~0x08000000L)); Activate(); }
        nova.AoAbrir();
        static int Ordem(string x) => x == "apps" ? 0 : x == "agora" ? 1 : 2;
    }
    void FecharPagina()
    {
        if (pagina is not { } p) return;
        pagina = null; if (IsInitialized && this.H() != IntPtr.Zero) this.Estilo(0x08000000);
        foreach (var b in botoes.Values) b.Cores(T.PecaFundo, T.PecaHover);
        p.Anima(OpacityProperty, 0, T.Curto, fim: () => { if (pagina == p) return; p.Visibility = Visibility.Collapsed; if (pagina == null) paginas.Visibility = Visibility.Collapsed; });
        // Fechou com o teclado: a janela que estava em uso volta a receber as teclas.
        if (IsActive && ultimaFrente != IntPtr.Zero && !W.IsIconic(ultimaFrente)) W.SetForegroundWindow(ultimaFrente);
    }
    public void Recolher()
    {
        if (estado != Estado.Aberta) return;
        W.GetCursorPos(out var p); bool perto = p.Y > (Th - AltLinha - 30) * T.Dpi && Math.Abs(p.X - Cx) < aw / 2 * T.Dpi;
        Ir(perto ? Estado.Doca : Estado.Repouso);
    }

    public void Mostrar(Estado e) => Ir(e);
    public void Destacar(int i) => Levantar(sobre = i < 0 ? null : itens[i]);

    public void Descer() { if (indo) return; indo = true; olho.Stop(); lista.IsOpen = false; previa.Sumir(); FecharPagina(); linha.Anima(OpacityProperty, 0, T.Curto); descanso.Anima(OpacityProperty, 0, T.Curto); (aw, ah, ar) = (6, 6, 3); Acordar(); }

    // ---------- Estado do computador ----------
    void Bater()
    {
        var a = DateTime.Now; var s = a.ToString("HH:mm");
        LerTeclado(); hora.Trocar(s); horaSo.Trocar(s); data.Trocar(a.ToString("ddd d MMM".Tr(), Lingua.Cultura).Replace(".", ""));
    }

    void LerEstado()
    {
        if (escondida || estado == Estado.Repouso && somTxt.Text != "") return;
        var (v, mudo) = Volume.Ler();
        somIco.Trocar(Volume.Icone(v, mudo)); somTxt.Trocar(v < 0 ? "" : v.ToString());
        bool rede = NetworkInterface.GetIsNetworkAvailable();
        bool cabo = rede && NetworkInterface.GetAllNetworkInterfaces().Any(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType == NetworkInterfaceType.Ethernet && n.GetIPProperties().GatewayAddresses.Count > 0);
        redeIco.Trocar(!rede ? "\uF384" : cabo ? "\uE839" : "\uE701");
        if (bateria != null && W.GetSystemPowerStatus(out var e)) bateria.Text = e.Pct + "%";
    }

    public void LerTeclado()
    {
        var a = Teclado.Atual();
        if (a == null && Teclado.Todos().Length > 1 || a == tec) return; // janela que não informa: fica o último
        tec = a; bool ha = a != null, muda = ha != (teclado.Visibility == Visibility.Visible);
        tecIdioma.Trocar(a?.Idioma ?? ""); tecSo.Trocar(a?.Idioma ?? ""); tecQual.Trocar(a?.Qual ?? "");
        teclado.ToolTip = ha ? a.Nome + ". Win+Espaço troca.".Tr() : null; System.Windows.Automation.AutomationProperties.SetName(teclado, "Teclado: ".Tr() + a?.Nome);
        if (muda) { teclado.Visibility = tecSo.Visibility = ha ? Visibility.Visible : Visibility.Collapsed; Medir(); }
    }

    /// <summary>Botão da barra que abre um menu para cima. O clique que fecha o menu não pode abri-lo de novo.</summary>
    static Peca ComMenu(UIElement e, string nome, Func<ContextMenu> monta)
    {
        long fechou = 0; bool pular = false, aberto = false; Peca p = null;
        p = new Peca(e, nome, () =>
        {
            if (pular) { pular = false; return; }
            var m = monta(); aberto = true; m.Closed += (_, _) => { aberto = false; fechou = Environment.TickCount64; }; // Closed só vem no fim da animação
            m.PlacementTarget = p; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Top; m.IsOpen = true;
        }) { Height = T.PecaAltura };
        p.PreviewMouseLeftButtonDown += (_, _) => pular = aberto || Environment.TickCount64 - fechou < 250;
        return p;
    }

    ContextMenu MenuTeclado()
    {
        var dona = estado == Estado.Aberta ? this.H() : ultimaFrente; // o clique e o menu já tiraram o foco dela
        return U.Menu([.. Teclado.Todos().Select(u => ((u == tec ? "✓  " : "") + u.Nome, (Action)(async () => { W.SetForegroundWindow(dona); await Task.Delay(120); Teclado.Trocar(Teclado.Foco(), u); })))]);
    }

    void Bolinhas()
    {
        int n = Math.Min(6, abertas);
        while (bolinhas.Children.Count > n) bolinhas.Children.RemoveAt(bolinhas.Children.Count - 1);
        while (bolinhas.Children.Count < n) { var b = new Border { Width = 4, Height = 4, CornerRadius = new(2), Background = T.TextoSuave, Margin = new(bolinhas.Children.Count == 0 ? 0 : 4, 0, 0, 0) }; bolinhas.Children.Add(b); b.Gelatina(); }
        bolinhas.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    // ---------- Doca ----------
    public void Agendar() { if (!espera.IsEnabled) espera.Start(); }

    public void Atualizar()
    {
        if (arrasta != null) return; // ao soltar, atualiza
        var jans = Janelas.Listar();
        var alvo = new List<(AppRef app, List<Jan> j)>();
        foreach (var f in Config.Atual.Fixados ?? []) alvo.Add((f, []));
        foreach (var j in jans.AsEnumerable().Reverse())
        {
            int i = alvo.FindIndex(x => x.app.Id == j.App.Id);
            if (i < 0) { alvo.Add((j.App, [])); i = alvo.Count - 1; }
            alvo[i].j.Add(j);
        }
        // Quem já estava aberto mantém o lugar; EnumWindows devolve por ordem de uso.
        int fix = Config.Atual.Fixados?.Count ?? 0;
        alvo = [.. alvo.Take(fix), .. alvo.Skip(fix).OrderBy(x => { int i = itens.FindIndex(y => y.App.Id == x.app.Id); return i < 0 ? 999 : i; })];
        // E quem a pessoa pôs num lugar volta para ele, mesmo depois de fechar.
        var ordem = Config.Atual.Ordem; alvo = [.. alvo.OrderBy(x => { int i = ordem.IndexOf(x.app.Id); return i < 0 ? int.MaxValue : i; })];

        foreach (var velho in itens.Where(i => alvo.All(a => a.app.Id != i.App.Id)).ToList())
        {
            itens.Remove(velho);
            velho.Caixa.Anima(WidthProperty, 0, T.Medio, fim: () => doca.Children.Remove(velho.Caixa));
            velho.Caixa.Anima(OpacityProperty, 0, T.Curto);
        }
        SeguirJanelas(jans);
        var frente = W.GetForegroundWindow();
        for (int i = 0; i < alvo.Count; i++)
        {
            var (app, j) = alvo[i];
            int k = itens.FindIndex(x => x.App.Id == app.Id);
            Item it;
            if (k < 0) { it = Novo(app); itens.Insert(Math.Min(i, itens.Count), it); doca.Children.Insert(Math.Min(i, doca.Children.Count), it.Caixa); }
            else
            {
                it = itens[k];
                if (k != i) { Deslizar(it, k - i); itens.RemoveAt(k); itens.Insert(i, it); doca.Children.Remove(it.Caixa); doca.Children.Insert(Math.Min(i, doca.Children.Count), it.Caixa); }
            }
            if (it.Jans.Count == 0 && j.Count > 0) it.Pulos = 0;
            it.Jans = j.OrderBy(x => (long)x.H).ToList();
            Pintar(it, frente);
        }
        abertas = jans.Count; Bolinhas(); VerFundo(jans); Medir();
    }

    // Quem mudou de lugar desliza a partir do lugar antigo.
    static void Deslizar(Item it, int casas) => it.Caixa.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, U.Mola, casas * (T.PecaAltura + T.Vao));

    // ---------- Arrastar para mudar de lugar ----------
    Item arrasta; double pego; const double Passo = T.PecaAltura + T.Vao;
    void Levar(Item it, double x)
    {
        double dx = x - pego;
        if (arrasta == null)
        {
            if (Math.Abs(dx) < 7) return; // mão tremida ainda é clique
            arrasta = it; previa.Sumir(); abrirPrevia.Stop(); Panel.SetZIndex(it.Caixa, 1);
        }
        while (Math.Abs(dx) > Passo * .6 && Trocar(it, Math.Sign(dx))) { pego += Math.Sign(dx) * Passo; dx = x - pego; Levantar(it); }
        var t = it.Caixa.Mexer().t; t.BeginAnimation(TranslateTransform.XProperty, null); t.X = Math.Clamp(dx, -Passo * .6, Passo * .6);
        alvoOnde = Centro(it) - Width / 2; Acordar();
    }

    // Quem sai e volta para a árvore é o vizinho: o arrastado não pode perder o mouse.
    bool Trocar(Item it, int lado)
    {
        int i = itens.IndexOf(it), k = i + lado; if (i < 0 || k < 0 || k >= itens.Count) return false;
        var v = itens[k]; (itens[i], itens[k]) = (v, it);
        doca.Children.Remove(v.Caixa); doca.Children.Insert(doca.Children.IndexOf(it.Caixa) + (lado < 0 ? 1 : 0), v.Caixa); Deslizar(v, lado);
        return true;
    }

    void Soltar()
    {
        if (arrasta is not { } it) return;
        arrasta = null; Panel.SetZIndex(it.Caixa, 0); var t = it.Caixa.Mexer().t; t.Anima(TranslateTransform.XProperty, 0, T.Medio, U.Mola, t.X); it.Img.Gelatina();
        Guardar();
    }
    void Guardar() { Config.Atual.Ordem = Juntar(Config.Atual.Ordem, [.. itens.Select(i => i.App.Id)]); Config.Salvar(); Atualizar(); }

    /// <summary>A ordem à vista manda; quem está fechado continua logo depois do vizinho que tinha.</summary>
    public static List<string> Juntar(List<string> antes, List<string> vista)
    {
        var l = new List<string>(vista); antes = antes.FindAll(a => l.Contains(a) || !a.StartsWith("janela:"));
        for (int i = 0; i < antes.Count; i++) if (!l.Contains(antes[i])) l.Insert(i == 0 ? 0 : l.IndexOf(antes[i - 1]) + 1, antes[i]);
        return l;
    }

    /// <summary>Só para desenvolvimento: arrasta o primeiro ícone três casas e volta uma, sem mouse.</summary>
    public string ProvaDeArrasto(Action noMeio)
    {
        var it = itens[0]; string A() => string.Join("|", itens.Select(i => i.App.Id)); var ids = itens.Select(i => i.App.Id).ToList();
        pego = 0; Levar(it, 4); if (arrasta != null) return "FALHA: tremida virou arrasto";
        for (double x = 8; x <= Passo * 3 + 6; x += 6) Levar(it, x);
        noMeio(); for (double x = Passo * 3; x >= Passo * 2; x -= 6) Levar(it, x);
        Soltar(); ids.Insert(3, ids[0]); ids.RemoveAt(0); // três para a frente menos a que voltou
        bool ok = A() == string.Join("|", ids) && Config.Atual.Ordem.Where(ids.Contains).SequenceEqual(ids) && doca.Children.Cast<UIElement>().SequenceEqual(itens.Select(i => i.Caixa));
        return ok ? "ok" : "FALHA: " + A();
    }

    // Janela nova: o contorno sai do ícone e vira a janela. Janela fechada: o contorno encolhe e some.
    readonly Dictionary<IntPtr, RECT> lugares = []; bool primeira = true;
    void SeguirJanelas(List<Jan> jans)
    {
        foreach (var h in lugares.Keys.Where(h => !W.IsWindow(h)).ToList()) { Mar.Onda(lugares[h], -.7); lugares.Remove(h); }
        foreach (var j in jans)
        {
            if (W.IsIconic(j.H)) continue;
            var r = W.Moldura(j.H);
            if (!lugares.ContainsKey(j.H) && !primeira) Mar.Onda(r, .9);
            lugares[j.H] = r;
        }
        primeira = false;
    }

    IntPtr zoomDe; bool zoom;
    public void Moveu(IntPtr h)
    {
        if (h != ultimaFrente || W.IsIconic(h)) return;
        bool z = W.IsZoomed(h); var r = W.Moldura(h);
        if (lugares.TryGetValue(h, out var la)) { Mar.Janela(la, r); Agendar(); }
        if (zoomDe == h && z != zoom && lugares.ContainsKey(h)) Mar.Onda(r, z ? .8 : -.6);
        (zoomDe, zoom) = (h, z);
        if (lugares.ContainsKey(h)) lugares[h] = r;
    }

    /// <summary>A janela caiu na gota: ela balança e a tinta respinga.</summary>
    public void Engolir(IntPtr h)
    {
        vh += 420; vw += 260; Acordar(); Mar.Pingar(Cx, Cy, 1.2);
        if (itens.FirstOrDefault(i => i.Jans.Any(j => j.H == h)) is { } it) { it.Peca.Gelatina(); it.Img.Gelatina(); }
    }


    void Pintar(Item it, IntPtr frente)
    {
        bool ativo = it.Jans.Any(j => j.H == frente);
        if (ativo) it.Pisca = false;
        it.Peca.Cores(ativo || it.Pisca ? T.PecaAtiva : T.PecaFundo, ativo || it.Pisca ? T.PecaAtiva : T.PecaHover);
        it.Marca.Background = ativo || it.Pisca ? T.Destaque : T.TextoSuave;
        Tingir(it, ativo || it.Pisca);
        it.Marca.Anima(WidthProperty, it.Jans.Count == 0 ? 0 : ativo ? 14 : it.Jans.Count > 1 ? 9 : 4, T.Medio);
        System.Windows.Automation.AutomationProperties.SetName(it.Peca, it.App.Nome + (it.Jans.Count > 0 ? ", {0} janela(s)".Tr(it.Jans.Count) : ""));
        it.Peca.ToolTip = it.Jans.Count == 0 ? it.App.Nome : null;
    }

    Item Novo(AppRef app)
    {
        var it = new Item { App = app };
        // Duas camadas: a cinza fica, a colorida aparece com o mouse em cima ou com o app em uso.
        var cinza = new Image(); it.Viva = new Image { Opacity = Config.Atual.IconesPB ? 0 : 1 };
        it.Img = new Grid { Width = 26, Height = 26, Margin = new(0, 0, 0, 3), VerticalAlignment = VerticalAlignment.Center, Children = { cinza, it.Viva } };
        RenderOptions.SetBitmapScalingMode(cinza, BitmapScalingMode.HighQuality); RenderOptions.SetBitmapScalingMode(it.Viva, BitmapScalingMode.HighQuality);
        it.Vestir = () => Catalogo.Icone(app, b => { it.Viva.Source = b; if (Config.Atual.IconesPB) cinza.Source = Icones.Cinza(b); }); it.Vestir();
        it.Marca = new Border { Height = 3, Width = 0, CornerRadius = new(2), Margin = new(0, 0, 0, 1), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center };
        it.Peca = new Peca(new Grid { Width = T.PecaAltura, Height = T.PecaAltura, Children = { it.Img, it.Marca } }, app.Nome, () => Clicar(it)) { Width = T.PecaAltura, Height = T.PecaAltura, Padding = new(0) };
        ToolTipService.SetPlacement(it.Peca, System.Windows.Controls.Primitives.PlacementMode.Top);
        it.Caixa = new Border { Child = it.Peca, Width = 0, Padding = new(T.Vao / 2, 0, T.Vao / 2, 0) };
        it.Caixa.Anima(WidthProperty, T.PecaAltura + T.Vao, T.Longo);
        var (s, d) = it.Img.Mexer();
        s.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, de: 0); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, U.Mola, de: 0);
        it.Peca.MouseEnter += (_, _) => { sobre = it; Levantar(it); Tingir(it, true); // Indo em diagonal até o X da miniatura o mouse passa pelos vizinhos: só troca quem parar em cima.
            abrirPrevia.Stop(); abrirPrevia.Interval = TimeSpan.FromMilliseconds(previa.IsVisible ? 220 : 380); abrirPrevia.Start(); };
        it.Peca.MouseLeave += (_, _) => { sobre = null; Levantar(null); Tingir(it, it.Pisca || it.Jans.Any(j => j.H == ultimaFrente)); abrirPrevia.Stop(); previa.SumirLogo(); };
        it.Peca.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) { Pular(it); Catalogo.Abrir(it.App); } };
        it.Peca.PreviewMouseLeftButtonDown += (_, e) => pego = e.GetPosition(doca).X;
        it.Peca.PreviewMouseMove += (_, e) => { if (it.Peca.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed) Levar(it, e.GetPosition(doca).X); };
        it.Peca.PreviewMouseLeftButtonUp += (_, e) => { if (arrasta == it) { e.Handled = true; it.Peca.ReleaseMouseCapture(); Soltar(); } }; // soltar não é clicar
        it.Peca.LostMouseCapture += (_, _) => { if (arrasta == it) Soltar(); };
        it.Peca.ContextMenuOpening += (_, _) => { previa.Sumir(); it.Peca.ContextMenu = MenuDe(it); };
        it.Peca.ContextMenu = new ContextMenu();
        return it;
    }

    public void ConferirIcones() => Catalogo.Conferir(itens.Select(i => i.App.Id));
    public void IconeMudou(string id)
    {
        if (itens.FirstOrDefault(i => i.App.Id == id) is { } it) { it.Vestir(); it.Img.Gelatina(); }
    }
    static void Tingir(Item it, bool sim) { if (Config.Atual.IconesPB) it.Viva.Anima(OpacityProperty, sim || it.Peca.IsMouseOver ? 1 : 0, T.Medio); }

    // O ícone sobe, a superfície da gota incha embaixo dele e os vizinhos abrem caminho.
    void Levantar(Item c)
    {
        int n = c == null ? -9 : itens.IndexOf(c);
        for (int i = 0; i < itens.Count; i++)
        {
            int d = n < 0 ? 99 : i - n; double e = d == 0 ? 1.14 : 1, x = d == 0 || Math.Abs(d) > 3 ? 0 : Math.Sign(d) * (4.0 - 1 * Math.Abs(d));
            var (s, t) = itens[i].Img.Mexer();
            if (itens[i].Pulos == 0) { s.Anima(ScaleTransform.ScaleXProperty, e, T.Medio, U.Mola); s.Anima(ScaleTransform.ScaleYProperty, e, T.Medio, U.Mola); }
            t.Anima(TranslateTransform.YProperty, d == 0 ? -2 : 0, T.Medio, U.Mola); t.Anima(TranslateTransform.XProperty, x, T.Medio);
        }
        alvoBossa = c != null && estado == Estado.Doca ? 2 : 0; if (c != null) { alvoOnde = Centro(c) - Width / 2; if (bossa < 1) onde = alvoOnde; }
        Acordar();
    }

    // Abrindo: o ícone treme como gelatina até a janela aparecer, no máximo 8 vezes.
    void Pular(Item it, int vezes = 8)
    {
        if (it.Pulos > 0 || !SystemParameters.ClientAreaAnimation) return;
        it.Pulos = vezes;
        void Um() { if (it.Pulos-- <= 0) { it.Pulos = 0; if (sobre != it) Levantar(sobre); return; } it.Img.Gelatina(.30, Um); }
        Um();
    }

    void Clicar(Item it)
    {
        previa.Sumir(); abrirPrevia.Stop();
        if (it.Jans.Count == 0 || Keyboard.Modifiers == ModifierKeys.Shift) { Pular(it); Mar.Pingar(Cx, Cy); Catalogo.Abrir(it.App); return; }
        var frente = ultimaFrente;
        int i = it.Jans.FindIndex(j => j.H == frente);
        if (i >= 0 && it.Jans.Count == 1 && !W.IsIconic(frente)) Janelas.Minimizar(frente);
        else Ativar(it.Jans[(i + 1) % it.Jans.Count].H);
    }

    public void Ativar(IntPtr h)
    {
        void Frente() => W.SetForegroundWindow(!W.IsWindowEnabled(h) && W.GetWindow(h, 6) is var p && p != IntPtr.Zero ? p : W.GetLastActivePopup(h)); // com uma pergunta aberta, é ela que recebe o foco; ao restaurar, o último popup vira a própria janela
        async void Ja() { Janelas.Restaurar(h); for (int i = 0; i < 20 && W.IsIconic(h); i++) await Task.Delay(25); Frente(); } // ela volta no tempo dela e puxa o foco: só depois passa para a pergunta
        if (!W.IsIconic(h)) { Frente(); return; }
        if (Alvo(h) is not { } r || !Sopro.Tocar(h, r, true, Config.Atual.Efeito, Ja)) Ja();
    }

    public (string, Action) Fixacao(AppRef a)
    {
        var f = Config.Atual.Fixados ??= []; bool tem = f.Any(x => x.Id == a.Id);
        return (tem ? "Desafixar da barra".Tr() : "Fixar na barra".Tr(), () => { f.RemoveAll(x => x.Id == a.Id); if (!tem) f.Add(a); Config.Salvar(); Atualizar(); });
    }

    ContextMenu MenuDe(Item it)
    {
        var l = new List<(string, Action)>();
        foreach (var j in it.Jans) l.Add((j.Titulo, () => Ativar(j.H)));
        l.Add((it.Jans.Count > 0 ? "Nova janela".Tr() : "Abrir".Tr(), () => { Pular(it); Catalogo.Abrir(it.App); }));
        if (!it.App.Id.StartsWith("janela:")) l.Add(Fixacao(it.App));
        int lugar = itens.IndexOf(it);
        if (lugar > 0) l.Add(("Mover para a esquerda".Tr(), () => { Trocar(it, -1); Guardar(); }));
        if (lugar < itens.Count - 1) l.Add(("Mover para a direita".Tr(), () => { Trocar(it, 1); Guardar(); }));
        if (it.Jans.Count > 0) l.Add((it.Jans.Count == 1 ? "Fechar".Tr() : "Fechar todas".Tr(), () => { foreach (var j in it.Jans) Janelas.Fechar(j.H, Ativar); }));
        return U.Menu([.. l]);
    }

    public void Piscar(IntPtr h) { if (itens.FirstOrDefault(i => i.Jans.Any(j => j.H == h)) is { } it && W.GetForegroundWindow() != h) { if (!it.Pisca) { chamando = DateTime.Now.AddSeconds(3.2); Pular(it, 5); } it.Pisca = true; Agendar(); } }

    double Centro(Item it) => it.Peca.TransformToAncestor(this).Transform(new Point(it.Peca.ActualWidth / 2, 0)).X;

    public RECT? Alvo(IntPtr h)
    {
        var it = itens.FirstOrDefault(i => i.Jans.Any(j => j.H == h));
        if (!IsVisible) return null;
        if (it == null || estado == Estado.Repouso) return new((int)(Cx - 30), (int)(Cy - 12), (int)(Cx + 30), (int)(Cy + 12)); // encolhida, a janela entra na própria gota
        var a = it.Peca.PointToScreen(new(0, 0)); var b = it.Peca.PointToScreen(new(it.Peca.ActualWidth, it.Peca.ActualHeight));
        return new((int)a.X, (int)a.Y, (int)b.X, (int)b.Y);
    }

    // ---------- Convivência com o Windows ----------
    public bool Escondida => escondida;

    /// <summary>Menu fechado sem escolha: o foco volta para o programa em uso.</summary>
    public void Devolver() { if (estado != Estado.Aberta && ultimaFrente != IntPtr.Zero && !W.IsIconic(ultimaFrente)) W.SetForegroundWindow(ultimaFrente); }

    public void Vigiar()
    {
        var f = W.GetForegroundWindow();
        W.GetWindowThreadProcessId(f, out var pid);
        if (f != IntPtr.Zero && pid != Environment.ProcessId) ultimaFrente = f;
        LerTeclado(); Sistema.MostrarBarraNativa(false); // o Explorer às vezes traz de volta
        bool cheia = false;
        if (f != IntPtr.Zero && pid != Environment.ProcessId && W.Classe(f) is not ("Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow" or "NanquimSopro") && W.GetWindowRect(f, out var r))
        {
            var m = W.Monitor(f);
            cheia = (m.Flags & 1) != 0 && r.L <= m.Tela.L && r.T <= m.Tela.T && r.R >= m.Tela.R && r.B >= m.Tela.B;
        }
        Esconder(cheia); Mar.Pausar(cheia);
    }

    void Esconder(bool sim)
    {
        if (sim == escondida) return;
        escondida = sim;
        previa.Sumir(); lista.IsOpen = false;
        if (sim) Ir(Estado.Repouso);
        if (!sim) { Show(); Topmost = false; Topmost = true; }
        Mar.Vidro.Forca = sim ? 0 : 1;
        raiz.Mexer().t.Anima(TranslateTransform.YProperty, sim ? 110 : 0, T.Medio, fim: () => { if (escondida) Hide(); });
    }
}

/// <summary>O corpo da gota: retângulo redondo com barriga, luz na borda e, quando há janela atrás, vidro escuro.</summary>
class Vidro : FrameworkElement
{
    static readonly DependencyProperty Peso = DependencyProperty.Register("Peso", typeof(double), typeof(Vidro), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    readonly Brush cheio = T.Tinta(T.Atual.Vidro), quase = T.Tinta("#03808080"); // o mínimo para o Windows entregar o clique
    readonly Pen fio; double w, h;
    public Geometry Contorno { get; private set; } = Geometry.Empty;
    public Vidro()
    {
        static GradientStop G(int p, double o) => new(T.Cor(Primitivo.Claro(p)), o);
        var b = T.Atual.Claro ? new LinearGradientBrush([G(95, 0), new(T.Cor(Primitivo.Escuro(10)), .5), new(T.Cor(Primitivo.Escuro(16)), 1)], 90) : new LinearGradientBrush([G(48, 0), G(12, .45), G(22, 1)], 90);
        b.Freeze(); fio = new Pen(b, 1); fio.Freeze();
    }
    public void Densa(bool sim) => this.Anima(Peso, sim ? 1 : 0, T.Medio);
    /// <summary>Tamanho, raio, barrigas e folga até o pé da janela.</summary>
    public void Ser(double w, double h, double r, double bx, double by, double pe, double onde = 0, double bossa = 0)
    {
        (this.w, this.h) = (w, h); double x0 = (ActualWidth - w) / 2, x1 = x0 + w, y1 = ActualHeight - pe, y0 = y1 - h, cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
        var g = new StreamGeometry(); var cantos = new Size(r, r);
        using (var c = g.Open())
        {
            c.BeginFigure(new(x0 + r, y0 - by * (1 - Math.Pow(1 - 2 * r / w, 2)) - bossa * Math.Exp(-Math.Pow((x0 + r - cx - onde) / 44, 2))), true, true);
            // A mesma conta do sombreador: barriga em parábola mais a bossa em sino.
            const int N = 44; for (int i = 1; i <= N; i++) { double x = x0 + r + (w - 2 * r) * i / N, n = (x - cx) / (w / 2), b = (x - cx - onde) / 44; c.LineTo(new(x, y0 - by * (1 - n * n) - bossa * Math.Exp(-b * b)), true, true); } c.ArcTo(new(x1, y0 + r), cantos, 0, false, SweepDirection.Clockwise, true, true);
            c.QuadraticBezierTo(new(x1 + 2 * bx, cy), new(x1, y1 - r), true, true); c.ArcTo(new(x1 - r, y1), cantos, 0, false, SweepDirection.Clockwise, true, true);
            c.QuadraticBezierTo(new(cx, y1 + by * .5), new(x0 + r, y1), true, true); c.ArcTo(new(x0, y1 - r), cantos, 0, false, SweepDirection.Clockwise, true, true);
            c.QuadraticBezierTo(new(x0 - 2 * bx, cy), new(x0, y0 + r), true, true); c.ArcTo(new(x0 + r, y0), cantos, 0, false, SweepDirection.Clockwise, true, true);
        }
        g.Freeze(); Contorno = g; InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        double p = (double)GetValue(Peso);
        dc.DrawGeometry(quase, null, Contorno);
        if (p > 0) { dc.PushOpacity(p); dc.DrawGeometry(cheio, null, Contorno); dc.Pop(); }
        dc.DrawGeometry(null, fio, Contorno);
    }
}

/// <summary>Miniaturas ao vivo ao passar o mouse num app aberto.</summary>
class Previa : Window
{
    const double Lm = 232, Am = 136, Cab = 34;
    readonly List<IntPtr> thumbs = [];
    readonly DispatcherTimer sumir = new() { Interval = TimeSpan.FromMilliseconds(400) };
    string chave; bool indo;
    // Opacidade das miniaturas, que não são desenhadas pelo WPF.
    static readonly DependencyProperty Nevoa = DependencyProperty.Register("Nevoa", typeof(double), typeof(Previa), new(0.0, (d, e) =>
    {
        var p = new W.THUMB { Flags = 0x4, Opac = (byte)(255 * Math.Clamp((double)e.NewValue, 0, 1)) };
        foreach (var t in ((Previa)d).thumbs) W.DwmUpdateThumbnailProperties(t, ref p);
    }));

    public Previa()
    {
        // Janela comum (sem AllowsTransparency): miniatura do DWM não aparece em janela em camadas.
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; UseLayoutRounding = true;
        SourceInitialized += (_, _) => { this.Estilo(0x80 | 0x08000000); int r = 2; W.DwmSetWindowAttribute(this.H(), 33, ref r, 4); int c = -2; W.DwmSetWindowAttribute(this.H(), 34, ref c, 4); };
        sumir.Tick += (_, _) => { if (!IsMouseOver) Sumir(); };
        MouseEnter += (_, _) => sumir.Stop();
        MouseLeave += (_, _) => SumirLogo();
        Closed += (_, _) => { sumir.Stop(); Limpar(); };
    }

    public void Mostrar(AppRef app, List<Jan> todas, double centro)
    {
        sumir.Stop();
        int cabem = Math.Max(1, (int)((SystemParameters.PrimaryScreenWidth - 40) / (Lm + T.Vao)));
        var jans = todas.Take(cabem).ToList();
        var nova = string.Join(",", jans.Select(j => j.H));
        if (IsVisible && !indo && nova == chave) return;
        bool aberta = IsVisible; double x0 = Left; indo = false;
        chave = nova;
        Limpar();
        Background = T.SolidoFundo;
        var linha = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(T.Vao, T.Vao, 0, T.Vao) };
        foreach (var j in jans)
        {
            var x = new Peca(U.Ico("\uE711", 11), "Fechar ".Tr() + j.Titulo, () => { Janelas.Fechar(j.H, App.Gota.Ativar); Sumir(); }) { Width = Cab, Height = Cab };
            var tit = U.Txt(j.Titulo, 13); tit.Margin = new(10, 0, 6, 0);
            var topo = new DockPanel { Height = Cab, Background = T.Tinta(T.PecaFundo) };
            DockPanel.SetDock(x, Dock.Right); topo.Children.Add(x); topo.Children.Add(tit);
            var corpo = new Peca(new Border { Width = Lm, Height = Am }, j.Titulo, () => { Sumir(); App.Gota.Ativar(j.H); }) { Width = Lm, Height = Am };
            linha.Children.Add(new StackPanel { Width = Lm, Margin = new(0, 0, T.Vao, 0), Children = { topo, corpo } });
        }
        Content = linha;
        Width = jans.Count * (Lm + T.Vao) + T.Vao; Height = Cab + Am + 2 * T.Vao;
        double lx = Math.Clamp(centro - Width / 2, 8, Math.Max(8, SystemParameters.PrimaryScreenWidth - Width - 8));
        if (aberta) this.Anima(LeftProperty, lx, T.Medio, null, x0); else { BeginAnimation(LeftProperty, null); Left = lx; }
        double y = SystemParameters.PrimaryScreenHeight - App.Gota.AltoDoca - Height - 14;
        if (!aberta) { Top = y + 24; Show(); }
        this.Anima(TopProperty, y, T.Medio, de: Top);
        Mov.Cascata(linha.Children.Cast<UIElement>(), 45, 12);
        this.Anima(Nevoa, 1, T.Longo, null, 0);
        for (int i = 0; i < jans.Count; i++)
        {
            if (W.DwmRegisterThumbnail(this.H(), jans[i].H, out var id) != 0) continue;
            thumbs.Add(id);
            W.DwmQueryThumbnailSourceSize(id, out var s);
            if (s.W < 1 || s.H < 1) continue;
            double k = Math.Min((Lm - 16) / s.W, (Am - 16) / s.H), w = s.W * k, h = s.H * k;
            double x = T.Vao + i * (Lm + T.Vao) + (Lm - w) / 2, t = T.Vao + Cab + (Am - h) / 2;
            var p = new W.THUMB { Flags = 0x1 | 0x4 | 0x8, Opac = 0, Visivel = 1, Dest = new((int)(x * T.Dpi), (int)(t * T.Dpi), (int)((x + w) * T.Dpi), (int)((t + h) * T.Dpi)) };
            W.DwmUpdateThumbnailProperties(id, ref p);
        }
    }
    public void SumirLogo() { sumir.Stop(); sumir.Start(); }
    public void Sumir()
    {
        sumir.Stop(); if (!IsVisible || indo) return;
        indo = true;
        this.Anima(Nevoa, 0, T.Curto);
        this.Anima(TopProperty, Top + 18, T.Curto, fim: () => { if (!indo) return; indo = false; Limpar(); Hide(); });
    }
    void Limpar() { foreach (var t in thumbs) W.DwmUnregisterThumbnail(t); thumbs.Clear(); }
}
