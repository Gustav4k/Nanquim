using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Nanquim;

/// <summary>O que uma versão publicada traz. As notas são o texto da própria página da versão no GitHub.</summary>
record Versao(Version Numero, List<string> Novo, List<string> Consertos, string Endereco, string Sha, long Bytes)
{
    /// <summary>Nulo quando não há instalador que dê para conferir: sem a impressão digital nada é instalado.</summary>
    public static Versao Ler(string json)
    {
        using var d = JsonDocument.Parse(json); var r = d.RootElement;
        if (!Version.TryParse(r.GetProperty("tag_name").GetString()?.TrimStart('v'), out var n)) return null;
        foreach (var a in r.GetProperty("assets").EnumerateArray())
        {
            string nome = a.GetProperty("name").GetString(), url = a.GetProperty("browser_download_url").GetString(), sha = a.TryGetProperty("digest", out var g) ? g.GetString() : null;
            if (!nome.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !url.StartsWith(Atualizacao.Repo + "/releases/download/") || sha?.StartsWith("sha256:") != true) continue;
            var (novo, consertos) = Notas(r.GetProperty("body").GetString() ?? "");
            return new(n, novo, consertos, url, sha[7..], a.GetProperty("size").GetInt64());
        }
        return null;
    }

    /// <summary>Itens com traço, separados pelo título em que estão. Item sem título conta como novidade.
    /// Os itens em inglês vêm com + no lugar do traço: as versões até a 2.4.2 os ignoram.</summary>
    public static (List<string> novo, List<string> consertos) Notas(string texto)
    {
        bool ingles = Lingua.Ingles && Regex.IsMatch(texto, @"^\s*\+ ", RegexOptions.Multiline);
        var novo = new List<string>(); var consertos = new List<string>(); var onde = novo;
        foreach (var l in texto.Split('\n').Select(x => x.Trim()))
        {
            if (l.StartsWith('#')) onde = Regex.IsMatch(l, "corre[çc]|consert|corrigid|bug|resolvid|fix", RegexOptions.IgnoreCase) ? consertos : novo;
            else if (l.Length > 2 && (ingles ? l[0] == '+' : l[0] is '-' or '*') && l[1] == ' ') onde.Add(Regex.Replace(Regex.Replace(l[2..].Trim(), @"\[([^\]]+)\]\([^)]*\)", "$1"), @"\*\*|`", ""));
        }
        return (novo, consertos);
    }
}

/// <summary>Pergunta ao GitHub se saiu versão nova, mostra o aviso e instala quando a pessoa pede. Nada é baixado antes disso.</summary>
static class Atualizacao
{
    public const string Repo = "https://github.com/Gustav4k/Nanquim";
    public static readonly Version Minha = Limpa(Assembly.GetExecutingAssembly().GetName().Version);
    static Version Limpa(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(10), DefaultRequestHeaders = { { "User-Agent", "Nanquim" } } };
    static Versao pronta; public static Versao Disponivel { get; private set; } // continua valendo depois de adiada
    static AvisoVersao aviso; static bool vendo; static DateTime proxima;

    public static void Ligar()
    {
        App.Relogio(60, () => { if (DateTime.Now >= proxima) _ = Procurar(); }); App.Relogio(15, Mostrar); _ = Procurar();
    }

    /// <summary>Devolve o que dizer à pessoa quando foi ela que pediu.</summary>
    public static async Task<string> Procurar(bool pedido = false)
    {
        if (vendo) return "Procurando".Tr();
        vendo = true; proxima = DateTime.Now.AddMinutes(30);
        try
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var v = Versao.Ler(await http.GetStringAsync("https://api.github.com/repos/Gustav4k/Nanquim/releases/latest", prazo.Token));
            if (v == null || Limpa(v.Numero) <= Minha)
            {
                // O instalador da última vez não serve mais. Se ainda estiver terminando, sai na próxima consulta.
                App.Tentar("limpar instaladores", () => { foreach (var a in Directory.GetFiles(Config.Pasta, "Nanquim-Setup*")) File.Delete(a); });
                return "Você já tem a mais nova".Tr();
            }
            Disponivel = v;
            // Deixou para depois: volta amanhã, ou antes se sair outra mais nova.
            if (!pedido && Config.Atual.AdiadaVersao == v.Numero.ToString() && DateTime.Now < Config.Atual.AdiadaAte) return "";
            pronta = v; Mostrar(); return "Saiu a ".Tr() + v.Numero;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        { proxima = DateTime.Now.AddMinutes(5); Registro.Nota("atualização: " + e.Message); return "Sem resposta do GitHub"; }
        finally { vendo = false; }
    }

    public static void Fingir() => Disponivel = new(new(9, 9, 9), [], [], "", "", 1); // só para as fotos
    /// <summary>A pessoa resolveu instalar a que tinha adiado.</summary>
    public static void Retomar() { Registro.Nota("atualização: retomada nos Ajustes"); pronta = Disponivel; App.Gota?.Recolher(); Mostrar(); }

