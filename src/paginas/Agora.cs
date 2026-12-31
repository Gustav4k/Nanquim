using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
namespace Nanquim;

class Calendario : Border
{
    int desvio; DateTime dia; Border deHoje;
    public Calendario() { Child = Dentro(); MouseEnter += (_, _) => deHoje?.Gelatina(); }
    readonly Grid dias = new() { Margin = new(0, 0, -2, -2) }; readonly TextBlock mes = U.Txt("", T.TxtG, T.Texto, FontWeights.SemiBold);
    UIElement Dentro()
    {
        for (int i = 0; i < 7; i++) { dias.ColumnDefinitions.Add(new()); dias.RowDefinitions.Add(new()); }
        Peca B(string g, string n, int d) => new(U.Ico(g, 12), n, () => { int de = desvio; desvio = d == 0 ? 0 : desvio + d; Encher(); if (de != desvio) Virar(desvio > de ? 1 : -1); }) { Width = 40, Height = 44 };
        var topo = new DockPanel { Height = 44, Margin = new(0, 0, 0, T.Vao) };
        var pr = B("\uE76C", "Próximo mês".Tr(), 1); var an = B("\uE76B", "Mês anterior".Tr(), -1); var hoje = B("\uE787", "Mês atual".Tr(), 0);
        foreach (var b in new[] { pr, an, hoje }) { DockPanel.SetDock(b, Dock.Right); topo.Children.Add(b); }
        mes.Foreground = T.Texto; mes.Margin = new(12, 0, 0, 0); topo.Children.Add(mes);
        var tudo = new DockPanel(); DockPanel.SetDock(topo, Dock.Top); tudo.Children.Add(topo); tudo.Children.Add(dias);
        Encher();
        return tudo;
    }
    // O mês entra pelo lado para onde se andou, semana por semana.
    void Virar(int lado)
    {
        foreach (UIElement e in dias.Children)
        {
            int l = Grid.GetRow(e); if (l == 0) continue;
            var esp = TimeSpan.FromMilliseconds(l * 28);
            e.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, U.Mola, lado * 46, esp); e.Anima(OpacityProperty, 1, T.Medio, null, 0, esp);
        }
    }
    /// <summary>Chamado ao abrir: volta para hoje.</summary>
    public void Hoje() { if (desvio != 0 || dia != DateTime.Today) { desvio = 0; Encher(); } }
    void Encher()
    {
        dia = DateTime.Today;
        var m = new DateTime(dia.Year, dia.Month, 1).AddMonths(desvio);
        var nome = m.ToString("MMMM yyyy", Lingua.Cultura); mes.Trocar(char.ToUpper(nome[0]) + nome[1..]);
        dias.Children.Clear();
        for (int i = 0; i < 7; i++)
        {
            var t = U.Txt("DSTQQSS".Tr()[i].ToString(), T.TxtP, T.TextoSuave); t.HorizontalAlignment = HorizontalAlignment.Center;
            dias.Children.Add(new Border { Background = Brushes.Transparent, Margin = new(0, 0, i == 6 ? 2 : 0, 2), Child = t }.Em(i, 0));
        }
        var ini = m.AddDays(-(int)m.DayOfWeek);
        for (int i = 0; i < 42; i++)
        {
            var d = ini.AddDays(i); bool hoje = d == dia, fora = d.Month != m.Month;
            var t = U.Txt(d.Day.ToString(), T.TxtM, hoje ? T.SobreDestaque : fora ? T.TextoSuave : T.Texto, hoje ? FontWeights.Bold : FontWeights.Normal); t.HorizontalAlignment = HorizontalAlignment.Center;
            if (fora) t.Opacity = .6;
            var q = new Border { Background = hoje ? T.Destaque : Brushes.Transparent, CornerRadius = new(16), Width = 32, Height = 32, Child = t }.Em(i % 7, 1 + i / 7);
            dias.Children.Add(q);
            if (hoje) { deHoje = q; q.Gelatina(); }
        }
    }
}

/// <summary>O que toca agora, em qualquer app.</summary>
class Musica : Border
{
    public Musica() { Child = Dentro(); }
    public Func<Task> Ler;
    GlobalSystemMediaTransportControlsSessionManager ger; string faixa; bool lendo;
    UIElement Dentro()
    {
        var capa = new Border { Width = 72, CornerRadius = new(T.RaioPeca), Background = T.Trilho }; var vazio = T.Trilho;
        var disco = U.Ico("\uE8D6", 30, T.TextoSuave); capa.Child = disco;
        var tit = new Letreiro(T.TxtG, FontWeights.SemiBold) { Texto = "Nada tocando".Tr() }; var ondas = new Ondas(); var art = U.Txt("Dê play em qualquer app".Tr(), T.TxtP + 1, T.TextoSuave);
        var toca = U.Ico("\uE768", 18);
        Peca B(TextBlock i, string n, Func<GlobalSystemMediaTransportControlsSession, Windows.Foundation.IAsyncOperation<bool>> f) =>
            new(i, n, async () => { if (ger?.GetCurrentSession() is { } s) { await f(s); await Ler(); } }) { Width = 44, Height = 44 };
        var bot = U.Linha(T.Vao, B(U.Ico("\uE892", 14), "Anterior".Tr(), s => s.TrySkipPreviousAsync()), B(toca, "Tocar ou pausar".Tr(), s => s.TryTogglePlayPauseAsync()), B(U.Ico("\uE893", 14), "Próxima".Tr(), s => s.TrySkipNextAsync()));
        var txt = U.Coluna(3, tit, U.Linha(8, ondas, art)); txt.VerticalAlignment = VerticalAlignment.Center; txt.Margin = new(12, 0, 8, 0);
        var meio = new Border { Child = txt }; meio.Margin = new(T.Vao, 0, T.Vao, 0);
        var d = new DockPanel(); DockPanel.SetDock(capa, Dock.Left); DockPanel.SetDock(bot, Dock.Right);
        d.Children.Add(capa); d.Children.Add(bot); d.Children.Add(meio);

        Ler = LerJa; async Task LerJa()
        {
            if (lendo) return; lendo = true;
            try
            {
                ger ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                var s = ger.GetCurrentSession();
                var p = s == null ? null : await s.TryGetMediaPropertiesAsync();
                ondas.Tocando = s?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                toca.Trocar(ondas.Tocando ? "\uE769" : "\uE768");
                var nova = p == null ? "" : p.Title + "|" + p.Artist + "|" + (p.Thumbnail != null);
                if (nova == faixa) return;
                faixa = nova;
                tit.Texto = p == null ? "Nada tocando".Tr() : p.Title; art.Trocar(p == null ? "Dê play em qualquer app".Tr() : p.Artist);
                BitmapImage b = null;
                if (p?.Thumbnail != null)
                {
                    using var r = await p.Thumbnail.OpenReadAsync(); using var ms = new MemoryStream(); await r.AsStreamForRead().CopyToAsync(ms); ms.Position = 0;
                    b = new(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = 192; b.StreamSource = ms; b.EndInit(); b.Freeze();
                }
                capa.Child = b == null ? disco : null; capa.Background = b == null ? vazio : new ImageBrush(b) { Stretch = Stretch.UniformToFill };
                capa.Gelatina(); capa.Anima(OpacityProperty, 1, T.Longo, null, 0);
            }
            catch (Exception e) when (e is COMException or NotSupportedException or IOException or FileFormatException) { ger = null; faixa = null; Registro.Nota("música: " + e.Message); } // o serviço de mídia pode ter reiniciado: pede outro
            finally { lendo = false; }
        }
        return d;
    }
}

