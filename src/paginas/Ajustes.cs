using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>Matéria, letra, o que vai escrito na água e o comportamento. Tudo vale na hora.</summary>
class Ajustes : Pagina
{
    readonly List<UIElement> partes = []; readonly Dictionary<string, Border> quadros = [];
    readonly Situacao situacao = new(); readonly TextBlock qual = U.Txt("", T.TxtM, T.SobreDestaque, FontWeights.SemiBold); readonly Peca pendente;
    public Ajustes() : base("ajustes")
    {
        pendente = new Peca(qual, "Instalar atualização", Atualizacao.Retomar, T.Atual.Destaque, T.Atual.Destaque) { Height = 52, Margin = new(0, 0, 0, 4), Visibility = Visibility.Collapsed };
        Padding = new(14, 14, 10, 2); var cfg = Config.Atual;
        var temas = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, -T.Vao, 0) };
        foreach (var t in Tema.Todos)
        {
            bool este = t.Id == T.Atual.Id;
            var q = quadros[t.Id] = new Border { Height = 104, CornerRadius = new(T.RaioPeca - 3), Background = T.Trilho, BorderBrush = este ? T.Destaque : T.Trilho, BorderThickness = new(este ? 2 : 1), Margin = new(4, 4, 4, 0) };
            var f = U.Txt(t.Frase, T.TxtP, T.TextoSuave); var tx = U.Coluna(1, U.Txt(t.Nome, 16, T.Texto, FontWeights.SemiBold), f); tx.Margin = new(10, 7, 6, 9);
            temas.Children.Add(new Peca(new StackPanel { Children = { q, tx } }, "Tema " + t.Nome + (este ? ", em uso" : ""), () => App.TrocarTema(t.Id)) { HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new(0, 0, T.Vao, 0), ToolTip = t.Frase });
        }

        var letras = Opcoes(Escrita.Todas.Select(l => (l.Id, l.Nome, (UIElement)new Amostra(l))), () => cfg.Letra, v => { cfg.Letra = v; Escrita.Reler(); }, "Letra ", 92);
        var efeitos = Opcoes([("escorrer", "Escorrer", null), ("redemoinho", "Redemoinho", null), ("windows", "Do Windows", null)], () => cfg.Efeito, v => { cfg.Efeito = v; Sistema.AnimacaoNativa(v == "windows"); }, "Ao minimizar: ", 44);

        var escritos = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new(0, 0, -T.Vao, -T.Vao) };
        foreach (var (id, nome) in Escrita.Escritos)
            escritos.Children.Add(Liga(nome, "", () => cfg.Escritos.Contains(id), v => { if (v) cfg.Escritos.Add(id); else cfg.Escritos.Remove(id); Escrita.Reler(); }, new(0, 0, T.Vao, T.Vao)));

        var cidade = Campo("Cidade", cfg.Cidade, 60, v => { if (v == "" || v == cfg.Cidade) return; cfg.Cidade = v; Config.Salvar(); _ = Clima.Buscar(); });
        var nota = Campo("Nota", cfg.Nota, 400, v => { if (v == cfg.Nota) return; cfg.Nota = v; Config.Salvar(); Escrita.Reler(); });
        nota.ToolTip = "Escreva e tecle Enter: a nota aparece na água";
        escritos.Children.Add(new Peca(U.Linha(10, U.Ico("\uE72C", 15), U.Txt("Outro desenho", T.TxtM)), "Outro desenho", App.OutroDesenho) { Height = 46, Margin = new(0, 0, T.Vao, T.Vao), ToolTip = "Todo dia nasce um novo; este botão adianta" });

        var liga = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new(0, 0, -T.Vao, -T.Vao) }; Thickness m = new(0, 0, T.Vao, T.Vao);
        foreach (var e in new[] {
            Liga("Tinta na área de trabalho", "Desligada, volta o seu papel de parede", () => cfg.TrocarPapel, v => { cfg.TrocarPapel = v; App.Remontar(); }, m),
            Liga("Tinta calma", "Só a correnteza, sem reagir a nada", () => cfg.TintaCalma, v => Mar.Calmo = cfg.TintaCalma = v, m),
            Liga("Doca sempre aberta", "A gota não encolhe quando o mouse sai", () => cfg.DocaFixa, v => { cfg.DocaFixa = v; App.Remontar(); }, m),
            Liga("Ícones em preto e branco", "A cor aparece no app em uso", () => cfg.IconesPB, v => { cfg.IconesPB = v; App.Remontar(); }, m),
            Liga("Esconder ícones da área de trabalho", "Nada é apagado: voltam ao desligar", () => cfg.EsconderIcones, v => { cfg.EsconderIcones = v; App.Remontar(); }, m),
            Liga("Contorno nas janelas", "Mais forte na janela em uso", () => cfg.Bordas, v => { cfg.Bordas = v; Sistema.PintarBordas(v ? T.Atual : null); }, m),
            Liga("Abrir junto com o Windows", "", () => Sistema.IniciaComWindows, v => Sistema.IniciaComWindows = v, m),
            new Peca(U.Txt("Voltar ao Windows original", T.TxtM, peso: FontWeights.SemiBold), "Voltar ao Windows original", App.Sair) { Height = 58, Margin = m, ToolTip = "Ctrl+Alt+Q faz o mesmo de qualquer lugar" } }) liga.Children.Add(e);

        var campos = new Grid { Margin = new(0, T.Vao, 0, 0) }; campos.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); campos.ColumnDefinitions.Add(new() { Width = new(T.Vao) }); campos.ColumnDefinitions.Add(new() { Width = new(2, GridUnitType.Star) });
        campos.Children.Add(cidade.Em(0, 0)); campos.Children.Add(nota.Em(2, 0));
        var acha = U.Txt("Procurar atualização", T.TxtM, peso: FontWeights.SemiBold);
        var versao = new Peca(U.Coluna(1, acha, U.Txt($"Você está na {Atualizacao.Minha}", T.TxtP, T.TextoSuave)), "Procurar atualização", async () => { acha.Trocar("Procurando"); var r = await Atualizacao.Procurar(true); acha.Trocar(r); if (r.StartsWith("Saiu")) { App.Gota.Recolher(); Atualizacao.Mostrar(); } }) { Height = 58, Margin = m };
        liga.Children.Add(versao);
        partes.AddRange([pendente, Titulo("Situação do PC"), situacao, Titulo("Matéria"), temas, Titulo("Letra da hora"), letras, Titulo("Escrito na água"), escritos, campos, Titulo("Ao minimizar uma janela"), efeitos, Titulo("Comportamento"), liga]);
        var p = new StackPanel { Margin = new(0, 0, 4, 8) }; foreach (var e in partes) p.Children.Add(e);
        Child = new Rolo { Content = p }; Cada(2, () => { situacao.Ler(); Pendente(); }); // a resposta do GitHub pode chegar com a tela aberta
    }

    void Pendente()
    {
        var v = Atualizacao.Disponivel; pendente.Visibility = v == null ? Visibility.Collapsed : Visibility.Visible;
        if (v != null) { qual.Text = $"Instalar o Nanquim {v.Numero}"; AutomationProperties.SetName(pendente, qual.Text); }
    }

    public override void AoAbrir()
    {
        situacao.Ler(); Pendente();
        Mov.Cascata(partes.Take(8), 40, 26, 60);
        if (quadros["noite"].Background is ImageBrush) return;
        int s = Papel.Semente, w = W.GetSystemMetrics(0), h = W.GetSystemMetrics(1);
        Task.Run(() => App.Tentar("miniaturas", () =>
        {
            foreach (var t in Tema.Todos)
            {
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 420; b.UriSource = new(Papel.Arquivo(t, s, w, h)); b.EndInit(); b.Freeze();
                App.Ui(() => { quadros[t.Id].Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; quadros[t.Id].Foco(16, 0, T.Longo); });
            }
        }));
    }

    static System.Windows.Controls.Primitives.UniformGrid Opcoes(IEnumerable<(string id, string nome, UIElement amostra)> ops, Func<string> ler, Action<string> por, string prefixo, double alto)
    {
        var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, -T.Vao, 0) }; var todas = new List<(string id, Peca p)>();
        void Marcar() { foreach (var (id, p) in todas) { bool on = ler() == id; p.Cores(on ? T.PecaAtiva : T.Atual.Hover, T.PecaAtiva); AutomationProperties.SetName(p, prefixo + id + (on ? ", em uso" : "")); } }
        foreach (var (id, nome, am) in ops)
        {
            var t = U.Txt(nome, am == null ? T.TxtM : T.TxtP, am == null ? T.Texto : T.TextoSuave, am == null ? FontWeights.SemiBold : null); t.HorizontalAlignment = HorizontalAlignment.Center;
            var p = new Peca(am == null ? t : U.Coluna(6, am, t), prefixo + nome, () => { por(id); Config.Salvar(); Marcar(); }) { Height = alto, Margin = new(0, 0, T.Vao, 0) };
            todas.Add((id, p)); g.Children.Add(p);
        }
        Marcar(); return g;
    }

    /// <summary>A hora na letra oferecida.</summary>
    class Amostra : FrameworkElement
    {
        readonly Escrita.Letra l; public Amostra(Escrita.Letra l) { this.l = l; Width = 120; Height = 44; HorizontalAlignment = HorizontalAlignment.Center; }
        protected override void OnRender(DrawingContext dc) => Escrita.Miniatura(dc, l, ActualWidth, ActualHeight, T.Texto);
    }

    static Border Campo(string nome, string valor, int max, Action<string> pronto)
    {
        var c = new TextBox { Text = valor, MaxLength = max, Background = Brushes.Transparent, BorderThickness = new(0), FontFamily = T.Fonte, FontSize = 15, Foreground = T.Texto, CaretBrush = T.Texto, VerticalContentAlignment = VerticalAlignment.Center, SelectionBrush = T.TextoSuave };
        AutomationProperties.SetName(c, nome); c.LostKeyboardFocus += (_, _) => pronto(c.Text.Trim()); c.KeyDown += (_, e) => { if (e.Key == Key.Enter) pronto(c.Text.Trim()); };
        var r = U.Txt(nome, T.TxtM, T.TextoSuave); r.Margin = new(0, 0, 12, 0); var d = new DockPanel(); DockPanel.SetDock(r, Dock.Left); d.Children.Add(r); d.Children.Add(c);
        return new Border { Background = T.Trilho, Height = 46, Padding = new(14, 0, 14, 0), Child = d, CornerRadius = new(T.RaioPeca) };
    }

    static Border Titulo(string s)
    {
        var t = U.Txt(s, T.TxtM, T.TextoSuave); t.Margin = new(10, 6, 0, 0);
        return new Border { Height = 34, Child = t };
    }

    static Peca Liga(string nome, string sub, Func<bool> ler, Action<bool> por, Thickness margem)
    {
        var bola = new Border { Width = 18, Height = 18, CornerRadius = new(9), HorizontalAlignment = HorizontalAlignment.Left, Margin = new(3) }; var (est, tr) = bola.Mexer(); SolidColorBrush cTrilho = new(T.Cor(T.Atual.Trilho)), cBola = new(T.Cor(T.Atual.TextoSuave)); bola.Background = cBola;
        var trilho = new Border { Width = 44, Height = 24, Child = bola, CornerRadius = new(12), VerticalAlignment = VerticalAlignment.Center };
        var tx = U.Coluna(1, U.Txt(nome, T.TxtM)); tx.VerticalAlignment = VerticalAlignment.Center;
        if (sub != "") tx.Children.Add(U.Txt(sub, T.TxtP, T.TextoSuave));
        var d = new DockPanel(); DockPanel.SetDock(trilho, Dock.Right); d.Children.Add(trilho); d.Children.Add(tx);
        Peca p = null;
        void Ver()
        {
            bool on = ler(); trilho.Background = cTrilho;
            cTrilho.BeginAnimation(SolidColorBrush.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(T.Cor(on ? T.Atual.Destaque : T.Atual.Trilho), T.Medio)); cBola.BeginAnimation(SolidColorBrush.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(T.Cor(on ? T.Atual.SobreDestaque : T.Atual.TextoSuave), T.Medio));
            if (bola.IsLoaded) est.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, 1.9);
            tr.Anima(TranslateTransform.XProperty, on ? 20 : 0, T.Medio, U.Mola); if (p != null) AutomationProperties.SetName(p, nome + (on ? ", ligado" : ", desligado"));
        }
        p = new Peca(d, nome, () => { por(!ler()); Config.Salvar(); Ver(); }) { HorizontalContentAlignment = HorizontalAlignment.Stretch, Height = sub == "" ? 46 : 58, Padding = new(12, 0, 12, 0), Margin = margem };
        Ver();
        return p;
    }
}
