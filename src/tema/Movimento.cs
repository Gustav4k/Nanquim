using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>Relógio das animações contínuas: 20 quadros por segundo, parado quando a área de trabalho está coberta.</summary>
static class Vivo
{
    static readonly DispatcherTimer rel = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(50) };
    static readonly System.Diagnostics.Stopwatch crono = System.Diagnostics.Stopwatch.StartNew();
    static event Action Mesa;
    public static double S => crono.Elapsed.TotalSeconds;
    static Vivo() => rel.Tick += (_, _) => Mesa?.Invoke();

    /// <summary>Chama a cada quadro enquanto o elemento estiver na tela.</summary>
    public static void Pulsar(FrameworkElement e, Action a)
    {
        void Liga(object _, RoutedEventArgs __) { Mesa -= a; Mesa += a; }
        e.Loaded += Liga; e.Unloaded += (_, _) => Mesa -= a;
        if (e.IsLoaded) Mesa += a;
    }
    /// <summary>Só enquanto o mouse estiver em cima.</summary>
    public static void PulsarNoMouse(FrameworkElement alvo, Action a) { alvo.MouseEnter += (_, _) => { Mesa -= a; Mesa += a; }; alvo.MouseLeave += (_, _) => Mesa -= a; alvo.Unloaded += (_, _) => Mesa -= a; }
    public static void Descoberta(bool sim) { sim &= SystemParameters.ClientAreaAnimation; if (sim != rel.IsEnabled) rel.IsEnabled = sim; }
}

static class Mov
{
    // Número que conta até o valor novo.
    static readonly DependencyProperty Num = DependencyProperty.RegisterAttached("Num", typeof(double), typeof(Mov), new(0.0, (d, e) => { if (d is TextBlock t) t.Text = string.Format((string)t.GetValue(Fmt) ?? "{0:0}", (double)e.NewValue); }));
    static readonly DependencyProperty Fmt = DependencyProperty.RegisterAttached("Fmt", typeof(string), typeof(Mov));
    public static void Contar(this TextBlock t, double para, string formato)
    {
        t.SetValue(Fmt, formato);
        if (t.Text == "") t.Text = string.Format(formato, 0);
        t.Anima(Num, para, T.Longo, fps: 25);
    }