    /// <summary>Com jogo em tela cheia ou uma página aberta, espera a vez.</summary>
    public static void Mostrar()
    {
        if (aviso != null && App.Gota != null) aviso.Visibility = App.Gota.Escondida ? Visibility.Hidden : Visibility.Visible;
        if (pronta == null || Balao.Abertos > 0 || App.Gota is not { Escondida: false, PaginaAberta: null }) return;
        var v = pronta; aviso = new AvisoVersao(v); aviso.Closed += (_, _) => aviso = null; aviso.Show(); Registro.Nota("atualização: aviso da " + v.Numero);
    }

    public static void Adiar(Versao v) { pronta = null; Config.Atual.AdiadaVersao = v.Numero.ToString(); Config.Atual.AdiadaAte = DateTime.Now.AddDays(1); Config.Salvar(); }

    /// <summary>Baixa, confere e entrega ao instalador, que fecha o Nanquim, troca os arquivos e o abre de novo.</summary>
    public static async Task Instalar(Versao v, Action<double> andou)
    {
        var arq = Path.Combine(Config.Pasta, $"Nanquim-Setup-{v.Numero}.exe");
        using var parado = new CancellationTokenSource(); void Espera() => parado.CancelAfter(TimeSpan.FromSeconds(30)); Espera(); // a internet caiu no meio: desiste e deixa tentar de novo
        using (var r = await http.GetAsync(v.Endereco, HttpCompletionOption.ResponseHeadersRead, parado.Token))
        {
            r.EnsureSuccessStatusCode(); using var de = await r.Content.ReadAsStreamAsync(); using var para = File.Create(arq);
            var b = new byte[1 << 17]; long lidos = 0; int n;
            while ((n = await de.ReadAsync(b, parado.Token)) > 0) { Espera(); await para.WriteAsync(b.AsMemory(0, n)); andou((double)(lidos += n) / v.Bytes); }
        }
        if (!await Confere(arq, v.Sha)) { File.Delete(arq); throw new InvalidDataException("o arquivo chegou diferente do publicado"); }
        Process.Start(new ProcessStartInfo(arq, "/S /ABRIR") { UseShellExecute = false })?.Dispose();
    }
    public static async Task<bool> Confere(string arq, string sha) { using var f = File.OpenRead(arq); return Convert.ToHexString(await SHA256.HashDataAsync(f)).Equals(sha, StringComparison.OrdinalIgnoreCase); }
}

