using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;
namespace Nanquim;

/// <summary>Música, rede, som e calendário. Entra no lugar das configurações rápidas do Windows.</summary>
class Rapido : StackPanel
{
    readonly Musica musica = new(); readonly Calendario calendario = new() { Height = 300 }; readonly Ficha wifi, blue;
    readonly TextBlock somIco, somTxt; readonly Slider som; readonly Peca mudo;
    bool lendo;

    public Rapido()
    {
        musica.Height = 72; musica.Margin = new(0, 0, 0, 10);

        wifi = new Ficha("\uE701", "Wi-Fi", RadioKind.WiFi, "ms-availablenetworks:", "ms-settings:network-wifi", Pagina.Uri, NomeDaRede);
        blue = new Ficha("\uE702", "Bluetooth", RadioKind.Bluetooth, "ms-settings:bluetooth", "ms-settings:bluetooth", Pagina.Uri, () => "Ligado".Tr());
        var grandes = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, -T.Vao, T.Vao), Children = { wifi, blue } };

        somIco = U.Ico("\uE767", 18); somTxt = U.Txt("", T.TxtM, peso: FontWeights.SemiBold); somTxt.Width = 34; somTxt.TextAlignment = TextAlignment.Right;
        mudo = new Peca(somIco, "Silenciar".Tr(), () => { Volume.Mudo(!Volume.Ler().mudo); LerSom(); }) { Width = 48, Height = 48 };
        var saida = new Peca(U.Ico("\uE76C", 14), "Saídas de som".Tr(), () => Pagina.Uri("ms-settings:sound")) { Width = 40, Height = 48, ToolTip = "Escolher a saída de som".Tr() };
        som = new Slider { Maximum = 100, SmallChange = 2, LargeChange = 10, IsMoveToPointEnabled = true, Style = (Style)Application.Current.Resources["Cursor"], FocusVisualStyle = (Style)Application.Current.Resources["FocoPeca"], VerticalAlignment = VerticalAlignment.Center, Margin = new(6, 0, 6, 0), Height = 32, Cursor = Cursors.Hand };
        AutomationProperties.SetName(som, "Volume");
        som.ValueChanged += (_, _) => { if (lendo) return; int v = (int)Math.Round(som.Value); Volume.Por(v); if (v > 0) Volume.Mudo(false); LerSom(); };
        var linha = new DockPanel { Height = 48, Margin = new(0, 0, 0, T.Vao) };
        linha.MouseWheel += (_, e) => som.Value += e.Delta > 0 ? 2 : -2;
        DockPanel.SetDock(mudo, Dock.Left); DockPanel.SetDock(saida, Dock.Right); DockPanel.SetDock(somTxt, Dock.Right);
        foreach (var e in new UIElement[] { mudo, saida, somTxt, som }) linha.Children.Add(e);

        // O que não coube aqui continua a um clique, no painel do próprio Windows.
        var pe = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, -T.Vao, 0), Children = {
            Pagina.Pe("\uE713", "Configurações".Tr(), () => Pagina.Uri("ms-settings:")), Pagina.Pe("\uE8A7", "Painel do Windows".Tr(), () => { Pagina.Fechar(); W.Teclas(0x5B, 'A'); }) } };

        foreach (var e in new UIElement[] { musica, grandes, linha, Pagina.Risco(), calendario, Pagina.Risco(), pe }) Children.Add(e);
    }
    public void Ler() { LerSom(); wifi.Ler(); blue.Ler(); calendario.Hoje(); _ = musica.Ler(); }

    void LerSom()
    {
        var (v, calado) = Volume.Ler();
        lendo = true; try { if (!som.IsMouseCaptureWithin) som.Value = Math.Max(0, v); } finally { lendo = false; }
        som.IsEnabled = mudo.IsEnabled = v >= 0; som.Opacity = calado ? .4 : 1;
        somIco.Trocar(Volume.Icone(v, calado)); somTxt.Text = v < 0 ? "" : v.ToString();
        AutomationProperties.SetName(mudo, calado ? "Ativar o som".Tr() : "Silenciar".Tr());
    }

    static string NomeDaRede() => NetworkInformation.GetConnectionProfiles().FirstOrDefault(p => p.IsWlanConnectionProfile && p.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None)?.ProfileName ?? "Não conectado".Tr();

    /// <summary>Um rádio do computador: o corpo liga e desliga, a seta abre a lista. Ligado = bloco invertido.</summary>
    class Ficha : Grid
    {
        readonly RadioKind tipo; readonly string nome; readonly Func<string> ligado;
        readonly TextBlock ico, tit, sub, seta; readonly Peca corpo, lado; Radio radio; bool ocupado, negado; bool? visto;

        public Ficha(string g, string nome, RadioKind tipo, string lista, string ajustes, Action<string> abrir, Func<string> ligado)
        {
            this.nome = nome; this.tipo = tipo; this.ligado = ligado; Height = 64; Margin = new(0, 0, T.Vao, 0);
            ico = U.Ico(g, 20); tit = U.Txt(nome, T.TxtM, peso: FontWeights.SemiBold); sub = U.Txt("", T.TxtP, T.TextoSuave); seta = U.Ico("\uE76C", 13);
            var tx = U.Coluna(1, tit, sub); tx.VerticalAlignment = VerticalAlignment.Center; tx.Margin = new(12, 0, 0, 0);
            var d = new DockPanel(); DockPanel.SetDock(ico, Dock.Left); d.Children.Add(ico); d.Children.Add(tx);
            corpo = new Peca(d, nome, async () =>
            {
                if (radio == null) { abrir(ajustes); return; } // sem permissão ou sem o aparelho: quem resolve é o Windows
                if (ocupado) return;
                ocupado = true;
                try { await radio.SetStateAsync(radio.State == RadioState.On ? RadioState.Off : RadioState.On); }
                finally { ocupado = false; }
                Ler();
            }) { HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new(14, 0, 44, 0) };
            lado = new Peca(seta, "Ver ".Tr() + nome, () => abrir(lista)) { Margin = new(4), ToolTip = tipo == RadioKind.WiFi ? "Ver as redes".Tr() : "Ver os aparelhos".Tr() };
            ColumnDefinitions.Add(new()); ColumnDefinitions.Add(new() { Width = new(44) });
            Children.Add(corpo.Em(0, 0, 2)); Children.Add(lado.Em(1, 0));
            Pintar(false, "");
        }

        public async void Ler()
        {
            if (ocupado) return;
            ocupado = true;
            try
            {
                if (radio == null && !negado)
                {
                    negado = await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed;
                    if (!negado) radio = (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == tipo);
                }
                bool on = radio?.State == RadioState.On;
                Pintar(on, on ? ligado() : radio == null ? "Abrir ajustes".Tr() : "Desligado".Tr());
            }
            catch (Exception e) { Registro.Erro(nome, e); negado = true; }
            finally { ocupado = false; }
        }

        void Pintar(bool on, string texto)
        {
            sub.Trocar(texto); AutomationProperties.SetName(corpo, $"{nome}, {texto}");
            if (visto == on) return;
            var cor = on ? T.SobreDestaque : T.Texto;
            ico.Foreground = tit.Foreground = seta.Foreground = cor; sub.Foreground = on ? T.SobreDestaque : T.TextoSuave;
            corpo.Cores(on ? T.Atual.Destaque : T.Atual.Trilho, on ? T.Atual.TextoSuave : T.PecaAtiva); lado.Cores(T.PecaFundo, "#50808080");
            if (visto != null) ico.Gelatina();
            visto = on;
        }
    }
}