    /// <summary>Sai de foco ou volta ao foco, como coisa vista através da água.</summary>
    public static void Foco(this UIElement e, double de, double para, TimeSpan d, TimeSpan? espera = null)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var b = new BlurEffect { Radius = de, RenderingBias = RenderingBias.Performance }; e.Effect = b;
        b.Anima(BlurEffect.RadiusProperty, para, d, null, de, espera, () => { if (para == 0 && e.Effect == b) e.Effect = null; });
    }

    // O texto velho se desmancha na água e o novo se junta. Trocas seguidas só atualizam o destino.
    static readonly DependencyProperty Destino = DependencyProperty.RegisterAttached("Destino", typeof(string), typeof(Mov));
    public static void Trocar(this TextBlock t, string novo)
    {
        if ((string)t.GetValue(Destino) is { } indo) { if (indo != novo) t.SetValue(Destino, novo); return; }
        if (t.Text == novo) return;
        if (t.Text == "" || !t.IsLoaded) { t.Text = novo; return; }
        t.SetValue(Destino, novo); double r = Math.Clamp(t.FontSize * .5, 6, 16);
        t.Foco(0, r, T.Curto);
        t.Anima(UIElement.OpacityProperty, .15, T.Curto, fim: () =>
        {
            t.Text = (string)t.GetValue(Destino); t.ClearValue(Destino);
            t.Foco(r, 0, T.Medio); t.Anima(UIElement.OpacityProperty, 1, T.Medio);
        });
    }

    /// <summary>Entrada em sequência: cada parte condensa no lugar, de longe para perto. Poucas ganham desfoque.</summary>
    public static void Cascata(IEnumerable<UIElement> es, double passo = 28, double longe = 16, double comeco = 0)
    {
        var l = es.ToList(); double z = 1 + Math.Min(.22, longe / 110);
        for (int i = 0; i < l.Count; i++)
        {
            var e = l[i]; var esp = TimeSpan.FromMilliseconds(comeco + passo * i); var (s, _) = e.Mexer();
            s.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, null, z, esp); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, null, z, esp);
            if (l.Count <= 10) e.Foco(14, 0, T.Medio, esp);
            e.Anima(UIElement.OpacityProperty, 1, T.Medio, null, 0, esp);
        }
    }

    /// <summary>Gelatina: achata, estica e assenta. A força diz quanto.</summary>
    public static void Gelatina(this UIElement e, double forca = .18, Action fim = null)
    {
        if (!SystemParameters.ClientAreaAnimation) { fim?.Invoke(); return; }
        var (s, _) = e.Mexer(); double[] v = [1, -.7, .4, -.18, 0];
        DoubleAnimationUsingKeyFrames K(double lado)
        {
            var k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(680) };
            for (int i = 0; i < v.Length; i++) k.KeyFrames.Add(new EasingDoubleKeyFrame(1 + lado * forca * v[i], KeyTime.FromPercent((i + .7) / (v.Length - .3)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            return k;
        }
        var y = K(-1); if (fim != null) y.Completed += (_, _) => fim();
        s.BeginAnimation(ScaleTransform.ScaleXProperty, K(1)); s.BeginAnimation(ScaleTransform.ScaleYProperty, y);
    }

    public static TextBlock Icone(object c) => c switch
    {
        TextBlock t when t.FontFamily == T.FonteIcone => t,
        Panel p => p.Children.Cast<object>().Select(Icone).FirstOrDefault(x => x != null),
        _ => null,
    };
}

/// <summary>Rolagem que desliza até o lugar.</summary>
class Rolo : ScrollViewer
{
    static readonly DependencyProperty Pos = DependencyProperty.Register("Pos", typeof(double), typeof(Rolo), new(0.0, (d, e) => ((Rolo)d).ScrollToVerticalOffset((double)e.NewValue)));
    double alvo;
    public Rolo() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto; Focusable = false; }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        e.Handled = true;
        bool parado = Math.Abs(alvo - VerticalOffset) < 1 || !HasAnimatedProperties;
        alvo = Math.Clamp((parado ? VerticalOffset : alvo) - e.Delta * 1.1, 0, ScrollableHeight);
        this.Anima(Pos, alvo, T.Medio, null, VerticalOffset, fim: () =>
        {
            if (Math.Abs(alvo - VerticalOffset) >= 1) return;
            SetValue(Pos, alvo); BeginAnimation(Pos, null); // sem guardar o valor antes, soltar a animação levava a página ao topo
        });
    }
}

/// <summary>Texto que corre de lado quando não cabe.</summary>
class Letreiro : Canvas
{
    readonly TextBlock a, b; readonly TranslateTransform x = new(); double larg, desde;
    public Letreiro(double tam, FontWeight peso)
    {
        ClipToBounds = true; a = U.Txt("", tam, peso: peso); b = U.Txt("", tam, peso: peso);
        a.TextTrimming = b.TextTrimming = TextTrimming.None; a.RenderTransform = b.RenderTransform = x;
        Children.Add(a); Children.Add(b); Height = tam * 1.4;
        Vivo.Pulsar(this, () => { double t = Vivo.S - desde - 2; x.X = larg <= ActualWidth || t < 0 ? 0 : -(t * 30 % (larg + 48)); });
        SizeChanged += (_, _) => Medir();
    }
    void Medir() { a.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); larg = a.DesiredSize.Width; SetLeft(b, larg + 48); b.Visibility = larg > ActualWidth ? Visibility.Visible : Visibility.Hidden; desde = Vivo.S; x.X = 0; }
    public string Texto { set { a.Text = b.Text = value; Medir(); this.Anima(OpacityProperty, 1, T.Longo, null, 0); } }
}

/// <summary>Barrinhas de som enquanto a música toca.</summary>
class Ondas : FrameworkElement
{
    public bool Tocando; double forca; readonly Brush cor = T.TextoSuave;
    public Ondas() { Width = 18; Height = 14; VerticalAlignment = VerticalAlignment.Center; Vivo.Pulsar(this, () => { if (!Tocando && forca < .01) return; forca += ((Tocando ? 1 : 0) - forca) * .15; InvalidateVisual(); }); }
    protected override void OnRender(DrawingContext dc)
    {
        for (int i = 0; i < 4; i++)
        {
            double h = 3 + forca * 11 * Math.Abs(Math.Sin(Vivo.S * (3.1 + i * 1.3) + i) * Math.Cos(Vivo.S * (1.7 + i * .6)));
            dc.DrawRoundedRectangle(cor, null, new Rect(i * 5, Height - h, 3, h), 1.5, 1.5);
        }
    }
}
