using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>Todos os apps e a busca.</summary>
class Apps : Pagina
{
    const int Cols = 8;
    readonly TextBox busca; readonly TextBlock dica, titulo; readonly WrapPanel grade = new() { ItemWidth = T.Celula + T.Vao, ItemHeight = T.Celula + T.Vao };
    readonly Rolo rolo; readonly TextBlock lupa; readonly List<(Peca p, Action abrir)> pecas = [];
    readonly Marca marca; readonly System.Windows.Controls.Primitives.UniformGrid pe;
    readonly List<(string id, string nome, Peca p, TextBlock t)> abas = []; string aba = "todos";
    int marcado; string listada;

    public Apps() : base("apps")
    {
        Padding = new(14, 14, 10, 2);
        busca = new TextBox
        {
            Background = Brushes.Transparent, BorderThickness = new(0), FontSize = 20, FontFamily = T.FonteGrande, Foreground = T.Texto,
            CaretBrush = T.Texto, SelectionBrush = T.TextoSuave, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null,
        };
        System.Windows.Automation.AutomationProperties.SetName(busca, "Procurar apps".Tr());
        dica = U.Txt("Procurar apps".Tr(), 20, T.TextoSuave); dica.IsHitTestVisible = false; dica.Margin = new(3, 0, 0, 0);
        marca = new Marca(22, T.Texto); lupa = U.Ico("\uE721", 18, T.TextoSuave); lupa.Margin = new(0, 0, 14, 0); DockPanel.SetDock(lupa, Dock.Left);
        var campo = new Border { Background = T.Trilho, CornerRadius = new(T.RaioPeca), Padding = new(18, 0, 18, 0), Child = new DockPanel { Children = { lupa, new Grid { Children = { dica, busca } } } } };
        var topo = new DockPanel { Height = 52, Margin = new(0, 0, 0, T.Vao) };
        marca.Margin = new(16, 0, 18, 0);
        DockPanel.SetDock(marca, Dock.Left); topo.Children.Add(marca); topo.Children.Add(campo);

        titulo = U.Txt("", T.TxtP, T.TextoSuave); titulo.Margin = new(16, 0, 16, 0); titulo.HorizontalAlignment = HorizontalAlignment.Right;
        var faixa = new DockPanel { Height = 36, Margin = new(0, 0, 0, T.Vao) };
        foreach (var (id, nome) in new[] { ("todos", "Todos".Tr()) }.Concat(Tipos.Todos).Select(x => (x.Item1, x.Item2.Tr())))
        {
            var t = U.Txt(nome, 13, peso: FontWeights.SemiBold); var p = new Peca(t, nome, () => { busca.Text = ""; Aba(id); }) { Height = 36, Padding = new(14, 0, 14, 0), Margin = new(0, 0, T.Vao, 0) };
            abas.Add((id, nome, p, t)); faixa.Children.Add(p);
        }
        faixa.Children.Add(titulo);
        rolo = new Rolo { Content = grade };

        Peca Pe(string ico, string nome, Action a) => new(U.Linha(10, U.Ico(ico, 15), U.Txt(nome, 13)), nome, a) { Height = 48 };
        // Desligar e reiniciar pedem um segundo clique.
        Peca Duas(string ico, string nome, Action a)
        {
            Peca p = null; var t = U.Txt(nome, 13); bool certo = false;
            p = new(U.Linha(10, U.Ico(ico, 16), t), nome, () => { if (certo) { a(); return; } certo = true; t.Trocar("Confirmar".Tr()); p.Cores(T.PecaAtiva, T.PecaAtiva); }) { Height = 48 };
            void Volta() { certo = false; t.Trocar(nome); p.Cores(T.PecaFundo, T.PecaHover); }
            p.MouseLeave += (_, _) => Volta(); IsVisibleChanged += (_, _) => Volta();
            return p;
        }
        pe = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, T.Vao, -T.Vao, 0) };
        foreach (var b in new[] {
            Pe("\uE72E", "Bloquear".Tr(), () => { Fechar(); W.LockWorkStation(); }), Pe("\uE708", "Suspender".Tr(), () => { Fechar(); W.SetSuspendState(false, false, false); }),
            Duas("\uE777", "Reiniciar".Tr(), () => Sistema.Desligar(true)), Duas("\uE7E8", "Desligar".Tr(), () => Sistema.Desligar(false)) })
        { b.Margin = new(0, 0, T.Vao, 0); pe.Children.Add(b); }

        var tudo = new DockPanel();
        DockPanel.SetDock(topo, Dock.Top); DockPanel.SetDock(faixa, Dock.Top); DockPanel.SetDock(pe, Dock.Bottom);
        tudo.Children.Add(topo); tudo.Children.Add(faixa); tudo.Children.Add(pe); tudo.Children.Add(rolo);
        Child = tudo;

        busca.TextChanged += (_, _) => { dica.Anima(OpacityProperty, busca.Text == "" ? 1 : 0, T.Curto); dica.Mexer().t.Anima(TranslateTransform.XProperty, busca.Text == "" ? 0 : 14, T.Medio); Listar();
            if (IsVisible) { lupa.Gelatina(); Mov.Cascata(pecas.Take(Cols * 5).Select(x => (UIElement)x.p), 14, 12); } };
        PreviewKeyDown += Tecla;
        // Pronto antes do primeiro clique.
        Dispatcher.BeginInvoke(Listar, DispatcherPriority.ApplicationIdle);
    }

    public override void AoAbrir()
    {
        busca.Text = ""; aba = "todos"; Listar();
        Catalogo.Atualizar(() => { if (IsVisible) Listar(); });
        busca.Focus(); Dispatcher.BeginInvoke(() => busca.Focus(), DispatcherPriority.Input); marca.Ondular();
        rolo.ScrollToTop(); Mov.Cascata(pe.Children.Cast<UIElement>(), 40, 18, 160); busca.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, null, 24);
        // Os ícones assentam em diagonal, de baixo para cima, por onde a gota cresce.
        for (int i = 0; i < Math.Min(pecas.Count, Cols * 5); i++)
        {
            var (s, _) = pecas[i].p.Mexer(); var e = TimeSpan.FromMilliseconds(60 + (Math.Abs(i % Cols - 3.5) + 4 - i / Cols) * 22);
            s.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, .4, e); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, U.Mola, .4, e);
        }
    }

    static string Limpo(string s) => new([.. s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(char.ToLowerInvariant)]);

    /// <summary>0 = não combina. Começo do nome vence começo de palavra, que vence meio.</summary>
    public static int Nota(string nome, string q)
    {
        nome = Limpo(nome); q = Limpo(q).Trim();
        if (q == "") return 1;
        if (nome.StartsWith(q)) return 100;
        if (nome.Contains(" " + q)) return 60;
        return nome.Contains(q) ? 30 : 0;
    }

    void Aba(string id)
    {
        double lado = abas.FindIndex(x => x.id == id) >= abas.FindIndex(x => x.id == aba) ? 1 : -1; aba = id; Listar(); rolo.ScrollToTop(); busca.Focus();
        grade.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, de: 40 * lado); grade.Anima(OpacityProperty, 1, T.Medio, de: 0);
    }

    void Listar()
    {
        var usos = Config.Atual.Usos; var q = busca.Text.Trim();
        var l = Catalogo.Apps.Select(a => (a, n: Nota(a.Nome, q))).Where(x => x.n > 0)
            .OrderByDescending(x => q == "" ? 0 : x.n + Math.Min(20, usos.GetValueOrDefault(x.a.Id))).Select(x => x.a).ToList();
        if (q == "") { var f = l.Where(a => usos.ContainsKey(a.Id)).OrderByDescending(a => usos[a.Id]).Take(Cols).ToList(); l = [.. f, .. l.Except(f)]; }
        // A busca procura em tudo, em qualquer aba.
        foreach (var (id, nome, p, t) in abas)
        {
            int n = id == "todos" ? Catalogo.Apps.Count : Catalogo.Apps.Count(a => Tipos.De(a) == id); bool on = id == (q == "" ? aba : "todos");
            t.Text = $"{nome}  {n}"; p.Cores(on ? T.PecaAtiva : T.PecaFundo, on ? T.PecaAtiva : T.PecaHover); System.Windows.Automation.AutomationProperties.SetName(p, "{0}, {1} apps".Tr(nome, n) + (on ? ", em uso".Tr() : ""));
        }
        if (q == "" && aba != "todos") l = [.. l.Where(a => Tipos.De(a) == aba)];
        titulo.Trocar(q == "" ? l.Count == 0 && aba != "todos" ? "Vazio. Botão direito num app o move para cá".Tr() : "Os mais usados primeiro".Tr() : l.Count == 1 ? "1 app encontrado".Tr() : "{0} apps encontrados".Tr(l.Count));
        // A mesma lista de antes não é refeita: abrir de novo sai na hora.
        var chave = Catalogo.Trocas + "|" + q + "|" + aba + "|" + string.Join('|', l.Select(a => a.Id)); if (chave == listada && pecas.Count > 0) { Marcar(q == "" ? -1 : 0); return; }
        listada = chave; grade.Children.Clear(); pecas.Clear();
        foreach (var a in q == "" ? l : l.Take(36)) Por(Peca(a), () => { Fechar(); Catalogo.Abrir(a); }, a);
        if (q == "" && aba == "jogos") Por(Celula(U.Ico("\uE710", 28, T.Texto), "Adicionar jogo".Tr()), Adicionar);
        if (q != "") Por(Celula(U.Ico("\uE721", 28, T.Texto), "Buscar na web".Tr()), () => { Fechar(); Process.Start(new ProcessStartInfo("https://www.google.com/search?q=" + System.Uri.EscapeDataString(q)) { UseShellExecute = true }); });
        Marcar(q == "" ? -1 : 0);
    }

    /// <summary>Para o jogo que veio numa pasta solta, sem atalho nem instalador.</summary>
    void Adicionar()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Escolha o arquivo que abre o jogo".Tr(), Filter = "Programas (*.exe)|*.exe".Tr() };
        if (d.ShowDialog() == true)
        {
            var c = Config.Atual; var exe = d.FileName; var app = Catalogo.Apps.FirstOrDefault(a => string.Equals(a.Exe, exe, StringComparison.OrdinalIgnoreCase)) ?? new AppRef(Catalogo.NomeDoExe(exe), exe, exe);
            if (!Catalogo.Apps.Contains(app) && !c.Extras.Contains(app)) c.Extras.Add(app);
            c.Categorias[app.Id] = "jogos"; Config.Salvar();
        }
        Catalogo.Reler(() => { App.Gota.Abrir("apps"); Aba("jogos"); });
    }

    static (UIElement, string) Peca(AppRef a)
    {
        var img = new Image { Width = 40, Height = 40 };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        Catalogo.Icone(a, b => img.Source = b);
        return Celula(img, a.Nome);
    }
    static (UIElement, string) Celula(FrameworkElement ico, string nome)
    {
        var t = U.Txt(nome, T.TxtP, cor: T.Texto); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.Width = 88; t.Height = 33; t.VerticalAlignment = VerticalAlignment.Top;
        ico.Height = 38;
        return (U.Coluna(4, ico, t), nome);
    }
    void Por((UIElement e, string nome) c, Action abrir, AppRef app = null)
    {
        var p = new Peca(c.e, c.nome, abrir) { Width = T.Celula, Height = T.Celula, Margin = new(0, 0, T.Vao, T.Vao), HorizontalAlignment = HorizontalAlignment.Left, ToolTip = c.nome };
        // O ícone escolhido salta para fora enquanto o lançador fecha.
        p.Click += (_, _) => { if (c.e is Panel x && x.Children[0] is { } i) { var (s, _) = i.Mexer(); s.Anima(ScaleTransform.ScaleXProperty, 1.9, T.Medio); s.Anima(ScaleTransform.ScaleYProperty, 1.9, T.Medio); i.Anima(OpacityProperty, 0, T.Medio); } };
        p.MouseEnter += (_, _) => { if (c.e is Panel x) x.Children[0].Gelatina(); };
        if (app != null) p.ContextMenuOpening += (_, e) => { e.Handled = true; Opcoes(p, app, abrir); };
        if (app != null) p.ContextMenu = new ContextMenu(); // sem um próprio, o botão direito abriria o da gota
        grade.Children.Add(p); pecas.Add((p, abrir));
    }

    // O que o Windows oferece para este app, com o nosso jeito de abrir e de fixar.
    void Opcoes(Peca p, AppRef a, Action abrir) => Catalogo.Opcoes(a, l =>
    {
        if (!p.IsVisible) return;
        var m = U.Menu([("Abrir".Tr(), abrir), App.Gota.Fixacao(a), .. Tipos.Todos.Where(t => t.id != Tipos.De(a)).Select(t => ("Mover para ".Tr() + t.nome.Tr(), (Action)(() => { Config.Atual.Categorias[a.Id] = t.id; Config.Salvar(); Listar(); }))),
            .. Config.Atual.Extras.Contains(a) ? new[] { ("Tirar da lista".Tr(), (Action)(() => { Config.Atual.Extras.Remove(a); Config.Salvar(); Catalogo.Reler(Listar); })) } : [], .. l.Select(n => (n, (Action)(() => { Fechar(); Catalogo.Fazer(a, n); })))]);
        m.PlacementTarget = p; if (!p.IsMouseOver) m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true;
    });

    void Marcar(int i)
    {
        if (marcado >= 0 && marcado < pecas.Count) pecas[marcado].p.Cores(T.PecaFundo, T.PecaHover);
        marcado = i < 0 ? -1 : Math.Clamp(i, 0, Math.Max(0, pecas.Count - 1));
        if (marcado < 0 || pecas.Count == 0) return;
        pecas[marcado].p.Cores(T.PecaHover, T.PecaHover);
        pecas[marcado].p.BringIntoView();
        if (IsVisible) pecas[marcado].p.Gelatina();
    }

    void Tecla(object s, KeyEventArgs e)
    {
        int? d = e.Key switch { Key.Down => marcado < 0 ? 0 : marcado + Cols, Key.Up => marcado - Cols, Key.Right when marcado >= 0 => marcado + 1, Key.Left when marcado > 0 => marcado - 1, _ => null };
        if (e.Key == Key.Escape) { Fechar(); e.Handled = true; }
        else if (e.Key == Key.Enter && busca.IsKeyboardFocused && pecas.Count > 0) { pecas[Math.Max(0, marcado)].abrir(); e.Handled = true; }
        else if (d is { } i && busca.IsKeyboardFocused) { Marcar(Math.Max(0, i)); e.Handled = true; }
    }
}
