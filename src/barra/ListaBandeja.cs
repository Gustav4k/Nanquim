using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>
/// Os apps escondidos perto do relógio. Não é um menu do WPF: aquele fecha assim que outro programa recebe o foco, e o menu de cada app
/// é uma janela do próprio app. Esta fica aberta atrás dele e só sai com clique fora, Esc ou quando a pessoa abre outra janela.
/// </summary>
class ListaBandeja : Popup
{
    readonly StackPanel pilha = new(); readonly UIElement seta; readonly Border caixa;
    readonly DispatcherTimer olho = new() { Interval = TimeSpan.FromMilliseconds(40) };
    string chave; bool lendo, soFechar; DateTime lido;
    readonly bool[] apertado = new bool[4]; static readonly int[] teclas = [1, 2, 4, 0x1B];
    // O menu do app que está na tela: as janelas que ele abriu depois do clique.
    uint dono; HashSet<IntPtr> havia = []; List<RECT> menu = []; IntPtr frente, ultima, icone; uint clicado; Peca marcada;

    public ListaBandeja(UIElement seta)
    {
        this.seta = seta; PlacementTarget = seta; Placement = PlacementMode.Top; VerticalOffset = -10; AllowsTransparency = true; StaysOpen = true;
        caixa = new Border { BorderThickness = new(1), Padding = new(5), MinWidth = 200, Child = new Rolo { Content = pilha, MaxHeight = SystemParameters.PrimaryScreenHeight * .7 } };
        caixa.SetResourceReference(Border.BackgroundProperty, "Menu.Fundo"); caixa.SetResourceReference(Border.BorderBrushProperty, "Menu.Borda"); caixa.SetResourceReference(Border.CornerRadiusProperty, "Raio.Menu");
        Child = caixa;
        // Clique na lista não tira o foco do app, então o menu dele precisa ser dispensado por nós.
        caixa.PreviewMouseDown += (_, _) => { if (soFechar = menu.Count > 0) Dispensar(); };
        olho.Tick += (_, _) => App.Tentar("lista da bandeja", Olhar);
        Opened += (_, _) => { U.MenusAbertos++; olho.Start(); };
        Closed += (_, _) => { U.MenusAbertos--; olho.Stop(); Esquecer(); };
    }

    public void Alternar() { if (IsOpen) IsOpen = false; else Ler(true); }

    void Ler(bool abrir)
    {
        if (lendo) return;
        lendo = true; lido = DateTime.Now;
        Task.Run(() =>
        {
            List<Bandeja.Escondido> l = null; App.Tentar("bandeja", () => l = Bandeja.Abertos());
            App.Ui(() =>
            {
                lendo = false; if (l == null || !abrir && !IsOpen) return;
                Montar(l); if (!abrir) return;
                for (int i = 0; i < 4; i++) { W.GetAsyncKeyState(teclas[i]); apertado[i] = true; } // o clique que abriu não conta
                frente = ultima = W.GetForegroundWindow(); clicado = 0; IsOpen = true;
                caixa.Anima(OpacityProperty, 1, T.Curto, null, 0); var (s, _) = caixa.Mexer(); caixa.RenderTransformOrigin = new(.5, 1);
                s.Anima(ScaleTransform.ScaleXProperty, 1, T.Medio, U.Mola, .9); s.Anima(ScaleTransform.ScaleYProperty, 1, T.Medio, U.Mola, .8);
            });
        });
    }

    void Montar(List<Bandeja.Escondido> l)
    {
        var nova = Catalogo.Trocas + "|" + string.Join('|', l.Select(e => $"{e.App.Id} {e.Icone?.Dono} {e.Icone?.Id}")); if (nova == chave && pilha.Children.Count > 0) return;
        chave = nova; marcada = null; pilha.Children.Clear();
        foreach (var e in l)
        {
            var img = new Image { Width = 26, Height = 26 }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            Catalogo.Icone(e.App, b => img.Source = Config.Atual.IconesPB ? Icones.Cinza(b) : b);
            var nome = U.Txt(e.App.Nome, 14); nome.MaxWidth = 340;
            var p = new Peca(U.Linha(12, img, nome), e.App.Nome, () => { if (soFechar) { soFechar = false; return; } IsOpen = false; Catalogo.Abrir(e.App); }, "#00000000")
            { Height = 42, Padding = new(12, 0, 16, 0), HorizontalContentAlignment = HorizontalAlignment.Left };
            System.Windows.Automation.AutomationProperties.SetAutomationId(p, "bandeja");
            p.ToolTip = e.Icone is not { } ico ? "Este app não entregou o menu dele. Clique para abrir.".Tr() : (ico.Dica == "" ? "" : ico.Dica + "\n") + "Botão direito: opções do app".Tr();
            p.PreviewMouseRightButtonUp += (_, a) => { a.Handled = true; if (e.Icone != null) Opcoes(p, e.Icone); };
            pilha.Children.Add(p);
        }
        if (l.Count == 0) { var t = U.Txt("Nenhum app escondido agora".Tr(), 14, T.TextoSuave); t.Margin = new(12, 10, 12, 10); pilha.Children.Add(t); }
    }

