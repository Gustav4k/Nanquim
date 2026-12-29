using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace Nanquim;

static class U
{
    public static readonly IEasingFunction Sai = new QuinticEase { EasingMode = EasingMode.EaseOut };
    public static readonly IEasingFunction Mola = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .3 };

    public static TextBlock Txt(string s, double tam, Brush cor = null, FontWeight? peso = null, bool grande = false) => new()
    {
        Text = s, FontSize = tam, Foreground = cor ?? T.Texto, FontFamily = grande || tam >= 20 ? T.FonteGrande : T.Fonte, FontWeight = peso ?? FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
    };
    public static TextBlock Ico(string g, double tam, Brush cor = null) => new()
    { Text = g, FontFamily = T.FonteIcone, FontSize = tam, Foreground = cor ?? T.Texto, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };

    public static StackPanel Linha(double vao, params UIElement[] f) => Pilha(Orientation.Horizontal, vao, f);
    public static StackPanel Coluna(double vao, params UIElement[] f) => Pilha(Orientation.Vertical, vao, f);
    static StackPanel Pilha(Orientation o, double vao, UIElement[] f)
    {
        var p = new StackPanel { Orientation = o };
        foreach (var e in f)
        {
            if (p.Children.Count > 0 && e is FrameworkElement x) x.Margin = o == Orientation.Horizontal ? new(vao, 0, 0, 0) : new(0, vao, 0, 0);
            p.Children.Add(e);
        }
        return p;
    }
    public static T0 Em<T0>(this T0 e, int col, int lin, int cs = 1, int ls = 1) where T0 : UIElement
    { Grid.SetColumn(e, col); Grid.SetRow(e, lin); Grid.SetColumnSpan(e, cs); Grid.SetRowSpan(e, ls); return e; }

    public static void Anima(this IAnimatable a, DependencyProperty p, double para, TimeSpan d, IEasingFunction e = null, double? de = null, TimeSpan? espera = null, Action fim = null, int? fps = null)
    {
        // Com espera, o valor inicial precisa valer já; senão o elemento pisca pronto antes de entrar.
        if (de is { } v0 && espera > TimeSpan.Zero) { a.BeginAnimation(p, null); ((DependencyObject)a).SetValue(p, v0); }
        var x = new DoubleAnimation { To = para, From = de, Duration = d, EasingFunction = e ?? Sai, BeginTime = espera ?? TimeSpan.Zero };
        if (fps != null) Timeline.SetDesiredFrameRate(x, fps); // o que se repete sem parar não precisa de 144 quadros
        if (fim != null) x.Completed += (_, _) => fim();
        a.BeginAnimation(p, x);
    }

    public static (ScaleTransform s, TranslateTransform t) Mexer(this UIElement e)
    {
        if (e.RenderTransform is TransformGroup g && g.Children.Count == 3) return ((ScaleTransform)g.Children[0], (TranslateTransform)g.Children[2]);
        var (s, t) = (new ScaleTransform(), new TranslateTransform());
        e.RenderTransform = new TransformGroup { Children = { s, new RotateTransform(), t } };
        e.RenderTransformOrigin = new(.5, .5);
        return (s, t);
    }

    public static RotateTransform Giro(this UIElement e) { e.Mexer(); return (RotateTransform)((TransformGroup)e.RenderTransform).Children[1]; }

    public static int MenusAbertos; // com um menu aberto a gota não encolhe
    public static ContextMenu Menu(params (string nome, Action faz)[] itens)
    {
        var m = new ContextMenu();
        var olho = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) }; bool escolheu = false;
        // A barra não toma o foco, então o WPF não fica sabendo do clique em outro programa: quem fecha somos nós.
        int[] teclas = [1, 2, 4, 0x1B]; var apertado = new bool[4]; IntPtr frente = IntPtr.Zero;
        static bool Nossa(IntPtr h) { W.GetWindowThreadProcessId(h, out var pid); return pid == Environment.ProcessId; }
        olho.Tick += (_, _) =>
        {
            bool fora = false; W.GetCursorPos(out var p);
            for (int i = 0; i < 4; i++)
            {
                int e = W.GetAsyncKeyState(teclas[i]); bool agora = (e & 0x8000) != 0, novo = !apertado[i] && (agora || (e & 1) != 0); apertado[i] = agora;
                if (novo && (i == 3 || !Dentro(m, p))) fora = true;
            }
            var f = W.GetForegroundWindow(); if (f != frente) { fora |= f != IntPtr.Zero && !Nossa(f); frente = f; }
            if (fora) m.IsOpen = false;
        };
        m.Opened += (_, _) => { MenusAbertos++; frente = W.GetForegroundWindow(); for (int i = 0; i < 4; i++) apertado[i] = (W.GetAsyncKeyState(teclas[i]) & 0x8000) != 0; olho.Start(); };
        m.Closed += async (_, _) => { MenusAbertos--; olho.Stop(); await Task.Delay(120); if (!escolheu && Nossa(W.GetForegroundWindow())) App.Gota?.Devolver(); };
        foreach (var (n, f) in itens)
        {
            var i = new MenuItem { Header = new TextBlock { Text = n, MaxWidth = 340, TextTrimming = TextTrimming.CharacterEllipsis } };
            i.Click += (_, _) => { escolheu = true; App.Tentar(n, f); };
            m.Items.Add(i);
        }
        return m;
    }

    static bool Dentro(ContextMenu m, W.POINT p)
    {
        if (PresentationSource.FromVisual(m) == null) return false;
        Point a = m.PointToScreen(new()), b = m.PointToScreen(new(m.ActualWidth, m.ActualHeight));
        return p.X >= a.X && p.X < b.X && p.Y >= a.Y && p.Y < b.Y;
    }

    public static Window Janela(double w, double h) => Preparar(new Window(), w, h);
    public static T0 Preparar<T0>(T0 j, double w, double h) where T0 : Window
    {
        j.WindowStyle = WindowStyle.None; j.AllowsTransparency = true; j.Background = Brushes.Transparent; j.ResizeMode = ResizeMode.NoResize;
        j.ShowInTaskbar = false; j.Width = w; j.Height = h; j.UseLayoutRounding = true; j.WindowStartupLocation = WindowStartupLocation.Manual;
        TextOptions.SetTextRenderingMode(j, TextRenderingMode.Grayscale);
        TextOptions.SetTextFormattingMode(j, TextFormattingMode.Ideal);
        j.FontFamily = T.Fonte;
        return j;
    }
    public static IntPtr H(this Window w) => new WindowInteropHelper(w).Handle;
    public static void Estilo(this Window w, long mais) => W.SetWindowLongPtr(w.H(), -20, (IntPtr)((long)W.GetWindowLongPtr(w.H(), -20) | mais));
}