/// <summary>O aviso: o que há de novo, o que foi consertado, instalar ou deixar para depois.</summary>
class AvisoVersao : Balao
{
    readonly TextBlock estado; readonly Border cheio; readonly Peca instalar, depois;
    public AvisoVersao(Versao v)
    {
        Title = "Atualização do Nanquim".Tr(); AutomationProperties.SetName(this, "Saiu o Nanquim ".Tr() + v.Numero);
        var marca = new Marca(30, T.Texto);
        var topo = U.Linha(16, marca, U.Coluna(1, U.Txt("Nanquim " + v.Numero, 24, peso: FontWeights.SemiBold, grande: true), U.Txt("Saiu uma versão nova. Você está na {0}.".Tr(Atualizacao.Minha), 13, T.TextoSuave)));
        var notas = new StackPanel { Margin = new(0, 0, 8, 0) }; var partes = new List<UIElement> { topo };
        void Parte(string titulo, List<string> l)
        {
            if (l.Count == 0) return;
            var t = U.Txt(titulo, 14, peso: FontWeights.SemiBold); t.Margin = new(0, 18, 0, 2); notas.Children.Add(t); partes.Add(t);
            foreach (var s in l)
            {
                var ponto = new Border { Width = 5, Height = 5, CornerRadius = new(3), Background = T.TextoSuave, VerticalAlignment = VerticalAlignment.Top, Margin = new(2, 8, 11, 0) }; DockPanel.SetDock(ponto, Dock.Left);
                var x = U.Txt(s, 14); x.TextWrapping = TextWrapping.Wrap; x.TextTrimming = TextTrimming.None; x.LineHeight = 20;
                var d = new DockPanel { Margin = new(0, 6, 0, 0), Children = { ponto, x } }; notas.Children.Add(d); partes.Add(d);
            }
        }
        Parte("O que há de novo".Tr(), v.Novo); Parte("O que foi corrigido".Tr(), v.Consertos);
        if (notas.Children.Count == 0) Parte("O que há de novo".Tr(), ["Melhorias gerais".Tr()]);

        estado = U.Txt("O Nanquim fecha, se atualiza e abre de novo sozinho.".Tr(), 13, T.TextoSuave); estado.TextWrapping = TextWrapping.Wrap; estado.Margin = new(0, 18, 0, 10);
        cheio = new Border { Height = 4, CornerRadius = new(2), Background = T.Destaque, HorizontalAlignment = HorizontalAlignment.Stretch, RenderTransformOrigin = new(0, .5), RenderTransform = new ScaleTransform(0, 1) };
        var trilho = new Border { Height = 4, CornerRadius = new(2), Background = T.Trilho, Child = cheio, Margin = new(0, 0, 0, 12), Visibility = Visibility.Collapsed };
        var rotulo = Rotulo("Instalar agora".Tr()); rotulo.Foreground = T.Tinta(T.Atual.SobreDestaque);
        depois = new Peca(Rotulo("Deixar para depois".Tr()), "Deixar para depois".Tr(), () => { Atualizacao.Adiar(v); Sumir(); }, T.PecaHover, T.PecaAtiva) { Height = 48, Margin = new(0, 0, T.Vao, 0), ToolTip = "Lembro de novo amanhã. Enquanto isso, ela espera no topo dos Ajustes.".Tr() };
        instalar = new Peca(rotulo, "Instalar agora".Tr(), null, T.Atual.Destaque, T.Atual.Destaque) { Height = 48 };
        instalar.Click += async (_, _) =>
        {
            instalar.IsEnabled = depois.IsEnabled = false; instalar.Opacity = depois.Opacity = .5; trilho.Visibility = Visibility.Visible; int antes = -1;
            try
            {
                await Atualizacao.Instalar(v, f => { int p = (int)(f * 100); if (p == antes) return; antes = p; estado.Text = "Baixando, {0}%".Tr(p); ((ScaleTransform)cheio.RenderTransform).Anima(ScaleTransform.ScaleXProperty, Math.Min(1, f), T.Curto); });
                estado.Text = "Instalando. A barra do Windows aparece por alguns segundos até o Nanquim voltar.".Tr();
            }
            catch (Exception e)
            {
                Registro.Erro("atualizar", e); trilho.Visibility = Visibility.Collapsed; instalar.IsEnabled = depois.IsEnabled = true; instalar.Opacity = depois.Opacity = 1;
                estado.Text = e is InvalidDataException ? "O arquivo chegou com defeito e foi descartado. Tente de novo.".Tr() : "Não consegui baixar. Veja a internet e tente de novo.".Tr(); rotulo.Text = "Tentar de novo".Tr();
            }
        };
        var botoes = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Children = { depois, instalar } };
        partes.Add(botoes);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && depois.IsEnabled) { Atualizacao.Adiar(v); Sumir(); e.Handled = true; } };
        Montar(marca, partes, topo, new Rolo { Content = notas, MaxHeight = 320 }, estado, trilho, botoes);
    }
}

/// <summary>Uma janelinha que sobe do pé da tela, por cima da gota. Não rouba o teclado de ninguém.</summary>
abstract class Balao : Window
{
    public static int Abertos { get; private set; }
    Border caixa; bool saindo;
    protected Balao()
    {
        U.Preparar(this, 460, 600); Topmost = true; ShowActivated = false; SizeToContent = SizeToContent.Height;
        SourceInitialized += (_, _) => { Abertos++; this.Estilo(0x80); }; Closed += (_, _) => Abertos--;
        SizeChanged += (_, _) => { if (T.Retrato) return; Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2; Top = SystemParameters.PrimaryScreenHeight - ActualHeight - 84; };
    }
    protected static TextBlock Rotulo(string s) { var t = U.Txt(s, 14, peso: FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
    protected void Montar(Marca marca, params UIElement[] tudo) => Montar(marca, [.. tudo], tudo);
    protected void Montar(Marca marca, List<UIElement> cascata, params UIElement[] tudo)
    {
        var pilha = new StackPanel(); foreach (var e in tudo) pilha.Children.Add(e);
        caixa = new Border { Background = T.Tinta(T.Atual.Solido), BorderThickness = new(1), CornerRadius = new(T.RaioGota), Padding = new(26, 24, 26, 24), Margin = new(10), Child = pilha };
        caixa.SetResourceReference(Border.BorderBrushProperty, "Menu.Borda"); Content = caixa;
        Loaded += (_, _) =>
        {
            var (s, t) = caixa.Mexer(); caixa.RenderTransformOrigin = new(.5, 1); caixa.Anima(OpacityProperty, 1, T.Medio, null, 0);
            s.Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, .82); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, U.Mola, .6); t.Anima(TranslateTransform.YProperty, 0, T.Longo, null, 40);
            Mov.Cascata(cascata, 40, 18, 120); marca.Ondular();
        };
    }
    protected void Sumir()
    {
        if (saindo) return; saindo = true; var (s, t) = caixa.Mexer();
        s.Anima(ScaleTransform.ScaleXProperty, .85, T.Medio); s.Anima(ScaleTransform.ScaleYProperty, .7, T.Medio); t.Anima(TranslateTransform.YProperty, 50, T.Medio); caixa.Anima(OpacityProperty, 0, T.Medio, fim: Close);
    }
}