    void Opcoes(Peca p, Bandeja.Icone ico)
    {
        Esquecer(); W.GetCursorPos(out var c); W.GetWindowThreadProcessId(ico.Dono, out dono); clicado = dono; icone = ico.Dono; havia = DoApp();
        (marcada = p).Cores(T.PecaAtiva, T.PecaAtiva);
        if (!Bandeja.Menu(ico, c.X, c.Y)) { Registro.Nota("o app não aceitou o clique do botão direito"); Esquecer(); }
        pedido = DateTime.Now;
    }
    DateTime pedido;
    void Dispensar() { W.SetForegroundWindow(W.IsWindow(frente) ? frente : W.FindWindow("Progman", null)); W.PostMessage(icone, 0x1F, 0, 0); }
    void Esquecer() { marcada?.Cores("#00000000", T.PecaHover); marcada = null; dono = 0; menu = []; }

    HashSet<IntPtr> DoApp()
    {
        var l = new HashSet<IntPtr>();
        W.EnumWindows((h, _) => { W.GetWindowThreadProcessId(h, out var pid); if (pid == dono && W.IsWindowVisible(h)) l.Add(h); return true; }, IntPtr.Zero);
        return l;
    }

    void Olhar()
    {
        if (PresentationSource.FromVisual(caixa) is not System.Windows.Interop.HwndSource eu) return;
        // Quem saiu some da lista sozinho.
        if ((DateTime.Now - lido).TotalSeconds > 1) Ler(false);
        var antes = menu;
        if (dono != 0)
        {
            menu = [.. DoApp().Where(h => !havia.Contains(h) && !Janelas.EhApp(h)).Select(h => { W.GetWindowRect(h, out var r); return r; })];
            if (menu.Count == 0 && antes.Count == 0 && (DateTime.Now - pedido).TotalSeconds > 2 || menu.Count == 0 && antes.Count > 0) Esquecer();
        }
        W.GetCursorPos(out var p); bool Em(RECT r) => p.X >= r.L && p.X < r.R && p.Y >= r.T && p.Y < r.B;
        for (int i = 0; i < 4; i++)
        {
            int e = W.GetAsyncKeyState(teclas[i]); bool agora = (e & 0x8000) != 0, novo = !apertado[i] && (agora || (e & 1) != 0); apertado[i] = agora;
            if (!novo) continue;
            // O menu pode ter fechado entre um olhar e outro: vale também onde ele estava.
            bool haMenu = menu.Count > 0 || antes.Count > 0;
            if (i == 3) { if (haMenu) continue; IsOpen = false; return; }
            if (menu.Concat(antes).Any(Em)) continue;
            W.GetWindowRect(eu.Handle, out var minha);
            if (Em(minha)) continue;
            var o = seta.PointToScreen(new()); var tam = seta.RenderSize;
            if (Em(new((int)o.X, (int)o.Y, (int)(o.X + tam.Width * T.Dpi), (int)(o.Y + tam.Height * T.Dpi)))) continue; // a seta fecha por conta própria
            IsOpen = false; return;
        }
        var f = W.GetForegroundWindow(); if (f == ultima) return;
        // Fecha quando a pessoa troca de janela ou o app escolhido abre a dele. Se a da frente fechou, foi o Windows que pôs a próxima: a lista fica.
        bool trocou = Janelas.EhApp(ultima); ultima = f; if (!Janelas.EhApp(f) || f == frente) return;
        W.GetWindowThreadProcessId(f, out var quem); if (trocou || quem == clicado) IsOpen = false; else frente = f;
    }
}