/// <summary>A peça clicável de tudo. Estados: normal, hover, pressionada, foco, ativa.</summary>
class Peca : Button
{
    readonly SolidColorBrush fundo; readonly RadialGradientBrush luz;
    string cor; string hover;
    static ControlTemplate modelo;
    static ControlTemplate Molde()
    {
        if (modelo != null) return modelo;
        var b = new FrameworkElementFactory(typeof(Border));
        b.SetValue(Border.CornerRadiusProperty, new CornerRadius(T.RaioPeca));
        b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var c = new FrameworkElementFactory(typeof(ContentPresenter));
        c.SetBinding(MarginProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        c.SetBinding(HorizontalAlignmentProperty, new System.Windows.Data.Binding("HorizontalContentAlignment") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        c.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        // Segunda camada, por cima do fundo: a mancha que enche a peça (pincel em BorderBrush).
        var l = new FrameworkElementFactory(typeof(Border));
        l.SetValue(Border.CornerRadiusProperty, new CornerRadius(T.RaioPeca));
        l.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        l.AppendChild(c); b.AppendChild(l);
        return modelo = new ControlTemplate(typeof(Button)) { VisualTree = b };
    }

    public Peca(UIElement dentro, string nome, Action clique, string corFundo = null, string corHover = null)
    {
        cor = corFundo ?? T.PecaFundo; hover = corHover ?? T.PecaHover;
        fundo = new SolidColorBrush(T.Cor(cor));
        // Uma mancha de borda firme: cresce de onde o mouse entrou e escoa por onde ele saiu.
        luz = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, RadiusX = 0, RadiusY = 0 }; Mancha(hover);
        BorderBrush = luz; Background = fundo; Template = Molde(); Content = dentro; Cursor = Cursors.Hand; Focusable = true;
        FocusVisualStyle = (Style)Application.Current.Resources["FocoPeca"];
        AutomationProperties.SetName(this, nome);
        if (clique != null) Click += (_, _) => App.Tentar(nome, clique);
        MouseEnter += (_, e) => { luz.Center = luz.GradientOrigin = e.GetPosition(this); Encher(Alcance, T.Longo); Mov.Icone(Content)?.Gelatina(.14); };
        MouseLeave += (_, e) => { luz.Center = luz.GradientOrigin = e.GetPosition(this); Encher(0, T.Medio); };
        GotKeyboardFocus += (_, _) => { if (!IsMouseOver) luz.Center = luz.GradientOrigin = new(ActualWidth / 2, ActualHeight / 2); };
        Click += (_, _) => { fundo.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(T.Cor(T.Atual.Ativo), T.Cor(cor), T.Longo)); };
        PreviewMouseLeftButtonDown += (_, _) => { var (s, _) = this.Mexer(); s.Anima(ScaleTransform.ScaleXProperty, 1.03, T.Curto); s.Anima(ScaleTransform.ScaleYProperty, .88, T.Curto); };
        void Solta() { var (s, _) = this.Mexer(); s.Anima(ScaleTransform.ScaleXProperty, 1, T.Medio, U.Mola); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Medio, U.Mola); }
        PreviewMouseLeftButtonUp += (_, _) => Solta();
        LostMouseCapture += (_, _) => Solta();
    }
    double Alcance => Math.Sqrt(ActualWidth * ActualWidth + ActualHeight * ActualHeight) * 1.08;
    void Encher(double r, TimeSpan d) { luz.Anima(RadialGradientBrush.RadiusXProperty, r, d); luz.Anima(RadialGradientBrush.RadiusYProperty, r, d); }
    void Mancha(string h) { var c = T.Cor(h); var nada = Color.FromArgb(0, c.R, c.G, c.B); luz.GradientStops = [new(c, 0), new(c, .93), new(nada, 1)]; }
    public void Cores(string normal, string aoPassar)
    {
        cor = normal; if (hover != aoPassar) Mancha(hover = aoPassar);
        fundo.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(T.Cor(cor), T.Medio));
    }
}
